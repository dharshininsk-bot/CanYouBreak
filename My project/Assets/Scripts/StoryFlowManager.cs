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
    [Tooltip("The Monster GameObject (disabled at first, appears in the dark).")]
    public GameObject monsterGameObject;
    [Tooltip("Optional monster sound effect / scream / growl.")]
    public AudioClip monsterAudioClip;
    public AudioSource monsterAudioSource;

    // Internal workflow flags
    private bool hasRingingTriggered = false;
    private bool isPhoneAnswered = false;
    private bool isMonsterClimaxTriggered = false;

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

        if (faceSelectionUI != null)
        {
            faceSelectionUI.enabled = false;
        }

        FaceSelectionUI.isCallFinished = false;

        // 4. Initial Monster & Red Light State (Disabled at first)
        if (monsterGameObject != null)
        {
            monsterGameObject.SetActive(false);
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
    /// Step 4: Climax Trigger -> Called when the 30s blackout tunnel finishes
    /// </summary>
    public void TriggerMonsterClimax()
    {
        if (isMonsterClimaxTriggered) return;
        isMonsterClimaxTriggered = true;

        Debug.Log("[StoryFlow] CLIMAX: Turning off all lights -> Activating Monster & Red Light!");

        // 1. Turn OFF all regular room lights
        if (roomLightsToTurnOff != null)
        {
            foreach (Light l in roomLightsToTurnOff)
            {
                if (l != null)
                {
                    l.enabled = false;
                }
            }
        }

        // 2. Turn OFF ambient room light to make the room pitch black
        RenderSettings.ambientLight = Color.black;

        // 3. Turn ON the Monster
        if (monsterGameObject != null)
        {
            monsterGameObject.SetActive(true);
        }

        // 4. Turn ON the Red Light illuminating only the monster
        if (redMonsterLight != null)
        {
            redMonsterLight.enabled = true;
            redMonsterLight.color = Color.red;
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

        if (visionEffect != null)
        {
            visionEffect.onFullBlackoutReached.RemoveListener(TriggerMonsterClimax);
        }
    }
}
