using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Displays a dynamic UI prompt in the top-right corner with the name of any configured object
/// when the player walks close to it (e.g. Bed -> "Bed").
/// Also detects if the player is stuck in the same space for too long,
/// giving them a 'Memory' hint by outlining all configured objects in blue for 5 pulses.
/// </summary>
public class ObjectProximityPrompt : MonoBehaviour
{
    [System.Serializable]
    public class ProximityItem
    {
        [Tooltip("Drag the object from the Hierarchy/Scene here (e.g. Bed, Stove, Mirror)")]
        public Transform targetObject;

        [Tooltip("Text to display in the UI when player is near (e.g. 'Bed' or 'Inspect Bed')")]
        public string displayName = "Bed";

        [Tooltip("Optional custom detection radius for this item. Set to 0 to use the Global Detection Radius.")]
        public float customRadius = 0f;
    }

    [Header("1. Activation Trigger")]
    [Tooltip("If true, object proximity naming only activates AFTER the full tunnel vision blackout occurs.")]
    public bool enableOnlyAfterVisionBlackout = true;
    [Tooltip("Can be manually toggled via script or inspector.")]
    public bool manuallyEnabled = false;

    [Header("2. Configured Objects & Names")]
    [Tooltip("Add all objects and the text you want displayed when near them")]
    public List<ProximityItem> items = new List<ProximityItem>();

    [Header("3. Player & Detection Settings")]
    [Tooltip("Drag your Player or Camera here. If empty, automatically finds Player or Camera.")]
    public Transform playerTransform;

    [Tooltip("Distance in meters to trigger the UI prompt")]
    public float globalDetectionRadius = 3.0f;

    [Tooltip("If true, requires the player to be roughly looking towards the object.")]
    public bool requireLookingAtObject = false;

    [Range(0f, 1f)]
    [Tooltip("How directly the player must look at the object (0 = anywhere in front 180°, 0.7 = centered in view)")]
    public float lookAngleThreshold = 0.4f;

    [Header("4. Memory Hint (Stuck in Same Space)")]
    [Tooltip("Enable memory outline pulse when player stays in the same area for too long.")]
    public bool enableMemoryHint = true;

    [Tooltip("If true, blue memory hints will NOT be given until the full vision blackout occurs.")]
    public bool memoryHintsOnlyAfterBlackout = true;

    [Tooltip("Time in seconds player must stay in the same area before triggering the memory pulse.")]
    public float stuckTimeThreshold = 15.0f;

    [Tooltip("Radius in meters considered 'the same space'. Moving further resets the timer.")]
    public float stuckMoveRadius = 1.8f;

    [Tooltip("Color of the memory outline (glowing blue/cyan).")]
    public Color memoryPulseColor = new Color(0.18f, 0.72f, 1.0f, 1.0f);

    [Tooltip("Number of pulses (default 5 pulses).")]
    public int pulseCount = 5;

    [Tooltip("Duration of each individual pulse cycle in seconds.")]
    public float pulseCycleDuration = 1.2f;

    [Tooltip("Minimum wait in seconds before another memory hint can trigger.")]
    public float memoryCooldown = 25.0f;

    [Tooltip("Optional audio clip placeholder when a memory hint triggers (e.g. mystical chime/sound).")]
    public AudioClip memoryChimeSound;
    public AudioSource memoryAudioSource;

    [Tooltip("Subtle whisper text displayed when memory pulse triggers.")]
    public string memoryHintText = "A faint memory surfaces...";

    [Header("5. Upper Right UI Layout")]
    [Tooltip("Margin from the top-right edge in pixels (X: right padding, Y: top padding).")]
    public Vector2 topRightPadding = new Vector2(40f, 40f);
    [Tooltip("Width and height of the prompt card.")]
    public Vector2 cardSize = new Vector2(240f, 48f);
    [Tooltip("Speed of fading in and out")]
    public float fadeSpeed = 8.0f;
    [Tooltip("Prefix for the text (e.g. '' for just 'Bed', or 'Near: ' for 'Near: Bed')")]
    public string textPrefix = "";

