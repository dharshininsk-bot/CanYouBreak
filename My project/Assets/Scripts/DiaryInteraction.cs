using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class DiaryInteraction : MonoBehaviour
{
    [Header("Diary UI References")]
    public GameObject diaryCanvas;
    public Image diaryPage;
    public Sprite[] pages;

    [Header("Player Movement")]
    public Behaviour playerMovement;

    [Header("Interaction Prompt Text")]
    public string promptText = "Press [F] to Read Diary";

    private bool playerNearby = false;
    private bool diaryOpen = false;
    private int currentPage = 0;

    // Dynamic prompt UI elements
    private GameObject promptCanvasGO;
    private GameObject promptBoxGO;

    void Start()
    {
        if (diaryCanvas != null)
        {
            diaryCanvas.SetActive(false);
        }

        // Dynamically create prompt UI
        CreatePromptUI();

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        if (Keyboard.current == null)
            return;

        // Press F to toggle diary
        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            if (diaryOpen)
            {
                CloseDiary();
            }
            else if (playerNearby)
            {
                OpenDiary();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerNearby = true;
            if (!diaryOpen && promptBoxGO != null)
            {
                promptBoxGO.SetActive(true);
            }
            Debug.Log("Player entered diary interaction zone");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerNearby = false;
            if (promptBoxGO != null)
            {
                promptBoxGO.SetActive(false);
            }
            Debug.Log("Player left diary interaction zone");
        }
    }

    void OpenDiary()
    {
        diaryOpen = true;

        if (promptBoxGO != null)
        {
            promptBoxGO.SetActive(false);
        }

        if (diaryCanvas != null)
        {
            diaryCanvas.SetActive(true);
        }

        currentPage = 0;
        if (diaryPage != null && pages != null && pages.Length > 0)
        {
            diaryPage.sprite = pages[currentPage];
        }

        // Stop player movement
        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }

        // Show mouse
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        Debug.Log("Diary OPENED");
    }

    void CloseDiary()
    {
        diaryOpen = false;

        if (diaryCanvas != null)
        {
            diaryCanvas.SetActive(false);
        }

        if (playerNearby && promptBoxGO != null)
        {
            promptBoxGO.SetActive(true);
        }

        // Resume player movement
        if (playerMovement != null)
        {
            playerMovement.enabled = true;
        }

        // Hide mouse
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        Debug.Log("Diary CLOSED");
    }

    public void NextPage()
    {
        if (pages != null && currentPage < pages.Length - 1)
        {
            currentPage++;
            if (diaryPage != null)
            {
                diaryPage.sprite = pages[currentPage];
            }
        }
    }

    public void PreviousPage()
    {
        if (currentPage > 0)
        {
            currentPage--;
            if (diaryPage != null)
            {
                diaryPage.sprite = pages[currentPage];
            }
        }
    }

    private void CreatePromptUI()
    {
        promptCanvasGO = new GameObject("DiaryPromptCanvas");
        Canvas canvas = promptCanvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 998;

        CanvasScaler scaler = promptCanvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        promptCanvasGO.AddComponent<GraphicRaycaster>();

        // Dynamic Popup Box at Bottom Center
        promptBoxGO = new GameObject("PromptBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        promptBoxGO.transform.SetParent(promptCanvasGO.transform, false);

        RectTransform rect = promptBoxGO.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.15f);
        rect.anchorMax = new Vector2(0.5f, 0.15f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(320, 60);

        Image img = promptBoxGO.GetComponent<Image>();
        img.color = new Color(0.1f, 0.13f, 0.18f, 0.9f);

        Button btn = promptBoxGO.GetComponent<Button>();
        btn.onClick.AddListener(OpenDiary);

        GameObject txtObj = new GameObject("PromptText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(promptBoxGO.transform, false);

        RectTransform txtRect = txtObj.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.sizeDelta = Vector2.zero;

        TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
        tmp.text = promptText;
        tmp.fontSize = 20;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.verticalAlignment = VerticalAlignmentOptions.Middle;

        promptBoxGO.SetActive(false);
    }
}