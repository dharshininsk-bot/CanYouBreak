using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Manages and renders a high-end, cinematic 'End of Game' screen
/// with smooth animations, story conclusion text, and Restart / Quit controls.
/// </summary>
public class EndGameUI : MonoBehaviour
{
    [Header("End Game Text & Content")]
    [Tooltip("Main title text.")]
    public string titleText = "END OF GAME";

    [Tooltip("Secondary banner / story status.")]
    public string preTitleText = "THE CURSE IS BROKEN";

    [TextArea(2, 4)]
    [Tooltip("Conclusion summary text.")]
    public string messageText = "You shattered the mirror and broke the loop.\nThe shadows have vanished, and the light has returned.";

    [Tooltip("Footer / credits note.")]
    public string footerText = "Thank you for playing";

    [Header("Audio (Optional)")]
    [Tooltip("Optional soothing or ambient victory/ending sound/music.")]
    public AudioClip endMusicClip;
    public AudioSource audioSource;
    [Range(0f, 1f)]
    public float musicVolume = 0.8f;

    [Header("Animation Settings")]
    [Tooltip("Fade-in duration in seconds for the End Game UI.")]
    public float fadeInDuration = 2.0f;

    [Header("Custom UI References (Optional)")]
    [Tooltip("Optional custom UI Canvas/Panel. If left empty, a sleek dynamic UI is built automatically.")]
    public GameObject customEndGameCanvas;
    public CanvasGroup customCanvasGroup;

    // Internal State
    private bool isShowing = false;
    private GameObject dynamicCanvasGO;
    private CanvasGroup dynamicCanvasGroup;
    private RectTransform cardRect;