    [Header("6. UI References (Optional)")]
    [Tooltip("Optional custom UI text. If left empty, a sleek top-right dynamic UI will be created automatically.")]
    public TextMeshProUGUI customPromptText;
    [Tooltip("Optional custom CanvasGroup for fading. If left empty, managed automatically.")]
    public CanvasGroup customCanvasGroup;

    // Internal UI runtime references
    private GameObject dynamicCanvasGO;
    private CanvasGroup dynamicCanvasGroup;
    private TextMeshProUGUI dynamicTMPText;
    private RectTransform promptBoxRect;

    // Dynamic Memory Whisper Banner
    private GameObject memoryBannerGO;
    private CanvasGroup memoryBannerCanvasGroup;
    private TextMeshProUGUI memoryBannerTMP;

    private ProximityItem currentActiveItem = null;
    private float currentAlpha = 0f;
    private Vector2 baseBoxPosition;

    // Stuck Tracking State
    private Vector3 lastPlayerAnchorPosition;
    private float stuckTimer = 0f;
    private float cooldownTimer = 0f;
    private bool isMemoryPulseActive = false;
    private Coroutine activeMemoryCoroutine;

    // Shader Properties for Memory Outline
    private static readonly int GlowColorProp = Shader.PropertyToID("_GlowColor");
    private static readonly int GlowIntensityProp = Shader.PropertyToID("_GlowIntensity");
    private static readonly int RimPowerProp = Shader.PropertyToID("_RimPower");
    private static readonly int InnerAlphaProp = Shader.PropertyToID("_InnerAlpha");

    void Awake()
    {
        // Auto-assign player if not provided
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

        if (playerTransform != null)
        {
            lastPlayerAnchorPosition = playerTransform.position;
        }

        // Setup AudioSource
        if (memoryAudioSource == null)
        {
            memoryAudioSource = GetComponent<AudioSource>();
            if (memoryAudioSource == null && memoryChimeSound != null)
            {
                memoryAudioSource = gameObject.AddComponent<AudioSource>();
            }
        }
        if (memoryAudioSource != null)
        {
            memoryAudioSource.playOnAwake = false;
        }

        // Setup UI
        if (customPromptText == null)
        {
            CreateDynamicUI();
        }
        else
        {
            if (customCanvasGroup == null)
            {
                customCanvasGroup = customPromptText.GetComponentInParent<CanvasGroup>();
                if (customCanvasGroup == null && customPromptText.transform.parent != null)
                {
                    customCanvasGroup = customPromptText.transform.parent.gameObject.AddComponent<CanvasGroup>();
                }
            }
        }
    }

    void Start()
    {
        SetPromptVisible(false, true);
    }

    void Update()
    {
        // 1. Stuck in Same Space Detection
        HandleStuckDetection();

        // 2. Check if proximity naming is allowed to activate
        if (enableOnlyAfterVisionBlackout && !IsBlackoutOccurred())
        {
            if (currentAlpha > 0.001f)
            {
                currentActiveItem = null;
                AnimateUI();
            }
            return;
        }

        if (playerTransform == null) return;

        // 3. Proximity Detection
        ProximityItem nearestItem = FindNearestItem();

        if (nearestItem != null)
        {
            currentActiveItem = nearestItem;
            string fullText = string.IsNullOrEmpty(textPrefix) ? nearestItem.displayName : $"{textPrefix}{nearestItem.displayName}";
            
            if (customPromptText != null)
            {
                customPromptText.text = fullText;
            }
            else if (dynamicTMPText != null)
            {
                dynamicTMPText.text = fullText;
            }

            SetPromptVisible(true, false);
        }
        else
        {
            currentActiveItem = null;
            SetPromptVisible(false, false);
        }

        // 4. Animate proximity UI alpha and position
        AnimateUI();
    }

