using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages Player Health (25 HP), damage reduction,
/// and dynamically renders a minimalist top-left Health Bar.
/// The health bar is ONLY visible when the monster is active/spawned in the scene.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [Tooltip("Maximum player health (default 25 HP).")]
    public int maxHealth = 25;

    [Tooltip("Current player health.")]
    public int currentHealth = 25;

    [Header("Damage Effects")]
    [Tooltip("Optional sound effect when player takes damage.")]
    public AudioClip hurtSoundClip;
    public AudioSource audioSource;

    [Tooltip("Optional screen damage flash color.")]
    public Color damageFlashColor = new Color(0.85f, 0.05f, 0.05f, 0.45f);

    [Header("Top Left Minimalist Health Bar Layout")]
    [Tooltip("Offset from top-left screen corner in pixels.")]
    public Vector2 topLeftPadding = new Vector2(35f, 35f);
    [Tooltip("Width and height of the health bar.")]
    public Vector2 barSize = new Vector2(240f, 16f);
    [Tooltip("Color of the health bar fill.")]
    public Color healthFillColor = new Color(0.95f, 0.18f, 0.22f, 1.0f);
    [Tooltip("Color of the subtle glow border.")]
    public Color borderColor = new Color(0.4f, 0.08f, 0.1f, 0.8f);

    [Header("Visibility Settings")]
    [Tooltip("If true, health bar is ONLY visible while the monster exists and is active.")]
    public bool showOnlyWhenMonsterExists = true;
    [Tooltip("Fade speed when appearing or disappearing.")]
    public float fadeSpeed = 4.0f;

    [Header("Events")]
    public UnityEvent<int, int> onHealthChanged; // (current, max)
    public UnityEvent onPlayerDied;

    // Internal UI elements
    private GameObject dynamicCanvasGO;
    private CanvasGroup healthBarCanvasGroup;
    private RectTransform fillRectTransform;
    private Image fillImage;
    private Image damageFlashOverlay;
    private Coroutine flashCoroutine;
    private bool isDead = false;

    private float targetFillRatio = 1f;
    private float currentFillRatio = 1f;
    private GameObject cachedMonsterObj;

    void Awake()
    {
        currentHealth = maxHealth;

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null && hurtSoundClip != null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }

        CreateDynamicHealthUI();
    }

    void Start()
    {
        targetFillRatio = (float)currentHealth / maxHealth;
        currentFillRatio = targetFillRatio;
        ApplyFill(currentFillRatio);

        if (showOnlyWhenMonsterExists && healthBarCanvasGroup != null)
        {
            healthBarCanvasGroup.alpha = 0f;
        }
    }

    void Update()
    {
        // 1. Smoothly interpolate health bar fill
        if (Mathf.Abs(currentFillRatio - targetFillRatio) > 0.001f)
        {
            currentFillRatio = Mathf.MoveTowards(currentFillRatio, targetFillRatio, Time.deltaTime * 3.0f);
            ApplyFill(currentFillRatio);
        }

        // 2. Control visibility based on whether monster exists and is active
        if (showOnlyWhenMonsterExists && healthBarCanvasGroup != null)
        {
            bool monsterActive = CheckMonsterExists();
            float targetAlpha = monsterActive ? 1.0f : 0.0f;
            healthBarCanvasGroup.alpha = Mathf.MoveTowards(healthBarCanvasGroup.alpha, targetAlpha, Time.deltaTime * fadeSpeed);
        }
    }

    private bool CheckMonsterExists()
    {
        if (!StoryFlowManager.isMonsterSpawned) return false;

        if (cachedMonsterObj == null)
        {
            var wanderer = FindFirstObjectByType<RandomWanderer>(FindObjectsInactive.Include);
            if (wanderer != null) cachedMonsterObj = wanderer.gameObject;
        }

        return cachedMonsterObj != null && cachedMonsterObj.activeInHierarchy;
    }

    /// <summary>
    /// Reduces health and updates UI bar.
    /// </summary>
    public void TakeDamage(int damage = 1)
    {
        if (isDead) return;

        currentHealth -= damage;
        if (currentHealth < 0) currentHealth = 0;

        targetFillRatio = Mathf.Clamp01((float)currentHealth / maxHealth);
        Debug.Log($"[PlayerHealth] Player took {damage} damage! Remaining HP: {currentHealth}/{maxHealth} (Fill: {targetFillRatio:F2})");

        // Play hurt sound
        if (audioSource != null && hurtSoundClip != null)
        {
            audioSource.PlayOneShot(hurtSoundClip, 0.8f);
        }

        // Trigger red damage screen flash
        TriggerDamageFlash();

        onHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    /// <summary>
    /// Restores player health.
    /// </summary>
    public void Heal(int amount)
    {
        if (isDead) return;

        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
        targetFillRatio = Mathf.Clamp01((float)currentHealth / maxHealth);
        onHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void ApplyFill(float ratio)
    {
        if (fillRectTransform != null)
        {
            fillRectTransform.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
            fillRectTransform.offsetMax = Vector2.zero;
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        Debug.Log("[PlayerHealth] Player HP reached 0 -> Died!");
        onPlayerDied?.Invoke();

        // Disable player movement
        PlayerMovement pm = GetComponent<PlayerMovement>() ?? FindFirstObjectByType<PlayerMovement>();
        if (pm != null)
        {
            pm.enabled = false;
        }

        StartCoroutine(DeathRestartRoutine());
    }

    private IEnumerator DeathRestartRoutine()
    {
        yield return new WaitForSeconds(3.0f);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void TriggerDamageFlash()
    {
        if (damageFlashOverlay == null) return;

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }
        flashCoroutine = StartCoroutine(DamageFlashRoutine());
    }

    private IEnumerator DamageFlashRoutine()
    {
        damageFlashOverlay.gameObject.SetActive(true);
        float duration = 0.35f;
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            float alpha = Mathf.Lerp(damageFlashColor.a, 0f, timer / duration);
            damageFlashOverlay.color = new Color(damageFlashColor.r, damageFlashColor.g, damageFlashColor.b, alpha);
            yield return null;
        }

        damageFlashOverlay.gameObject.SetActive(false);
    }

    private void CreateDynamicHealthUI()
    {
        // 1. Fullscreen UI Canvas
        dynamicCanvasGO = new GameObject("PlayerHealthCanvas");
        Canvas canvas = dynamicCanvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 998;

        CanvasScaler scaler = dynamicCanvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        dynamicCanvasGO.AddComponent<GraphicRaycaster>();

        // 2. Fullscreen Red Damage Flash Overlay
        GameObject flashGO = new GameObject("DamageFlash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        flashGO.transform.SetParent(dynamicCanvasGO.transform, false);
        RectTransform flashRect = flashGO.GetComponent<RectTransform>();
        flashRect.anchorMin = Vector2.zero;
        flashRect.anchorMax = Vector2.one;
        flashRect.sizeDelta = Vector2.zero;

        damageFlashOverlay = flashGO.GetComponent<Image>();
        damageFlashOverlay.color = new Color(damageFlashColor.r, damageFlashColor.g, damageFlashColor.b, 0f);
        damageFlashOverlay.raycastTarget = false;
        flashGO.SetActive(false);

        // 3. Top-Left Health Bar Container (with CanvasGroup for smooth visibility control)
        GameObject containerGO = new GameObject("HealthBarContainer", typeof(RectTransform), typeof(CanvasGroup));
        containerGO.transform.SetParent(dynamicCanvasGO.transform, false);

        healthBarCanvasGroup = containerGO.GetComponent<CanvasGroup>();
        healthBarCanvasGroup.blocksRaycasts = false;
        healthBarCanvasGroup.interactable = false;

        RectTransform containerRect = containerGO.GetComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0f, 1f);
        containerRect.anchorMax = new Vector2(0f, 1f);
        containerRect.pivot = new Vector2(0f, 1f);
        containerRect.sizeDelta = barSize + new Vector2(8f, 8f);
        containerRect.anchoredPosition = new Vector2(topLeftPadding.x, -topLeftPadding.y);

        // 4. Subtle Outer Border/Glow Frame
        GameObject frameGO = new GameObject("OuterFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        frameGO.transform.SetParent(containerGO.transform, false);
        RectTransform frameRect = frameGO.GetComponent<RectTransform>();
        frameRect.anchorMin = Vector2.zero;
        frameRect.anchorMax = Vector2.one;
        frameRect.sizeDelta = Vector2.zero;

        Image frameImg = frameGO.GetComponent<Image>();
        frameImg.color = borderColor;

        // 5. Dark Inner Track Background
        GameObject bgGO = new GameObject("TrackBackground", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgGO.transform.SetParent(containerGO.transform, false);
        RectTransform bgRect = bgGO.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = new Vector2(3f, 3f);
        bgRect.offsetMax = new Vector2(-3f, -3f);

        Image bgImg = bgGO.GetComponent<Image>();
        bgImg.color = new Color(0.08f, 0.09f, 0.12f, 0.95f);

        // 6. Dynamic Fill Bar (No text, pure responsive fill width)
        GameObject fillGO = new GameObject("BarFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fillGO.transform.SetParent(bgGO.transform, false);

        fillRectTransform = fillGO.GetComponent<RectTransform>();
        fillRectTransform.anchorMin = Vector2.zero;
        fillRectTransform.anchorMax = Vector2.one;
        fillRectTransform.pivot = new Vector2(0f, 0.5f);
        fillRectTransform.offsetMin = Vector2.zero;
        fillRectTransform.offsetMax = Vector2.zero;

        fillImage = fillGO.GetComponent<Image>();
        fillImage.color = healthFillColor;
    }
}
