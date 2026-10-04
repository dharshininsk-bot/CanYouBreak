using System.Collections;
using UnityEngine;

public class StoryFlowManager : MonoBehaviour
{
    [Header("1. Stove Reference")]
    [Tooltip("Drag the Stove GameObject (or the object with StoveInteraction script) here.")]
    public StoveInteraction stoveInteraction;

    [Header("2. Phone & Call References")]
    [Tooltip("Drag the Phone (or InteractionZone child with PhoneInteraction script) here.")]
    public PhoneInteraction phoneInteraction;
    [Tooltip("The Phone's trigger Interaction Zone GameObject (enabled when cooking starts).")]
    public GameObject phoneInteractionZone;
    [Tooltip("The Call GameObject (disabled at first, appears after cooking starts).")]
    public GameObject callGameObject;

    [Header("Ringtone Settings")]
    [Tooltip("Delay in seconds after cooking starts before the phone starts ringing.")]
    public float ringDelayAfterCooking = 3.0f;
    [Tooltip("AudioSource to play the phone ringtone. If empty, one will be created automatically.")]
    public AudioSource phoneRingtoneAudioSource;
    [Tooltip("Phone ringing audio clip (.mp3 or .wav).")]
    public AudioClip phoneRingtoneClip;
    [Range(0f, 1f)]
    public float ringtoneVolume = 1f;

    [Header("3. Diary Objects & Page Swap")]
    [Tooltip("The initial Diary GameObject (active from the start).")]
    public GameObject diaryOriginal;
    [Tooltip("The modified Diary GameObject (disabled at first, appears after answering phone).")]
    public GameObject diaryChanged;
    [Tooltip("Optional DiaryInteraction script reference.")]
    public DiaryInteraction diaryInteraction;
    [Tooltip("Optional: Drag Page3changed.png here to automatically swap Page 3 when the phone is answered.")]
    public Sprite changedPage3Sprite;
    [Tooltip("Optional: Or assign the complete array of changed pages here.")]
    public Sprite[] changedPages;

    [Header("4. Notepad / Sketchpad Reference")]
    [Tooltip("Drag the Notepad GameObject or its InteractionZone here (will enable AFTER phone call).")]
    public GameObject notepadGameObject;
    [Tooltip("Optional: FaceSelectionUI component on the notepad.")]
    public FaceSelectionUI faceSelectionUI;

    [Header("5. Vision / Blackout Effect")]
    [Tooltip("Optional: PeripheralVisionEffect script. If empty, will auto-detect.")]
    public PeripheralVisionEffect visionEffect;

    [Header("6. Monster & Red Light Climax")]
    [Tooltip("All regular room/house lights that should turn OFF in the climax.")]
    public Light[] roomLightsToTurnOff;
    [Tooltip("The Red Light illuminating only the monster.")]
    public Light redMonsterLight;
    [Range(0.1f, 5f)]
    [Tooltip("Intensity of the red light (reduced for a subtle, eerie horror atmosphere).")]
    public float redLightIntensity = 0.5f;
    [Tooltip("Range of the red light.")]
    public float redLightRange = 4.0f;
    [Tooltip("The Monster GameObject (disabled at first, appears in the dark).")]
    public GameObject monsterGameObject;
    [Tooltip("Optional monster sound effect / scream / growl.")]
    public AudioClip monsterAudioClip;
    public AudioSource monsterAudioSource;

    // Global state
    public static bool isMonsterSpawned = false;
    public static bool isMonsterClimaxActive = false;

    // Internal workflow flags
    private bool hasRingingTriggered = false;
    private bool isPhoneAnswered = false;
    private bool isFaceSelectionCompleted = false;
    private bool isMonsterClimaxTriggered = false;

    void Awake()
    {
        isMonsterSpawned = false;
        isMonsterClimaxActive = false;
        // Auto-find Monster if not assigned
        FindAndDeactivateMonster();
    }

