using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class StoveInteraction : MonoBehaviour
{
    [Header("Cooking Timer")]
    [Tooltip("How long (in seconds) the stove cooks before automatically turning OFF.")]
    public float cookingDuration = 10f;

    [Header("Audio Settings")]
    [Tooltip("AudioSource that will play the cooking sound (sizzle/boil/fry).")]
    public AudioSource cookingAudioSource;
    [Tooltip("Optional audio clip to assign (will loop while stove is ON).")]
    public AudioClip cookingSoundClip;
    [Range(0f, 1f)]
    public float cookingVolume = 1f;

    [Header("Interaction Prompt UI")]
    [Tooltip("Text shown when stove is OFF.")]
    public string cookPromptText = "Press [F] to Cook";
    [Tooltip("Text shown while stove is currently cooking.")]
    public string cookingInProgressText = "Cooking in progress...";
    [Tooltip("Optional custom UI Canvas/GameObject. If left empty, a clean UI popup is generated automatically.")]
    public GameObject customPromptUI;
    [Tooltip("Optional TextMeshPro reference in your custom UI.")]
    public TMP_Text customPromptTMP;

    [Header("Visual Effects (Optional)")]
    [Tooltip("Optional particle system (e.g. fire/steam/smoke) or light to activate while cooking.")]
    public GameObject stoveEffects;

    [Header("Events")]
    public UnityEvent onStoveTurnedOn;
    public UnityEvent onStoveTurnedOff;

    // Internal state
    private bool playerNearby = false;
    private bool isCooking = false;
    private Coroutine cookingTimerCoroutine;

    // Auto-generated UI elements
    private GameObject generatedCanvasGO;
    private GameObject promptBoxGO;
    private TextMeshProUGUI promptTextUI;

    void Start()
    {
        // 1. Setup AudioSource
        if (cookingAudioSource == null)
            cookingAudioSource = GetComponent<AudioSource>() ?? GetComponentInParent<AudioSource>() ?? GetComponentInChildren<AudioSource>();

        if (cookingAudioSource == null)
            cookingAudioSource = gameObject.AddComponent<AudioSource>();

        if (cookingSoundClip != null)
        {
            cookingAudioSource.clip = cookingSoundClip;
        }

        cookingAudioSource.loop = true;
        cookingAudioSource.playOnAwake = false;
        cookingAudioSource.volume = cookingVolume;

        // Ensure stove starts turned off
        if (cookingAudioSource.isPlaying)
        {
            cookingAudioSource.Stop();
        }

        if (stoveEffects != null)
        {
            stoveEffects.SetActive(false);
        }

        // 2. Setup UI
        if (customPromptUI == null)
        {
            CreateDynamicPromptUI();
        }
        else
        {
            customPromptUI.SetActive(false);
        }

        HidePrompt();
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        // Press F to start cooking (only if not already cooking)
        if (Keyboard.current.fKey.wasPressedThisFrame && playerNearby && !isCooking)
        {
            StartCooking();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerNearby = true;
            ShowPrompt();
            Debug.Log("Player entered stove interaction zone.");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerNearby = false;
            HidePrompt();
            Debug.Log("Player left stove interaction zone.");
        }
    }

    public void StartCooking()
    {
        isCooking = true;

        if (cookingAudioSource != null)
        {
            if (cookingSoundClip != null && cookingAudioSource.clip != cookingSoundClip)
            {
                cookingAudioSource.clip = cookingSoundClip;
            }

            cookingAudioSource.volume = cookingVolume;
            cookingAudioSource.loop = true;
            cookingAudioSource.Play();
        }

        if (stoveEffects != null)
        {
            stoveEffects.SetActive(true);
        }

        UpdatePromptText();
        onStoveTurnedOn?.Invoke();
        Debug.Log($"Stove started cooking. Will automatically turn off after {cookingDuration} seconds.");

        if (cookingTimerCoroutine != null)
            StopCoroutine(cookingTimerCoroutine);

        cookingTimerCoroutine = StartCoroutine(AutoTurnOffRoutine());
    }

    private IEnumerator AutoTurnOffRoutine()
    {
        yield return new WaitForSeconds(cookingDuration);
        StopCooking();
    }

    public void StopCooking()
    {
        isCooking = false;

        if (cookingTimerCoroutine != null)
        {
            StopCoroutine(cookingTimerCoroutine);
            cookingTimerCoroutine = null;
        }

        if (cookingAudioSource != null && cookingAudioSource.isPlaying)
        {
            cookingAudioSource.Stop();
        }

        if (stoveEffects != null)
        {
            stoveEffects.SetActive(false);
        }

        UpdatePromptText();
        onStoveTurnedOff?.Invoke();
        Debug.Log("Stove automatically turned OFF after cooking.");
    }

    private void ShowPrompt()
    {
        UpdatePromptText();

        if (customPromptUI != null)
            customPromptUI.SetActive(true);

        if (promptBoxGO != null)
            promptBoxGO.SetActive(true);
    }

    private void HidePrompt()
    {
        if (customPromptUI != null)
            customPromptUI.SetActive(false);

        if (promptBoxGO != null)
            promptBoxGO.SetActive(false);
    }

    private void UpdatePromptText()
    {
        string currentText = isCooking ? cookingInProgressText : cookPromptText;

        if (customPromptTMP != null)
            customPromptTMP.text = currentText;

        if (promptTextUI != null)
            promptTextUI.text = currentText;
    }

    private void CreateDynamicPromptUI()
    {
        // Screen Space UI Canvas
        generatedCanvasGO = new GameObject("StovePromptCanvas");
        Canvas canvas = generatedCanvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 998;

        CanvasScaler scaler = generatedCanvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        generatedCanvasGO.AddComponent<GraphicRaycaster>();

        // Prompt Box
        promptBoxGO = new GameObject("StovePromptBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        promptBoxGO.transform.SetParent(generatedCanvasGO.transform, false);

        RectTransform rect = promptBoxGO.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.15f);
        rect.anchorMax = new Vector2(0.5f, 0.15f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(300, 55);

        Image img = promptBoxGO.GetComponent<Image>();
        img.color = new Color(0.12f, 0.15f, 0.22f, 0.9f);

        // Prompt Text
        GameObject txtObj = new GameObject("StovePromptText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(promptBoxGO.transform, false);

        RectTransform txtRect = txtObj.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.sizeDelta = Vector2.zero;

        promptTextUI = txtObj.GetComponent<TextMeshProUGUI>();
        promptTextUI.text = cookPromptText;
        promptTextUI.fontSize = 20;
        promptTextUI.color = Color.white;
        promptTextUI.alignment = TextAlignmentOptions.Center;
        promptTextUI.verticalAlignment = VerticalAlignmentOptions.Middle;
    }
}
