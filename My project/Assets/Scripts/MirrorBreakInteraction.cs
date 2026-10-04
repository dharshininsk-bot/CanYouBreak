using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Handles the mirror interaction:
/// 1. Detects when the player reaches the mirror (dragged into Inspector).
/// 2. Displays an interactive "BREAK" button.
/// 3. Plays the mirror breaking sound.
/// 4. Waits 2 seconds, then gradually restores the player's vision completely clear as before.
/// </summary>
public class MirrorBreakInteraction : MonoBehaviour
{
    [Header("1. Activation Trigger")]
    [Tooltip("If true, the BREAK button is ONLY available after the full tunnel vision blackout occurs.")]
    public bool enableOnlyAfterVisionBlackout = true;
    [Tooltip("Can be manually enabled via script or inspector.")]
    public bool manuallyEnabled = false;

    [Header("2. Mirror Object Reference")]
    [Tooltip("Drag the Mirror GameObject from the Hierarchy/Scene here. (If empty, uses this GameObject)")]
    public Transform mirrorObject;

    [Tooltip("Optional: Intact mirror model/visual (disabled when broken).")]
    public GameObject intactMirrorVisual;

    [Tooltip("Optional: Broken/shattered mirror model or prefab (activated when broken).")]
    public GameObject brokenMirrorVisual;

    [Header("2. Player & Proximity Settings")]
    [Tooltip("Drag the Player or Camera here. If empty, auto-finds the Player.")]
    public Transform playerTransform;

    [Tooltip("Distance in meters to trigger the Break button prompt.")]
    public float interactionDistance = 2.5f;

    [Header("3. Break Audio & Timing")]
    [Tooltip("AudioSource to play the breaking sound. If empty, will create one automatically.")]
    public AudioSource audioSource;

    [Tooltip("Audio clip placeholder for the glass/mirror breaking sound (.wav or .mp3).")]
    public AudioClip breakSoundClip;

    [Range(0f, 1f)]
    [Tooltip("Volume of the breaking sound effect.")]
    public float breakSoundVolume = 1.0f;

    [Tooltip("Delay in seconds after breaking before vision starts clearing.")]
    public float delayBeforeVisionClear = 2.0f;

    [Tooltip("How smoothly and gradually vision clears back to normal (takes 30 seconds).")]
    public float visionClearDuration = 30.0f;

    [Header("4. After-Break Lighting & Monster Cleanup")]
    [Tooltip("If true, turns normal room lights back on after breaking the mirror.")]
    public bool restoreRoomLightsOnBreak = true;

    [Tooltip("If true, deactivates the monster after breaking the mirror.")]
    public bool deactivateMonsterOnBreak = true;

    [Header("5. End Game Screen")]
    [Tooltip("If true, displays the cinematic End of Game UI after the 30s vision restoration finishes.")]
    public bool showEndGameUIAfterVisionRestored = true;
    [Tooltip("Optional EndGameUI component reference. If empty, auto-detects or creates one.")]
    public EndGameUI endGameUI;

    [Header("6. UI References (Optional)")]
    [Tooltip("Optional custom UI Canvas/Panel. If empty, a sleek dynamic Break button UI is generated automatically.")]
    public GameObject customBreakUI;
    [Tooltip("Optional custom Break Button reference.")]
    public Button customBreakButton;

    [Header("Events")]
    public UnityEvent onMirrorBroken;

    // Internal state
    private bool isBroken = false;
    private bool playerNearby = false;

    // Dynamic UI elements
    private GameObject dynamicCanvasGO;
    private CanvasGroup dynamicCanvasGroup;
    private Button dynamicBreakButton;
    private float currentUIAlpha = 0f;

    void Awake()
    {
        if (mirrorObject == null)
        {
            mirrorObject = this.transform;
        }

        // Setup AudioSource
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>() ?? GetComponentInParent<AudioSource>() ?? GetComponentInChildren<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }
        audioSource.playOnAwake = false;

