using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Applies a haunting, pulsing red silhouette/rim outline to the monster
/// so it looks terrifying in the dark without relying on flat/harsh point lights.
/// </summary>
public class MonsterRedOutline : MonoBehaviour
{
    [Header("Outline Glow Color & Pulsing")]
    [Tooltip("Base red color of the outline.")]
    public Color glowColor = new Color(1.0f, 0.06f, 0.06f, 1.0f);

    [Tooltip("Pulsing frequency in cycles per second.")]
    public float pulseSpeed = 1.6f;

    [Tooltip("Minimum glow intensity when pulsing.")]
    public float minGlowIntensity = 0.4f;

    [Tooltip("Maximum glow intensity when pulsing.")]
    public float maxGlowIntensity = 1.6f;

    [Range(0.5f, 8.0f)]
    [Tooltip("Sharpness of the outline (higher = tighter to the silhouette edges).")]
    public float rimSharpness = 2.8f;

    [Range(0.0f, 0.3f)]
    [Tooltip("Subtle inner body visibility in the dark.")]
    public float innerMeshVisibility = 0.04f;

    [Header("Lighting Override")]
    [Tooltip("If true, disables any harsh point lights attached to the monster so the glowing red silhouette takes center stage.")]
    public bool disableAttachedPointLights = true;

    // Internal state
    private List<RendererMaterialPair> managedRenderers = new List<RendererMaterialPair>();
    private Material outlineMaterialInstance;
    private static readonly int GlowColorProp = Shader.PropertyToID("_GlowColor");
    private static readonly int GlowIntensityProp = Shader.PropertyToID("_GlowIntensity");
    private static readonly int RimPowerProp = Shader.PropertyToID("_RimPower");
    private static readonly int InnerAlphaProp = Shader.PropertyToID("_InnerAlpha");

    private struct RendererMaterialPair
    {
        public Renderer renderer;
        public Material[] originalMaterials;
        public int overlayIndex;
    }

    void Awake()
    {
        SetupOutlineMaterials();

        if (disableAttachedPointLights)
        {
            Light[] lights = GetComponentsInChildren<Light>(true);
            foreach (Light l in lights)
            {
                if (l != null) l.enabled = false;
            }
        }
    }

    void OnEnable()
    {
        if (managedRenderers.Count == 0)
        {
            SetupOutlineMaterials();
        }
    }

    private void SetupOutlineMaterials()
    {
        Shader shader = Shader.Find("Custom/MonsterPulsingRimOutline");
        if (shader == null)
        {
            shader = Shader.Find("Transparent/Diffuse") ?? Shader.Find("Universal Render Pipeline/Unlit");
        }

        if (shader == null)
        {
            Debug.LogWarning("[MonsterRedOutline] Could not find Custom/MonsterPulsingRimOutline shader!");
            return;
        }

        outlineMaterialInstance = new Material(shader);
        outlineMaterialInstance.name = "Monster_RedOutline_Instance";
        outlineMaterialInstance.SetColor(GlowColorProp, glowColor);
        outlineMaterialInstance.SetFloat(RimPowerProp, rimSharpness);
        outlineMaterialInstance.SetFloat(InnerAlphaProp, innerMeshVisibility);

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        managedRenderers.Clear();

        foreach (Renderer r in renderers)
        {
            if (r == null || r is ParticleSystemRenderer) continue;

            Material[] currentMats = r.sharedMaterials;
            Material[] newMats = new Material[currentMats.Length + 1];

            for (int i = 0; i < currentMats.Length; i++)
            {
                newMats[i] = currentMats[i];
            }

            // Append outline material as the final layer
            newMats[currentMats.Length] = outlineMaterialInstance;
            r.materials = newMats;

            managedRenderers.Add(new RendererMaterialPair
            {
                renderer = r,
                originalMaterials = currentMats,
                overlayIndex = currentMats.Length
            });
        }

        Debug.Log($"[MonsterRedOutline] Applied pulsing red silhouette to {managedRenderers.Count} monster renderers.");
    }

    void Update()
    {
        if (outlineMaterialInstance == null) return;

        // Calculate smooth breathing/heartbeat pulse
        float pulse = Mathf.Sin(Time.time * pulseSpeed * Mathf.PI);
        float currentIntensity = Mathf.Lerp(minGlowIntensity, maxGlowIntensity, (pulse + 1.0f) * 0.5f);

        outlineMaterialInstance.SetColor(GlowColorProp, glowColor);
        outlineMaterialInstance.SetFloat(GlowIntensityProp, currentIntensity);
        outlineMaterialInstance.SetFloat(RimPowerProp, rimSharpness);
        outlineMaterialInstance.SetFloat(InnerAlphaProp, innerMeshVisibility);
    }

    void OnDestroy()
    {
        // Clean up added overlay materials
        foreach (var pair in managedRenderers)
        {
            if (pair.renderer != null && pair.originalMaterials != null)
            {
                pair.renderer.materials = pair.originalMaterials;
            }
        }

        if (outlineMaterialInstance != null)
        {
            Destroy(outlineMaterialInstance);
        }
    }
}