    void Awake()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null && endMusicClip != null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }

        if (customEndGameCanvas == null)
        {
            CreateDynamicEndGameUI();
        }
        else
        {
            if (customCanvasGroup == null)
            {
                customCanvasGroup = customEndGameCanvas.GetComponent<CanvasGroup>();
                if (customCanvasGroup == null)
                {
                    customCanvasGroup = customEndGameCanvas.AddComponent<CanvasGroup>();
                }
            }
            customEndGameCanvas.SetActive(false);
        }
    }

    void Start()
    {
        SetAlpha(0f, false);
    }

    /// <summary>
    /// Displays the End Game screen with smooth fade-in and controls.
    /// </summary>
    public void ShowEndGameScreen()
    {
        if (isShowing) return;
        isShowing = true;

        Debug.Log("[EndGameUI] Triggering End of Game Screen...");

        // Disable Player Movement & FPS Camera
        PlayerMovement pm = FindFirstObjectByType<PlayerMovement>();
        if (pm != null)
        {
            pm.enabled = false;
        }

        // Show and unlock mouse cursor
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // Play optional ending music
        if (audioSource != null && endMusicClip != null)
        {
            audioSource.clip = endMusicClip;
            audioSource.loop = true;
            audioSource.volume = musicVolume;
            audioSource.Play();
        }

        StartCoroutine(FadeInRoutine());
    }

    private IEnumerator FadeInRoutine()
    {
        if (dynamicCanvasGO != null) dynamicCanvasGO.SetActive(true);
        if (customEndGameCanvas != null) customEndGameCanvas.SetActive(true);

        float timer = 0f;
        while (timer < fadeInDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, timer / fadeInDuration);
            SetAlpha(t, t > 0.8f);

            if (cardRect != null)
            {
                float scale = Mathf.Lerp(0.92f, 1.0f, t);
                cardRect.localScale = new Vector3(scale, scale, 1f);
            }

            yield return null;
        }

        SetAlpha(1f, true);
        if (cardRect != null) cardRect.localScale = Vector3.one;
    }

    private void SetAlpha(float alpha, bool interactive)
    {
        if (customCanvasGroup != null)
        {
            customCanvasGroup.alpha = alpha;
            customCanvasGroup.interactable = interactive;
            customCanvasGroup.blocksRaycasts = interactive;
        }
        else if (dynamicCanvasGroup != null)
        {
            dynamicCanvasGroup.alpha = alpha;
            dynamicCanvasGroup.interactable = interactive;
            dynamicCanvasGroup.blocksRaycasts = interactive;
        }
    }

    public void RestartGame()
    {
        Debug.Log("[EndGameUI] Restarting Game...");
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        Debug.Log("[EndGameUI] Quitting Game...");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void CreateDynamicEndGameUI()
    {
        // 1. Fullscreen Canvas
        dynamicCanvasGO = new GameObject("EndGameCanvas");
        Canvas canvas = dynamicCanvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999;

        CanvasScaler scaler = dynamicCanvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        dynamicCanvasGO.AddComponent<GraphicRaycaster>();
        dynamicCanvasGroup = dynamicCanvasGO.AddComponent<CanvasGroup>();

        // 2. Fullscreen Vignette Dim Background
        GameObject bgGO = new GameObject("DimBackground", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgGO.transform.SetParent(dynamicCanvasGO.transform, false);
        RectTransform bgRect = bgGO.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        Image bgImg = bgGO.GetComponent<Image>();
        bgImg.color = new Color(0.02f, 0.03f, 0.05f, 0.88f);

        // 3. Central Glassmorphic Card
        GameObject cardGO = new GameObject("CardContainer", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        cardGO.transform.SetParent(dynamicCanvasGO.transform, false);

        cardRect = cardGO.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(680, 480);

        Image cardImg = cardGO.GetComponent<Image>();
        cardImg.color = new Color(0.07f, 0.09f, 0.14f, 0.94f);

        // Card Top Glow Line
        GameObject topGlow = new GameObject("TopGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        topGlow.transform.SetParent(cardGO.transform, false);
        RectTransform topGlowRect = topGlow.GetComponent<RectTransform>();
        topGlowRect.anchorMin = new Vector2(0.05f, 1f);
        topGlowRect.anchorMax = new Vector2(0.95f, 1f);
        topGlowRect.pivot = new Vector2(0.5f, 1f);
        topGlowRect.sizeDelta = new Vector2(0, 3);
        Image topGlowImg = topGlow.GetComponent<Image>();
        topGlowImg.color = new Color(0.35f, 0.75f, 1.0f, 0.9f);

        // 4. Pre-Title ("THE CURSE IS BROKEN")
        GameObject preTitleGO = new GameObject("PreTitle", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        preTitleGO.transform.SetParent(cardGO.transform, false);
        RectTransform preTitleRect = preTitleGO.GetComponent<RectTransform>();
        preTitleRect.anchorMin = new Vector2(0.5f, 0.86f);
        preTitleRect.anchorMax = new Vector2(0.5f, 0.86f);
        preTitleRect.pivot = new Vector2(0.5f, 0.5f);
        preTitleRect.sizeDelta = new Vector2(600, 30);

        TextMeshProUGUI preTitleTMP = preTitleGO.GetComponent<TextMeshProUGUI>();
        preTitleTMP.text = preTitleText.ToUpper();
        preTitleTMP.fontSize = 14;
        preTitleTMP.fontStyle = FontStyles.Bold;
        preTitleTMP.characterSpacing = 18f;
        preTitleTMP.color = new Color(0.4f, 0.8f, 1f, 0.9f);
        preTitleTMP.alignment = TextAlignmentOptions.Center;

        // 5. Main Title ("END OF GAME")
        GameObject titleGO = new GameObject("MainTitle", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        titleGO.transform.SetParent(cardGO.transform, false);
        RectTransform titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 0.72f);
        titleRect.anchorMax = new Vector2(0.5f, 0.72f);
        titleRect.pivot = new Vector2(0.5f, 0.5f);
        titleRect.sizeDelta = new Vector2(620, 60);

        TextMeshProUGUI titleTMP = titleGO.GetComponent<TextMeshProUGUI>();
        titleTMP.text = titleText;
        titleTMP.fontSize = 42;
        titleTMP.fontStyle = FontStyles.Bold;
        titleTMP.characterSpacing = 8f;
        titleTMP.color = Color.white;
        titleTMP.alignment = TextAlignmentOptions.Center;

        // Subtle Divider Line
        GameObject divGO = new GameObject("Divider", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        divGO.transform.SetParent(cardGO.transform, false);
        RectTransform divRect = divGO.GetComponent<RectTransform>();
        divRect.anchorMin = new Vector2(0.2f, 0.62f);
        divRect.anchorMax = new Vector2(0.8f, 0.62f);
        divRect.pivot = new Vector2(0.5f, 0.5f);
        divRect.sizeDelta = new Vector2(0, 1.5f);
        Image divImg = divGO.GetComponent<Image>();
        divImg.color = new Color(0.3f, 0.4f, 0.55f, 0.5f);

        // 6. Message / Lore Text
        GameObject msgGO = new GameObject("MessageText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        msgGO.transform.SetParent(cardGO.transform, false);
        RectTransform msgRect = msgGO.GetComponent<RectTransform>();
        msgRect.anchorMin = new Vector2(0.5f, 0.48f);
        msgRect.anchorMax = new Vector2(0.5f, 0.48f);
        msgRect.pivot = new Vector2(0.5f, 0.5f);
        msgRect.sizeDelta = new Vector2(560, 70);

        TextMeshProUGUI msgTMP = msgGO.GetComponent<TextMeshProUGUI>();
        msgTMP.text = messageText;
        msgTMP.fontSize = 17;
        msgTMP.lineSpacing = 12f;
        msgTMP.color = new Color(0.82f, 0.86f, 0.92f, 0.95f);
        msgTMP.alignment = TextAlignmentOptions.Center;

        // 7. Buttons Container
        GameObject btnContainer = new GameObject("ButtonRow", typeof(RectTransform));
        btnContainer.transform.SetParent(cardGO.transform, false);
        RectTransform btnRowRect = btnContainer.GetComponent<RectTransform>();
        btnRowRect.anchorMin = new Vector2(0.5f, 0.22f);
        btnRowRect.anchorMax = new Vector2(0.5f, 0.22f);
        btnRowRect.pivot = new Vector2(0.5f, 0.5f);
        btnRowRect.sizeDelta = new Vector2(500, 52);

        // 7a. Restart Button
        CreateStyledButton(btnContainer.transform, new Vector2(-125, 0), new Vector2(210, 48), "RESTART STORY", new Color(0.18f, 0.48f, 0.92f, 0.95f), RestartGame);

        // 7b. Quit Button
        CreateStyledButton(btnContainer.transform, new Vector2(125, 0), new Vector2(210, 48), "QUIT GAME", new Color(0.22f, 0.25f, 0.32f, 0.95f), QuitGame);

        // 8. Footer Note ("Thank you for playing")
        GameObject footerGO = new GameObject("FooterNote", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        footerGO.transform.SetParent(cardGO.transform, false);
        RectTransform footerRect = footerGO.GetComponent<RectTransform>();
        footerRect.anchorMin = new Vector2(0.5f, 0.08f);
        footerRect.anchorMax = new Vector2(0.5f, 0.08f);
        footerRect.pivot = new Vector2(0.5f, 0.5f);
        footerRect.sizeDelta = new Vector2(500, 24);

        TextMeshProUGUI footerTMP = footerGO.GetComponent<TextMeshProUGUI>();
        footerTMP.text = footerText;
        footerTMP.fontSize = 13;
        footerTMP.fontStyle = FontStyles.Italic;
        footerTMP.color = new Color(0.55f, 0.6f, 0.7f, 0.75f);
        footerTMP.alignment = TextAlignmentOptions.Center;

        dynamicCanvasGO.SetActive(false);
    }

    private void CreateStyledButton(Transform parent, Vector2 anchoredPos, Vector2 size, string text, Color baseColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnGO = new GameObject(text.Replace(" ", "") + "Btn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnGO.transform.SetParent(parent, false);

        RectTransform rect = btnGO.GetComponent<RectTransform>();
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        Image img = btnGO.GetComponent<Image>();
        img.color = baseColor;

        Button btn = btnGO.GetComponent<Button>();
        btn.onClick.AddListener(onClick);

        ColorBlock cb = btn.colors;
        cb.normalColor = baseColor;
        cb.highlightedColor = new Color(baseColor.r + 0.15f, baseColor.g + 0.15f, baseColor.b + 0.15f, 1f);
        cb.pressedColor = new Color(baseColor.r * 0.7f, baseColor.g * 0.7f, baseColor.b * 0.7f, 1f);
        btn.colors = cb;

        GameObject txtGO = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        txtGO.transform.SetParent(btnGO.transform, false);
        RectTransform txtRect = txtGO.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.sizeDelta = Vector2.zero;

        TextMeshProUGUI tmp = txtGO.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = 15;
        tmp.fontStyle = FontStyles.Bold;
        tmp.characterSpacing = 3f;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
    }
}