    private void HandleStuckDetection()
    {
        if (!enableMemoryHint || playerTransform == null) return;

        // Do not process stuck hint if blackout hasn't occurred yet
        if (memoryHintsOnlyAfterBlackout && !IsBlackoutOccurred()) return;

        if (cooldownTimer > 0f)
        {
            cooldownTimer -= Time.deltaTime;
        }

        float distanceFromAnchor = Vector3.Distance(playerTransform.position, lastPlayerAnchorPosition);

        if (distanceFromAnchor > stuckMoveRadius)
        {
            // Player moved to a new space -> reset anchor and timer
            lastPlayerAnchorPosition = playerTransform.position;
            stuckTimer = 0f;
        }
        else
        {
            // Player is remaining in the same space
            stuckTimer += Time.deltaTime;

            if (stuckTimer >= stuckTimeThreshold && cooldownTimer <= 0f && !isMemoryPulseActive)
            {
                stuckTimer = 0f;
                cooldownTimer = memoryCooldown;
                TriggerMemoryPulse();
            }
        }
    }

    /// <summary>
    /// Triggers a 5-pulse blue silhouette memory highlight across all configured objects
    /// </summary>
    public void TriggerMemoryPulse()
    {
        if (activeMemoryCoroutine != null)
        {
            StopCoroutine(activeMemoryCoroutine);
        }

        activeMemoryCoroutine = StartCoroutine(MemoryPulseRoutine());
    }

    private struct ManagedRenderer
    {
        public Renderer renderer;
        public Material[] originalMaterials;
    }

    private IEnumerator MemoryPulseRoutine()
    {
        isMemoryPulseActive = true;
        Debug.Log("[ObjectProximityPrompt] Player stuck in same space -> Triggering 5 blue memory pulses across all objects!");

        // 1. Play sound effect
        if (memoryAudioSource != null && memoryChimeSound != null)
        {
            memoryAudioSource.PlayOneShot(memoryChimeSound, 0.9f);
        }

        // 2. Prepare Outline Material Instance
        Shader shader = Shader.Find("Custom/MonsterPulsingRimOutline") ?? Shader.Find("Transparent/Diffuse");
        Material outlineMat = new Material(shader);
        outlineMat.name = "Memory_BlueOutline_Instance";
        outlineMat.SetColor(GlowColorProp, memoryPulseColor);
        outlineMat.SetFloat(RimPowerProp, 2.2f);
        outlineMat.SetFloat(InnerAlphaProp, 0.08f);

        // 3. Attach overlay material to all configured items
        List<ManagedRenderer> managedRenderers = new List<ManagedRenderer>();

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item == null || item.targetObject == null) continue;

