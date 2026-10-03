using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class PeripheralVisionEffect : MonoBehaviour
{
    [Header("Phase 1: Initial Game Start (Black Edges)")]
    [Tooltip("Time in seconds from game start for the black edge vignette to fade in.")]
    public float initialDarkenDuration = 15.0f;
    [Range(0f, 1f)]
    public float targetInitialIntensity = 0.65f;

    [Header("Phase 2: Post-Call Edge Darkening")]
    [Tooltip("Time in seconds for edges to darken further after the phone call.")]
    public float postCallDarkenDuration = 10.0f;
    [Range(0f, 1f)]
    public float targetPostCallIntensity = 0.85f;

    [Header("Phase 3: Post-Sketch 30s Full Tunnel to Black")]
    [Tooltip("Time in seconds after completing drawing to tunnel completely into 100% pitch black.")]
    public float finalTunnelDuration = 30.0f;

    [Header("Heartbeat / Dizziness Pulse")]
    public bool enablePulse = true;
    public float pulseSpeed = 1.3f;
    public float pulseAmount = 0.035f;

    [Header("URP Post-Processing (Optional)")]
    public Volume globalVolume;

    [Header("Events")]
    public UnityEvent onFullBlackoutReached;

    // Internal state
    private float currentDarkness = 0f;
    private float currentRadius = 0.85f;
    private float currentSmoothness = 0.65f;
    private float currentTunnelProgress = 0f;
    private bool isPostCallTriggered = false;
    private bool isFinalTunnelTriggered = false;
    private Coroutine activeTransitionCoroutine;

    // Overlay UI elements
    private GameObject visionCanvasGO;
    private Image vignetteOverlayImg;
    private Material tunnelMaterial;

    // URP Volume Components
    private Vignette urpVignette;
    private ChromaticAberration urpChromatic;
    private LensDistortion urpDistortion;

    void Start()
    {
        // 1. Create Smooth Fullscreen Shader Vignette Overlay (NO box borders)
        CreateVignetteOverlayUI();

        // 2. Setup URP Volume
        SetupURPVolume();

        // 3. Start Phase 1: Gradual Black Peripheral Darkening from start
        activeTransitionCoroutine = StartCoroutine(InitialDarkenRoutine());
    }

    void Update()
    {
        // Heartbeat pulse
        float pulse = 0f;
        if (enablePulse && currentDarkness > 0.1f && currentTunnelProgress < 0.95f)
        {
            pulse = Mathf.Sin(Time.time * pulseSpeed * Mathf.PI) * pulseAmount;
        }

        // 1. Update Shader Material Properties
        if (tunnelMaterial != null)
        {
            float effectiveDarkness = Mathf.Clamp01(currentDarkness + pulse);
            float effectiveRadius = Mathf.Max(-0.1f, currentRadius - pulse * 0.5f);

            tunnelMaterial.SetFloat("_Darkness", effectiveDarkness);
            tunnelMaterial.SetFloat("_Radius", effectiveRadius);
            tunnelMaterial.SetFloat("_Smoothness", currentSmoothness);
        }

        // 2. Update URP Post-Processing Volume
        if (urpChromatic != null)
        {
            urpChromatic.intensity.value = Mathf.Clamp01(currentDarkness * 0.4f + currentTunnelProgress * 0.6f);
        }

        if (urpDistortion != null)
        {
            urpDistortion.intensity.value = -Mathf.Clamp01(currentDarkness * 0.15f + currentTunnelProgress * 0.35f);
        }
    }

    private IEnumerator InitialDarkenRoutine()
    {
        currentRadius = 0.85f;
        currentSmoothness = 0.65f;
        float timer = 0f;

        while (timer < initialDarkenDuration)
        {
            timer += Time.deltaTime;
            currentDarkness = Mathf.Lerp(0f, targetInitialIntensity, timer / initialDarkenDuration);
            yield return null;
        }

        currentDarkness = targetInitialIntensity;
    }

    /// <summary>
    /// Phase 2 Trigger: Call after phone conversation ends
    /// </summary>
    public void TriggerPostCallDarkening()
    {
        if (isPostCallTriggered) return;
        isPostCallTriggered = true;

        Debug.Log("[PeripheralVisionEffect] Phase 2: Post-call edge blackout starting.");

        if (activeTransitionCoroutine != null)
            StopCoroutine(activeTransitionCoroutine);

        activeTransitionCoroutine = StartCoroutine(PostCallDarkenRoutine());
    }

    private IEnumerator PostCallDarkenRoutine()
    {
        float startDarkness = currentDarkness;
        float startRadius = currentRadius;
        float startSmoothness = currentSmoothness;
        float timer = 0f;

        while (timer < postCallDarkenDuration)
        {
            timer += Time.deltaTime;
            float t = timer / postCallDarkenDuration;
            currentDarkness = Mathf.Lerp(startDarkness, targetPostCallIntensity, t);
            currentRadius = Mathf.Lerp(startRadius, 0.70f, t);
            currentSmoothness = Mathf.Lerp(startSmoothness, 0.55f, t);
            yield return null;
        }

        currentDarkness = targetPostCallIntensity;
        currentRadius = 0.70f;
        currentSmoothness = 0.55f;
    }

    /// <summary>
    /// Phase 3 Trigger: Call after player completes the drawing (Tunnels to 100% black in 30s)
    /// </summary>
    public void TriggerFullBlackoutTunnel(float duration = 30.0f)
    {
        if (isFinalTunnelTriggered) return;
        isFinalTunnelTriggered = true;
        finalTunnelDuration = duration;

        Debug.Log($"[PeripheralVisionEffect] Phase 3: Progressive 30s tunnel vision to 100% full pitch black triggered!");

        if (activeTransitionCoroutine != null)
            StopCoroutine(activeTransitionCoroutine);

        StartCoroutine(FullTunnelToBlackRoutine());
    }

    private IEnumerator FullTunnelToBlackRoutine()
    {
        float timer = 0f;
        float startRadius = currentRadius;
        float startSmoothness = currentSmoothness;
        currentDarkness = 1.0f; // Maximum darkness

        while (timer < finalTunnelDuration)
        {
            timer += Time.deltaTime;
            currentTunnelProgress = Mathf.Clamp01(timer / finalTunnelDuration);

            // Radius narrows down to 0, smoothness sharpens into total blackness
            currentRadius = Mathf.Lerp(startRadius, 0.0f, currentTunnelProgress);
            currentSmoothness = Mathf.Lerp(startSmoothness, 0.05f, currentTunnelProgress);

            yield return null;
        }

        currentTunnelProgress = 1.0f;
        currentRadius = 0.0f;
        currentSmoothness = 0.01f;
        currentDarkness = 1.0f;

        Debug.Log("[PeripheralVisionEffect] Vision has FULLY blacked out (100% pitch black).");
        onFullBlackoutReached?.Invoke();
    }

    private void SetupURPVolume()
    {
        if (globalVolume == null)
        {
            globalVolume = FindFirstObjectByType<Volume>();
        }

        if (globalVolume != null && globalVolume.profile != null)
        {
            globalVolume.profile.TryGet(out urpChromatic);
            if (urpChromatic == null)
            {
                urpChromatic = globalVolume.profile.Add<ChromaticAberration>(true);
            }
            urpChromatic.active = true;
            urpChromatic.intensity.overrideState = true;

            globalVolume.profile.TryGet(out urpDistortion);
            if (urpDistortion == null)
            {
                urpDistortion = globalVolume.profile.Add<LensDistortion>(true);
            }
            urpDistortion.active = true;
            urpDistortion.intensity.overrideState = true;
        }
    }

    private void CreateVignetteOverlayUI()
    {
        // 1. Vision Overlay Canvas
        visionCanvasGO = new GameObject("PeripheralVisionCanvas");
        Canvas canvas = visionCanvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 950; // Below UI dialogues, above 3D world

        CanvasScaler scaler = visionCanvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // 2. Fullscreen Image with custom VignetteTunnel Shader
        GameObject vignetteObj = new GameObject("SmoothVignetteTunnel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        vignetteObj.transform.SetParent(visionCanvasGO.transform, false);

        RectTransform vRect = vignetteObj.GetComponent<RectTransform>();
        vRect.anchorMin = Vector2.zero;
        vRect.anchorMax = Vector2.one;
        vRect.sizeDelta = Vector2.zero;

        vignetteOverlayImg = vignetteObj.GetComponent<Image>();
        vignetteOverlayImg.raycastTarget = false;

        // Create material with our custom smooth shader
        Shader shader = Shader.Find("UI/VignetteTunnel");
        if (shader != null)
        {
            tunnelMaterial = new Material(shader);
            tunnelMaterial.SetFloat("_Darkness", 0f);
            tunnelMaterial.SetFloat("_Radius", 0.85f);
            tunnelMaterial.SetFloat("_Smoothness", 0.65f);
            vignetteOverlayImg.material = tunnelMaterial;
        }
        else
        {
            Debug.LogWarning("[PeripheralVisionEffect] Could not find UI/VignetteTunnel shader. Using fallback texture.");
        }
    }

    void OnDestroy()
    {
        if (tunnelMaterial != null)
        {
            Destroy(tunnelMaterial);
        }
    }
}