    void Start()
    {
        // 1. Initial Diary States
        if (diaryOriginal != null)
        {
            diaryOriginal.SetActive(true);
        }

        if (diaryChanged != null)
        {
            diaryChanged.SetActive(false);
        }

        // 2. Initial Call GameObject State (Disabled at first)
        if (callGameObject != null)
        {
            callGameObject.SetActive(false);
        }

        // 3. Initial Notepad State (Disabled until phone call finishes)
        if (notepadGameObject != null)
        {
            notepadGameObject.SetActive(false);
        }

        if (faceSelectionUI == null)
        {
            faceSelectionUI = FindFirstObjectByType<FaceSelectionUI>(FindObjectsInactive.Include);
        }

        if (faceSelectionUI != null)
        {
            faceSelectionUI.enabled = false;
            faceSelectionUI.onFaceSelected.AddListener(OnFaceSelectionCompleted);
        }

        FaceSelectionUI.isCallFinished = false;

        // 4. Initial Monster & Red Light State (Ensure monster is ALWAYS deactivated until face selection task is done)
        FindAndDeactivateMonster();

        if (redMonsterLight == null && monsterGameObject != null)
        {
            redMonsterLight = monsterGameObject.GetComponentInChildren<Light>(true);
        }

        if (redMonsterLight != null)
        {
            redMonsterLight.enabled = false;
        }

        // 5. Setup Ringtone AudioSource
        if (phoneRingtoneAudioSource == null)
        {
            phoneRingtoneAudioSource = GetComponent<AudioSource>();
            if (phoneRingtoneAudioSource == null)
            {
                phoneRingtoneAudioSource = gameObject.AddComponent<AudioSource>();
            }
        }

        phoneRingtoneAudioSource.playOnAwake = false;
        phoneRingtoneAudioSource.loop = true;
        phoneRingtoneAudioSource.volume = ringtoneVolume;
        phoneRingtoneAudioSource.spatialBlend = 0.5f;

        if (phoneRingtoneClip != null)
        {
            phoneRingtoneAudioSource.clip = phoneRingtoneClip;
        }

        // 6. Initial Phone Interaction State (Disabled until cooking starts)
        if (phoneInteractionZone != null)
        {
            phoneInteractionZone.SetActive(false);
        }

        if (phoneInteraction != null)
        {
            phoneInteraction.enabled = false;
        }

        // 7. Auto-Subscribe to Events
        if (stoveInteraction != null)
        {
            stoveInteraction.onStoveTurnedOn.AddListener(OnStoveCookingStarted);
        }
        else
        {
            Debug.LogWarning("[StoryFlowManager] StoveInteraction is not assigned!");
        }

        if (phoneInteraction != null)
        {
            phoneInteraction.onPhoneOpened.AddListener(OnPhoneAnswered);
            phoneInteraction.onPhoneClosed.AddListener(OnPhoneCallFinished);
        }
        else
        {
            Debug.LogWarning("[StoryFlowManager] PhoneInteraction is not assigned!");
        }

        if (visionEffect == null)
        {
            visionEffect = FindFirstObjectByType<PeripheralVisionEffect>();
        }

        if (visionEffect != null)
        {
            visionEffect.onFullBlackoutReached.AddListener(TriggerMonsterClimax);
        }
    }

    private void FindAndDeactivateMonster()
    {
        if (monsterGameObject == null)
        {
            // Try finding by tag
            GameObject taggedMonster = GameObject.FindGameObjectWithTag("Monster");
            if (taggedMonster != null)
            {
                monsterGameObject = taggedMonster;
            }
            else
            {
                // Try finding via RandomWanderer or MonsterMovement
                var wanderer = FindFirstObjectByType<RandomWanderer>(FindObjectsInactive.Include);
                if (wanderer != null)
                {
                    monsterGameObject = wanderer.gameObject;
                }
                else
                {
                    var mover = FindFirstObjectByType<MonsterMovement>(FindObjectsInactive.Include);
                    if (mover != null)
                    {
                        monsterGameObject = mover.gameObject;
                    }
                    else
                    {
                        GameObject namedMonster = GameObject.Find("WalkingMonster");
                        if (namedMonster != null) monsterGameObject = namedMonster;
                    }
                }
            }
        }

        if (monsterGameObject != null)
        {
            monsterGameObject.SetActive(false);
            Debug.Log("[StoryFlowManager] Monster GameObject found and deactivated at start.");
        }

        // Deactivate all objects tagged Monster to prevent any roaming before face selection
        try
        {
            GameObject[] allMonsters = GameObject.FindGameObjectsWithTag("Monster");
            foreach (var m in allMonsters)
            {
                if (m != null) m.SetActive(false);
            }
        }
        catch { }
    }

    /// <summary>
    /// Step 1: Called when the stove starts cooking -> triggers 3 second delay, then rings ONCE
    /// </summary>
    public void OnStoveCookingStarted()
    {
        if (hasRingingTriggered) return;
        hasRingingTriggered = true;

        Debug.Log($"[StoryFlow] Stove cooking started -> Phone will ring in {ringDelayAfterCooking} seconds.");
        StartCoroutine(DelayedPhoneRingRoutine(ringDelayAfterCooking));
    }