        // Auto-find player if not assigned
        if (playerTransform == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                playerTransform = player.transform;
            }
            else if (Camera.main != null)
            {
                playerTransform = Camera.main.transform;
            }
            else
            {
                PlayerMovement pm = FindFirstObjectByType<PlayerMovement>();
                if (pm != null) playerTransform = pm.transform;
            }
        }

        // Setup Broken visual state
        if (brokenMirrorVisual != null)
        {
            brokenMirrorVisual.SetActive(false);
        }

        // Setup UI
        if (customBreakUI == null && customBreakButton == null)
        {
            CreateDynamicBreakUI();
        }
        else if (customBreakButton != null)
        {
            customBreakButton.onClick.AddListener(BreakMirror);
        }
    }

    void Start()
    {
        SetUIVisible(false, true);
    }

    void Update()
    {
        // 1. Check if breaking the mirror is allowed yet
        if (enableOnlyAfterVisionBlackout && !IsBlackoutOccurred())
        {
            if (currentUIAlpha > 0.001f)
            {
                AnimateUI(false);
            }
            return;
        }

        if (isBroken || mirrorObject == null || playerTransform == null)
        {
            if (currentUIAlpha > 0.001f)
            {
                AnimateUI(false);
            }
            return;
        }

        float distance = Vector3.Distance(playerTransform.position, mirrorObject.position);
        playerNearby = (distance <= interactionDistance);

        // Keyboard shortcut: Press E or F when near mirror to break
        if (playerNearby && Keyboard.current != null)
        {
            if (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.fKey.wasPressedThisFrame)
            {
                BreakMirror();
                return;
            }
        }

        AnimateUI(playerNearby);
    }

    private bool IsBlackoutOccurred()
    {
        if (manuallyEnabled) return true;
        if (PeripheralVisionEffect.isFullVisionBlackoutOccurred) return true;
        if (StoryFlowManager.isMonsterClimaxActive) return true;
        return false;
    }

    public void EnableMirrorBreak()
    {
        manuallyEnabled = true;
    }

    /// <summary>
    /// Triggered when player clicks the Break button or presses E/F near the mirror
    /// </summary>
    public void BreakMirror()
    {
        if (isBroken) return;
        isBroken = true;

        Debug.Log("[MirrorBreakInteraction] Mirror BROKEN by player!");

        // 1. Hide UI immediately
        SetUIVisible(false, true);

        // 2. Play break sound effect
        if (audioSource != null && breakSoundClip != null)
        {
            audioSource.PlayOneShot(breakSoundClip, breakSoundVolume);
        }
        else if (audioSource != null && audioSource.clip != null)
        {
            audioSource.PlayOneShot(audioSource.clip, breakSoundVolume);
        }

        // 3. Swap Visuals
        if (intactMirrorVisual != null)
        {
            intactMirrorVisual.SetActive(false);
        }
        if (brokenMirrorVisual != null)
        {
            brokenMirrorVisual.SetActive(true);
        }

        // 4. Trigger Events
        onMirrorBroken?.Invoke();

        // 5. Start routine: wait 2 seconds, then gradually restore vision
        StartCoroutine(VisionRestoreRoutine());
    }

    private IEnumerator VisionRestoreRoutine()
    {
        // Wait 2 seconds after the break
        if (delayBeforeVisionClear > 0f)
        {
            yield return new WaitForSeconds(delayBeforeVisionClear);
        }

        Debug.Log($"[MirrorBreakInteraction] {delayBeforeVisionClear}s elapsed -> Gradually restoring player's vision over {visionClearDuration}s...");

        // Gradually clear vision over 30 seconds
        PeripheralVisionEffect visionEffect = FindFirstObjectByType<PeripheralVisionEffect>();
        if (visionEffect != null)
        {
            visionEffect.ClearVisionCompletely(visionClearDuration);
        }

        // Deactivate monster
        if (deactivateMonsterOnBreak)
        {
            var wanderer = FindFirstObjectByType<RandomWanderer>(FindObjectsInactive.Include);
            if (wanderer != null)
            {
                wanderer.gameObject.SetActive(false);
            }
        }

        // Restore room lights
        if (restoreRoomLightsOnBreak)
        {
            RestoreEnvironmentLighting();
        }

        // Wait for the full 30 seconds vision restoration to complete
        if (visionClearDuration > 0f)
        {
            yield return new WaitForSeconds(visionClearDuration);
        }

        Debug.Log("[MirrorBreakInteraction] Full vision has fully returned! Displaying End of Game screen.");

        // Show End Game UI
        if (showEndGameUIAfterVisionRestored)
        {
            if (endGameUI == null)
            {
                endGameUI = FindFirstObjectByType<EndGameUI>();
                if (endGameUI == null)
                {
                    GameObject endGameGO = new GameObject("EndGameUIManager");
                    endGameUI = endGameGO.AddComponent<EndGameUI>();
                }
            }

            if (endGameUI != null)
            {
                endGameUI.ShowEndGameScreen();
            }
        }
    }

    private void RestoreEnvironmentLighting()
    {
        // Re-enable scene lights
        Light[] allSceneLights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Light l in allSceneLights)
        {
            if (l != null && l.type != LightType.Directional)
            {
                l.enabled = true;
            }
        }

        // Re-enable directional lights
        foreach (Light l in allSceneLights)
        {
            if (l != null && l.type == LightType.Directional)
            {
                l.enabled = true;
            }
        }

        // Restore camera clear flags
        Camera cam = Camera.main ?? FindFirstObjectByType<Camera>();
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.Skybox;
        }

        // Restore ambient intensity
        RenderSettings.ambientIntensity = 1.0f;
        RenderSettings.reflectionIntensity = 1.0f;
    }

    private void SetUIVisible(bool visible, bool immediate)
    {
        float target = visible ? 1f : 0f;
        if (immediate)
        {
            currentUIAlpha = target;
            ApplyAlpha(currentUIAlpha);
        }
    }

    private void AnimateUI(bool visible)
    {
        float target = visible ? 1f : 0f;
        currentUIAlpha = Mathf.MoveTowards(currentUIAlpha, target, Time.deltaTime * 8.0f);
        ApplyAlpha(currentUIAlpha);
    }

    private void ApplyAlpha(float alpha)
    {
        if (dynamicCanvasGroup != null)
        {
            dynamicCanvasGroup.alpha = alpha;
            dynamicCanvasGroup.interactable = alpha > 0.8f;
            dynamicCanvasGroup.blocksRaycasts = alpha > 0.8f;
        }
        else if (customBreakUI != null)
        {
            CanvasGroup cg = customBreakUI.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.alpha = alpha;
                cg.interactable = alpha > 0.8f;
                cg.blocksRaycasts = alpha > 0.8f;
            }
            else
            {
                customBreakUI.SetActive(alpha > 0.01f);
            }
        }
    }

    private void CreateDynamicBreakUI()
    {
        dynamicCanvasGO = new GameObject("MirrorBreakCanvas");
        Canvas canvas = dynamicCanvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = dynamicCanvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        dynamicCanvasGO.AddComponent<GraphicRaycaster>();
        dynamicCanvasGroup = dynamicCanvasGO.AddComponent<CanvasGroup>();

        // Container Panel at Bottom Center
        GameObject panelGO = new GameObject("BreakPanel", typeof(RectTransform), typeof(CanvasRenderer));
        panelGO.transform.SetParent(dynamicCanvasGO.transform, false);

        RectTransform panelRect = panelGO.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.22f);
        panelRect.anchorMax = new Vector2(0.5f, 0.22f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(300, 110);

        // 1. Break Button
        GameObject btnGO = new GameObject("BreakButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnGO.transform.SetParent(panelGO.transform, false);

        RectTransform btnRect = btnGO.GetComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0.5f, 0.6f);
        btnRect.anchorMax = new Vector2(0.5f, 0.6f);
        btnRect.pivot = new Vector2(0.5f, 0.5f);
        btnRect.sizeDelta = new Vector2(220, 56);

        Image btnImg = btnGO.GetComponent<Image>();
        btnImg.color = new Color(0.85f, 0.15f, 0.15f, 0.95f); // Crimson red button

        dynamicBreakButton = btnGO.GetComponent<Button>();
        dynamicBreakButton.onClick.AddListener(BreakMirror);

        // Color Block for Button hover/press
        ColorBlock colors = dynamicBreakButton.colors;
        colors.normalColor = new Color(0.85f, 0.15f, 0.15f, 0.95f);
        colors.highlightedColor = new Color(1.0f, 0.25f, 0.25f, 1f);
        colors.pressedColor = new Color(0.6f, 0.08f, 0.08f, 1f);
        dynamicBreakButton.colors = colors;

        // Button Text ("BREAK")
        GameObject btnTxtGO = new GameObject("BtnText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        btnTxtGO.transform.SetParent(btnGO.transform, false);
        RectTransform btnTxtRect = btnTxtGO.GetComponent<RectTransform>();
        btnTxtRect.anchorMin = Vector2.zero;
        btnTxtRect.anchorMax = Vector2.one;
        btnTxtRect.sizeDelta = Vector2.zero;

        TextMeshProUGUI btnTMP = btnTxtGO.GetComponent<TextMeshProUGUI>();
        btnTMP.text = "BREAK";
        btnTMP.fontSize = 24;
        btnTMP.fontStyle = FontStyles.Bold;
        btnTMP.color = Color.white;
        btnTMP.alignment = TextAlignmentOptions.Center;
        btnTMP.verticalAlignment = VerticalAlignmentOptions.Middle;

        // 2. Subtitle Hint Text ("Press [E] or Click")
        GameObject hintGO = new GameObject("HintText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        hintGO.transform.SetParent(panelGO.transform, false);
        RectTransform hintRect = hintGO.GetComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(0.5f, 0.15f);
        hintRect.anchorMax = new Vector2(0.5f, 0.15f);
        hintRect.pivot = new Vector2(0.5f, 0.5f);
        hintRect.sizeDelta = new Vector2(300, 30);

        TextMeshProUGUI hintTMP = hintGO.GetComponent<TextMeshProUGUI>();
        hintTMP.text = "Press [E] or Click to Break";
        hintTMP.fontSize = 15;
        hintTMP.color = new Color(0.8f, 0.8f, 0.85f, 0.9f);
        hintTMP.alignment = TextAlignmentOptions.Center;
        hintTMP.verticalAlignment = VerticalAlignmentOptions.Middle;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.4f);
        Transform t = mirrorObject != null ? mirrorObject : transform;
        Gizmos.DrawWireSphere(t.position, interactionDistance);
    }
}