            Renderer[] renderers = item.targetObject.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in renderers)
            {
                if (r == null || r is ParticleSystemRenderer) continue;

                Material[] originals = r.sharedMaterials;
                Material[] newMats = new Material[originals.Length + 1];
                for (int m = 0; m < originals.Length; m++)
                {
                    newMats[m] = originals[m];
                }
                newMats[originals.Length] = outlineMat;
                r.materials = newMats;

                managedRenderers.Add(new ManagedRenderer
                {
                    renderer = r,
                    originalMaterials = originals
                });
            }
        }

        // 4. Show Whisper Banner
        StartCoroutine(FadeMemoryBanner(true));

        // 5. Execute 5 smooth pulse cycles
        float totalDuration = pulseCount * pulseCycleDuration;
        float timer = 0f;

        while (timer < totalDuration)
        {
            timer += Time.deltaTime;
            float cycleProgress = (timer % pulseCycleDuration) / pulseCycleDuration;
            
            // Smooth sine wave pulse from 0 to max and back
            float pulse = Mathf.Sin(cycleProgress * Mathf.PI);
            float intensity = Mathf.Lerp(0.1f, 2.0f, pulse);

            if (outlineMat != null)
            {
                outlineMat.SetFloat(GlowIntensityProp, intensity);
            }

            yield return null;
        }

        // 6. Hide Whisper Banner
        StartCoroutine(FadeMemoryBanner(false));

        // 7. Cleanup & Restore original materials
        foreach (var mr in managedRenderers)
        {
            if (mr.renderer != null && mr.originalMaterials != null)
            {
                mr.renderer.materials = mr.originalMaterials;
            }
        }

        if (outlineMat != null)
        {
            Destroy(outlineMat);
        }

        isMemoryPulseActive = false;
        Debug.Log("[ObjectProximityPrompt] 5 blue memory pulses completed. Objects returned to normal.");
    }

    private IEnumerator FadeMemoryBanner(bool show)
    {
        if (memoryBannerCanvasGroup == null) yield break;

        memoryBannerGO.SetActive(true);
        float startAlpha = memoryBannerCanvasGroup.alpha;
        float targetAlpha = show ? 1f : 0f;
        float duration = 0.8f;
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            memoryBannerCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, timer / duration);
            yield return null;
        }

        memoryBannerCanvasGroup.alpha = targetAlpha;
        if (!show)
        {
            memoryBannerGO.SetActive(false);
        }
    }

    private bool IsBlackoutOccurred()
    {
        if (manuallyEnabled) return true;
        if (PeripheralVisionEffect.isFullVisionBlackoutOccurred) return true;
        if (StoryFlowManager.isMonsterClimaxActive) return true;
        return false;
    }

    public void EnableProximityPrompt()
    {
        manuallyEnabled = true;
    }

    public void DisableProximityPrompt()
    {
        manuallyEnabled = false;
        enableOnlyAfterVisionBlackout = true;
    }

    private ProximityItem FindNearestItem()
    {
        ProximityItem closest = null;
        float minDistance = float.MaxValue;
        Vector3 playerPos = playerTransform.position;

        Transform camTransform = Camera.main != null ? Camera.main.transform : playerTransform;

        for (int i = 0; i < items.Count; i++)
        {
            ProximityItem item = items[i];
            if (item == null || item.targetObject == null) continue;

            float radius = item.customRadius > 0f ? item.customRadius : globalDetectionRadius;
            float distance = Vector3.Distance(playerPos, item.targetObject.position);

            if (distance <= radius)
            {
                if (requireLookingAtObject)
                {
                    Vector3 toTarget = (item.targetObject.position - camTransform.position).normalized;
                    float dot = Vector3.Dot(camTransform.forward, toTarget);
                    if (dot < lookAngleThreshold)
                    {
                        continue;
                    }
                }

                if (distance < minDistance)
                {
                    minDistance = distance;
                    closest = item;
                }
            }
        }

        return closest;
    }

    private void SetPromptVisible(bool visible, bool immediate)
    {
        float targetAlpha = visible ? 1f : 0f;
        if (immediate)
        {
            currentAlpha = targetAlpha;
            ApplyAlpha(currentAlpha);
        }
    }

    private void AnimateUI()
    {
        float targetAlpha = (currentActiveItem != null) ? 1f : 0f;
        currentAlpha = Mathf.MoveTowards(currentAlpha, targetAlpha, Time.deltaTime * fadeSpeed);
        ApplyAlpha(currentAlpha);

        if (promptBoxRect != null)
        {
            float yOffset = Mathf.Lerp(12f, 0f, currentAlpha);
            promptBoxRect.anchoredPosition = new Vector2(baseBoxPosition.x, baseBoxPosition.y + yOffset);
        }
    }

    private void ApplyAlpha(float alpha)
    {
        if (customCanvasGroup != null)
        {
            customCanvasGroup.alpha = alpha;
            customCanvasGroup.interactable = alpha > 0.01f;
            customCanvasGroup.blocksRaycasts = false;
        }
        else if (dynamicCanvasGroup != null)
        {
            dynamicCanvasGroup.alpha = alpha;
            dynamicCanvasGroup.interactable = alpha > 0.01f;
            dynamicCanvasGroup.blocksRaycasts = false;
        }
    }

    private void CreateDynamicUI()
    {
        // 1. Create Main Overlay Canvas
        dynamicCanvasGO = new GameObject("ProximityPromptCanvas");
        Canvas canvas = dynamicCanvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        CanvasScaler scaler = dynamicCanvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        dynamicCanvasGO.AddComponent<GraphicRaycaster>();
        dynamicCanvasGroup = dynamicCanvasGO.AddComponent<CanvasGroup>();

        // 2. Create Card container in Upper Right Corner
        GameObject boxGO = new GameObject("PromptCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        boxGO.transform.SetParent(dynamicCanvasGO.transform, false);

        promptBoxRect = boxGO.GetComponent<RectTransform>();
        promptBoxRect.anchorMin = new Vector2(1f, 1f);
        promptBoxRect.anchorMax = new Vector2(1f, 1f);
        promptBoxRect.pivot = new Vector2(1f, 1f);
        promptBoxRect.sizeDelta = cardSize;
        promptBoxRect.anchoredPosition = new Vector2(-topRightPadding.x, -topRightPadding.y);
        baseBoxPosition = promptBoxRect.anchoredPosition;

        // Card Styling
        Image bgImage = boxGO.GetComponent<Image>();
        bgImage.color = new Color(0.05f, 0.07f, 0.11f, 0.88f);

        // Accent Line
        GameObject accentGO = new GameObject("AccentIndicator", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        accentGO.transform.SetParent(boxGO.transform, false);
        RectTransform accentRect = accentGO.GetComponent<RectTransform>();
        accentRect.anchorMin = new Vector2(0f, 0.2f);
        accentRect.anchorMax = new Vector2(0f, 0.8f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.sizeDelta = new Vector2(4f, 0f);
        accentRect.anchoredPosition = new Vector2(8f, 0f);
        Image accentImg = accentGO.GetComponent<Image>();
        accentImg.color = new Color(0.35f, 0.7f, 1.0f, 0.9f);

        // Prompt Text
        GameObject textGO = new GameObject("PromptText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textGO.transform.SetParent(boxGO.transform, false);

        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(22f, 0f);
        textRect.offsetMax = new Vector2(-12f, 0f);

        dynamicTMPText = textGO.GetComponent<TextMeshProUGUI>();
        dynamicTMPText.text = "";
        dynamicTMPText.fontSize = 20;
        dynamicTMPText.fontStyle = FontStyles.Bold;
        dynamicTMPText.color = new Color(0.95f, 0.96f, 0.98f, 1f);
        dynamicTMPText.alignment = TextAlignmentOptions.Left;
        dynamicTMPText.verticalAlignment = VerticalAlignmentOptions.Middle;

        // 3. Create Subtle Memory Whisper Banner at Top Center
        memoryBannerGO = new GameObject("MemoryBanner", typeof(RectTransform), typeof(CanvasRenderer));
        memoryBannerGO.transform.SetParent(dynamicCanvasGO.transform, false);
        memoryBannerCanvasGroup = memoryBannerGO.AddComponent<CanvasGroup>();
        memoryBannerCanvasGroup.alpha = 0f;

        RectTransform bannerRect = memoryBannerGO.GetComponent<RectTransform>();
        bannerRect.anchorMin = new Vector2(0.5f, 0.92f);
        bannerRect.anchorMax = new Vector2(0.5f, 0.92f);
        bannerRect.pivot = new Vector2(0.5f, 0.5f);
        bannerRect.sizeDelta = new Vector2(500, 40);

        GameObject bannerTextGO = new GameObject("BannerText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        bannerTextGO.transform.SetParent(memoryBannerGO.transform, false);
        RectTransform bTextRect = bannerTextGO.GetComponent<RectTransform>();
        bTextRect.anchorMin = Vector2.zero;
        bTextRect.anchorMax = Vector2.one;
        bTextRect.sizeDelta = Vector2.zero;

        memoryBannerTMP = bannerTextGO.GetComponent<TextMeshProUGUI>();
        memoryBannerTMP.text = memoryHintText;
        memoryBannerTMP.fontSize = 17;
        memoryBannerTMP.fontStyle = FontStyles.Italic;
        memoryBannerTMP.characterSpacing = 4f;
        memoryBannerTMP.color = new Color(0.4f, 0.85f, 1.0f, 0.95f);
        memoryBannerTMP.alignment = TextAlignmentOptions.Center;
        memoryBannerTMP.verticalAlignment = VerticalAlignmentOptions.Middle;

        memoryBannerGO.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.35f);
        if (items != null)
        {
            foreach (var item in items)
            {
                if (item != null && item.targetObject != null)
                {
                    float r = item.customRadius > 0f ? item.customRadius : globalDetectionRadius;
                    Gizmos.DrawWireSphere(item.targetObject.position, r);
                }
            }
        }
    }
}
