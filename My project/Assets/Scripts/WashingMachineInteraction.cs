using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class WashingMachineInteraction : MonoBehaviour
{
    [Header("Objects to Disappear")]
    [Tooltip("Drag the GameObjects (e.g., clothes pile, basket, laundry detergent) that should vanish when you interact.")]
    public GameObject[] objectsToDisappear;

    [Header("Spatial 3D Audio Settings")]
    [Tooltip("AudioSource for the washing machine (3D spatial audio).")]
    public AudioSource washingAudioSource;
    [Tooltip("Sound clip of the washing machine running/spinning.")]
    public AudioClip washingSoundClip;
    [Range(0f, 1f)]
    public float volume = 1f;
    [Tooltip("Distance in meters within which the sound is heard at full volume.")]
    public float minSoundDistance = 1f;
    [Tooltip("Distance in meters beyond which the sound completely fades out.")]
    public float maxSoundDistance = 12f;

    [Header("Interaction Prompt UI")]
    public string promptText = "Press [F] to Start Washing Machine";
    public string completedPromptText = "Washing Machine Running";
    [Tooltip("Optional custom UI Canvas/GameObject. If left empty, a clean prompt popup is generated automatically.")]
    public GameObject customPromptUI;
    public TMP_Text customPromptTMP;

    [Header("Behavior Settings")]
    [Tooltip("If true, this interaction can only be performed once.")]
    public bool oneTimeUse = true;

    [Header("Events")]
    public UnityEvent onWashingStarted;

    // Internal state
    private bool playerNearby = false;
    private bool isRunning = false;
    private bool hasBeenUsed = false;

    // Auto-generated UI elements
    private GameObject generatedCanvasGO;
    private GameObject promptBoxGO;
    private TextMeshProUGUI promptTextUI;

    void Start()
    {
        // 1. Setup Spatial 3D AudioSource
        if (washingAudioSource == null)
            washingAudioSource = GetComponent<AudioSource>() ?? GetComponentInParent<AudioSource>() ?? GetComponentInChildren<AudioSource>();

        if (washingAudioSource == null)
            washingAudioSource = gameObject.AddComponent<AudioSource>();

        // Enable 3D Spatial Sound
        washingAudioSource.spatialBlend = 1.0f; // 1.0 = full 3D spatial audio
        washingAudioSource.rolloffMode = AudioRolloffMode.Linear;
        washingAudioSource.minDistance = minSoundDistance;
        washingAudioSource.maxDistance = maxSoundDistance;
        washingAudioSource.loop = true;
        washingAudioSource.playOnAwake = false;
        washingAudioSource.volume = volume;

        if (washingSoundClip != null)
        {
            washingAudioSource.clip = washingSoundClip;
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

        if (Keyboard.current.fKey.wasPressedThisFrame && playerNearby)
        {
            if (!isRunning && (!oneTimeUse || !hasBeenUsed))
            {
                StartWashingMachine();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerNearby = true;
            if (!oneTimeUse || !hasBeenUsed)
            {
                ShowPrompt();
            }
            Debug.Log("Player entered washing machine interaction zone.");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerNearby = false;
            HidePrompt();
            Debug.Log("Player left washing machine interaction zone.");
        }
    }

    public void StartWashingMachine()
    {
        isRunning = true;
        hasBeenUsed = true;

        // 1. Disappear specified GameObjects (e.g. clothes)
        if (objectsToDisappear != null)
        {
            foreach (GameObject obj in objectsToDisappear)
            {
                if (obj != null)
                {
                    obj.SetActive(false);
                    Debug.Log($"Disappeared object: {obj.name}");
                }
            }
        }

        // 2. Start 3D Spatial Audio
        if (washingAudioSource != null)
        {
            if (washingSoundClip != null && washingAudioSource.clip != washingSoundClip)
            {
                washingAudioSource.clip = washingSoundClip;
            }

            washingAudioSource.spatialBlend = 1.0f; // Ensure 3D audio is active
            washingAudioSource.volume = volume;
            washingAudioSource.loop = true;
            washingAudioSource.Play();
        }

        // 3. Update or hide prompt
        if (oneTimeUse)
        {
            HidePrompt();
        }
        else
        {
            UpdatePromptText(completedPromptText);
        }

        onWashingStarted?.Invoke();
        Debug.Log("Washing machine started with 3D spatial audio.");
    }

    private void ShowPrompt()
    {
        UpdatePromptText(isRunning ? completedPromptText : promptText);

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

    private void UpdatePromptText(string text)
    {
        if (customPromptTMP != null)
            customPromptTMP.text = text;

        if (promptTextUI != null)
            promptTextUI.text = text;
    }

    private void CreateDynamicPromptUI()
    {
        // Screen Space UI Canvas
        generatedCanvasGO = new GameObject("WashingMachinePromptCanvas");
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
        promptBoxGO = new GameObject("WMPromptBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        promptBoxGO.transform.SetParent(generatedCanvasGO.transform, false);

        RectTransform rect = promptBoxGO.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.15f);
        rect.anchorMax = new Vector2(0.5f, 0.15f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(340, 55);

        Image img = promptBoxGO.GetComponent<Image>();
        img.color = new Color(0.12f, 0.15f, 0.22f, 0.9f);

        // Prompt Text
        GameObject txtObj = new GameObject("WMPromptText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(promptBoxGO.transform, false);

        RectTransform txtRect = txtObj.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.sizeDelta = Vector2.zero;

        promptTextUI = txtObj.GetComponent<TextMeshProUGUI>();
        promptTextUI.text = promptText;
        promptTextUI.fontSize = 20;
        promptTextUI.color = Color.white;
        promptTextUI.alignment = TextAlignmentOptions.Center;
        promptTextUI.verticalAlignment = VerticalAlignmentOptions.Middle;
    }
}