    private IEnumerator DelayedPhoneRingRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);

        Debug.Log("[StoryFlow] 3s elapsed -> Call GameObject appears, Phone starts ringing & Interaction Zone activated.");

        // Show Call GameObject
        if (callGameObject != null)
        {
            callGameObject.SetActive(true);
        }

        // Enable Phone Interaction Zone
        if (phoneInteractionZone != null)
        {
            phoneInteractionZone.SetActive(true);
        }

        if (phoneInteraction != null)
        {
            phoneInteraction.enabled = true;
        }

        // Play Ringtone
        if (phoneRingtoneAudioSource != null)
        {
            if (phoneRingtoneClip != null)
            {
                phoneRingtoneAudioSource.clip = phoneRingtoneClip;
                phoneRingtoneAudioSource.loop = true;
                phoneRingtoneAudioSource.volume = ringtoneVolume;
                phoneRingtoneAudioSource.Play();
                Debug.Log("[StoryFlow] Phone Ringtone PLAYING.");
            }
            else
            {
                Debug.LogWarning("[StoryFlowManager] Phone Ringtone Clip is NOT assigned in the Inspector!");
            }
        }
    }

    /// <summary>
    /// Step 2: Called when player presses F at the ringing phone
    /// </summary>
    public void OnPhoneAnswered()
    {
        if (isPhoneAnswered) return;
        isPhoneAnswered = true;

        Debug.Log("[StoryFlow] Phone Answered -> Stop ringtone & Swap Diary objects/pages.");

        // Stop Ringtone
        if (phoneRingtoneAudioSource != null && phoneRingtoneAudioSource.isPlaying)
        {
            phoneRingtoneAudioSource.Stop();
        }

        // Hide call GameObject
        if (callGameObject != null)
        {
            callGameObject.SetActive(false);
        }

        // 1. Global Story Flag
        DiaryInteraction.isStoryChanged = true;

        // 2. Swap GameObjects (if both exist)
        if (diaryOriginal != null)
        {
            diaryOriginal.SetActive(false);
            Debug.Log("[StoryFlow] Original Diary hidden.");
        }

        if (diaryChanged != null)
        {
            diaryChanged.SetActive(true);
            Debug.Log("[StoryFlow] Diary_changed revealed.");
        }

        // 3. Direct Page Swap Support
        if (diaryInteraction == null)
        {
            if (diaryChanged != null) diaryInteraction = diaryChanged.GetComponent<DiaryInteraction>() ?? diaryChanged.GetComponentInChildren<DiaryInteraction>();
            if (diaryInteraction == null && diaryOriginal != null) diaryInteraction = diaryOriginal.GetComponent<DiaryInteraction>() ?? diaryOriginal.GetComponentInChildren<DiaryInteraction>();
            if (diaryInteraction == null) diaryInteraction = FindFirstObjectByType<DiaryInteraction>();
        }

        if (diaryInteraction != null)
        {
            if (changedPages != null && changedPages.Length > 0)
            {
                diaryInteraction.SetPages(changedPages);
            }
            else if (changedPage3Sprite != null)
            {
                diaryInteraction.SetPageSprite(2, changedPage3Sprite); // Index 2 = Page 3
            }
        }
    }

    /// <summary>
    /// Step 3: Called when the conversation ends -> permanently disables phone and ENABLES notepad
    /// </summary>
    public void OnPhoneCallFinished()
    {
        Debug.Log("[StoryFlow] Phone Call completed -> Disabling phone & ENABLING Notepad interaction!");

        // 1. Disable Phone
        if (phoneInteractionZone != null)
        {
            phoneInteractionZone.SetActive(false);
        }

        if (phoneInteraction != null)
        {
            phoneInteraction.enabled = false;
        }

        // 2. Enable Notepad / Face Selection
        FaceSelectionUI.isCallFinished = true;

        if (notepadGameObject != null)
        {
            notepadGameObject.SetActive(true);
        }

        if (faceSelectionUI != null)
        {
            faceSelectionUI.enabled = true;
        }

        // 3. Trigger Post-Call Vision Blackout (edges darken)
        if (visionEffect == null)
        {
            visionEffect = FindFirstObjectByType<PeripheralVisionEffect>();
        }

        if (visionEffect != null)
        {
            visionEffect.TriggerPostCallDarkening();
        }
    }

    /// <summary>
    /// Step 4: Called immediately when the player completes the Face Selection Task on the notepad
    /// </summary>
    public void OnFaceSelectionCompleted(Sprite chosenFace)
    {
        if (isFaceSelectionCompleted) return;
        isFaceSelectionCompleted = true;
        isMonsterSpawned = true;

        Debug.Log("[StoryFlow] Sketch COMPLETED -> Activating Monster immediately while 30s vision fade progresses!");

        // 1. Enable Monster GameObject immediately so it can roam in the house
        if (monsterGameObject == null)
        {
            var wanderer = FindFirstObjectByType<RandomWanderer>(FindObjectsInactive.Include);
            if (wanderer != null) monsterGameObject = wanderer.gameObject;
        }

        if (monsterGameObject != null)
        {
            monsterGameObject.SetActive(true);
        }

        // 2. Keep the Red Light OFF for now (will only turn on after full blackout)
        if (redMonsterLight == null && monsterGameObject != null)
        {
            redMonsterLight = monsterGameObject.GetComponentInChildren<Light>(true);
        }

        if (redMonsterLight != null)
        {
            redMonsterLight.enabled = false;
        }
    }

    /// <summary>
    /// Step 5: Climax Trigger -> Called when the 30s blackout tunnel finishes completely
    /// </summary>
    public void TriggerMonsterClimax()
    {
        if (isMonsterClimaxTriggered) return;
        isMonsterClimaxTriggered = true;
        isMonsterClimaxActive = true;

        Debug.Log("[StoryFlow] CLIMAX: 30s Tunnel reached complete blackout -> Turning OFF all room lights & Turning ON Monster's Red Light!");

        // 1. Ensure Monster is active
        if (monsterGameObject != null)
        {
            monsterGameObject.SetActive(true);
        }

        // 2. Turn ON the Monster's Red Light (Only monster and its surroundings will be visible!)
        if (redMonsterLight == null && monsterGameObject != null)
        {
            redMonsterLight = monsterGameObject.GetComponentInChildren<Light>(true);
        }

        if (redMonsterLight != null)
        {
            redMonsterLight.enabled = true;
            redMonsterLight.color = new Color(1f, 0.15f, 0.15f);
            redMonsterLight.range = redLightRange;
            redMonsterLight.intensity = redLightIntensity;
        }

        // 3. Turn OFF ALL other lights in the entire scene (Directional lights, ceiling lights, lamps, etc.)
        Light[] allSceneLights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Light l in allSceneLights)
        {
            if (l == null) continue;
            
            // Skip the monster's light
            if (redMonsterLight != null && (l == redMonsterLight || l.transform.IsChildOf(monsterGameObject.transform)))
            {
                continue;
            }

            l.enabled = false;
        }

        // 4. Force ALL Unity Environmental / Ambient / Skybox Lighting to Complete Pitch Black
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Color.black;
        RenderSettings.ambientSkyColor = Color.black;
        RenderSettings.ambientEquatorColor = Color.black;
        RenderSettings.ambientGroundColor = Color.black;
        RenderSettings.ambientIntensity = 0f;
        RenderSettings.reflectionIntensity = 0f;
        RenderSettings.subtractiveShadowColor = Color.black;

        // Set Main Camera background to solid black (eliminates skybox glow)
        Camera cam = Camera.main;
        if (cam == null) cam = FindFirstObjectByType<Camera>();
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
        }

        // 5. Play Monster Sound
        if (monsterAudioSource != null && monsterAudioClip != null)
        {
            monsterAudioSource.PlayOneShot(monsterAudioClip);
        }
    }

    void OnDestroy()
    {
        if (stoveInteraction != null)
        {
            stoveInteraction.onStoveTurnedOn.RemoveListener(OnStoveCookingStarted);
        }

        if (phoneInteraction != null)
        {
            phoneInteraction.onPhoneOpened.RemoveListener(OnPhoneAnswered);
            phoneInteraction.onPhoneClosed.RemoveListener(OnPhoneCallFinished);
        }

        if (faceSelectionUI != null)
        {
            faceSelectionUI.onFaceSelected.RemoveListener(OnFaceSelectionCompleted);
        }

        if (visionEffect != null)
        {
            visionEffect.onFullBlackoutReached.RemoveListener(TriggerMonsterClimax);
        }
    }
}
