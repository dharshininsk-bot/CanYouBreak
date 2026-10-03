using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class DiaryInteraction : MonoBehaviour
{
    [Header("Diary UI References")]
    public GameObject diaryCanvas;
    public Image diaryPage;
    
    [Header("Diary Pages (Before Call)")]
    [Tooltip("Normal diary pages (Page 1, Page 2, Page 3, Page 4).")]
    public Sprite[] pages;

    [Header("Diary Pages (After Phone Call)")]
    [Tooltip("Single slot for Page 3 changed image (e.g. Page3changed.png).")]
    public Sprite changedPage3;
    [Tooltip("Optional: Complete list of changed pages after the phone call.")]
    public Sprite[] changedPages;

    [Header("Player Movement")]
    public Behaviour playerMovement;

    [Header("Interaction Prompt Text")]
    public string promptText = "Press [F] to Read Diary";

    // Global static flag indicating whether story changed after phone call
    public static bool isStoryChanged = false;

    private bool playerNearby = false;
    private bool diaryOpen = false;
    private int currentPage = 0;

    // Dynamic prompt UI elements
    private GameObject promptCanvasGO;
    private GameObject promptBoxGO;

    void Start()
    {
#if UNITY_EDITOR
        // Auto-assign Page3changed if empty in editor
        if (changedPage3 == null)
        {
            changedPage3 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/DiaryPages/Page3changed.png");
        }
        if (pages == null || pages.Length == 0)
        {
            pages = new Sprite[]
            {
                UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/DiaryPages/Page1.png"),
                UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/DiaryPages/Page2.png"),
                UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/DiaryPages/Page3.png"),
                UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/DiaryPages/Page4.png")
            };
        }
#endif

        if (diaryCanvas != null)
        {
            diaryCanvas.SetActive(false);
        }

        // Auto-find player movement if not assigned
        if (playerMovement == null)
        {
            playerMovement = FindFirstObjectByType<PlayerMovement>();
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

    private Sprite[] GetActivePages()
    {
        // If story has changed after the call, return changed pages
        if (isStoryChanged)
        {
            if (changedPages != null && changedPages.Length > 0)
            {
                return changedPages;
            }

            if (changedPage3 != null && pages != null && pages.Length >= 3)
            {
                Sprite[] modified = (Sprite[])pages.Clone();
                modified[2] = changedPage3; // Index 2 is Page 3
                return modified;
            }
        }

        return pages;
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

        Sprite[] activePages = GetActivePages();
        currentPage = 0;

        if (diaryPage != null && activePages != null && activePages.Length > 0)
        {
            diaryPage.sprite = activePages[currentPage];
        }

        // Stop player movement
        if (playerMovement == null)
        {
            playerMovement = FindFirstObjectByType<PlayerMovement>();
        }

        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }

        // Show mouse
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        Debug.Log($"Diary OPENED (Changed state: {isStoryChanged})");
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
        Sprite[] activePages = GetActivePages();

        if (activePages != null && currentPage < activePages.Length - 1)
        {
            currentPage++;
            if (diaryPage != null)
            {
                diaryPage.sprite = activePages[currentPage];
            }
        }
    }

    public void PreviousPage()
    {
        Sprite[] activePages = GetActivePages();

        if (currentPage > 0 && activePages != null)
        {
            currentPage--;
            if (diaryPage != null)
            {
                diaryPage.sprite = activePages[currentPage];
            }
        }
    }

    public void TriggerDiaryChange()
    {
        isStoryChanged = true;
        Debug.Log("[DiaryInteraction] Diary has been changed!");
    }

    public void SetPages(Sprite[] newPages)
    {
        if (newPages != null && newPages.Length > 0)
        {
            pages = newPages;
            isStoryChanged = true;
            if (diaryPage != null && currentPage < pages.Length)
            {
                diaryPage.sprite = pages[currentPage];
            }
            Debug.Log("[DiaryInteraction] Diary pages updated with new sprite pages!");
        }
    }

    public void SetPageSprite(int pageIndex, Sprite newSprite)
    {
        if (pages != null && pageIndex >= 0 && pageIndex < pages.Length && newSprite != null)
        {
            pages[pageIndex] = newSprite;
            isStoryChanged = true;
            if (diaryPage != null && currentPage == pageIndex)
            {
                diaryPage.sprite = pages[currentPage];
            }
            Debug.Log($"[DiaryInteraction] Diary Page {pageIndex + 1} updated to {newSprite.name}!");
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