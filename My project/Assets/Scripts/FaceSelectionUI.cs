using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class FaceSelectionUI : MonoBehaviour
{
    [Header("Player Movement Reference")]
    public Behaviour playerMovement;

    [Header("Interaction Prompt")]
    public string promptText = "Press [F] to Sketch Face";

    [Header("Face Sprites (Auto Loaded from Assets/face/)")]
    public Sprite face1;
    public Sprite face2;

    public Sprite face11;
    public Sprite face12;

    public Sprite face21;
    public Sprite face22;

    public Sprite face111;
    public Sprite face112;

    public Sprite face121;
    public Sprite face122;

    public Sprite face211;
    public Sprite face212;

    public Sprite face221;
    public Sprite face222;

    [Header("Flow Control")]
    [Tooltip("If true, the notepad cannot be used until the phone call is finished.")]
    public bool requireCallFinished = true;
    public static bool isCallFinished = false;

    [Header("Saved Final Result")]
    public Sprite savedFinalFace;
    public bool isSketchCompleted = false;
    public static bool isTaskCompleted = false;

    [Header("Events")]
    public UnityEvent<Sprite> onFaceSelected;

    // Internal state
    private bool playerNearby = false;
    private bool menuOpen = false;
    private string currentChoice = "";

    // Dynamic UI elements
    private GameObject dynamicCanvasGO;
    private GameObject promptCanvasGO;
    private GameObject pickupPromptGO;
    private TMP_Text dynamicStepTitle;
    private Image dynamicPreviewImg;
    private GameObject dynamicPreviewPlaceholder;
    private GameObject dynamicOptionsContainer;
    private Image dynamicOption1Img;
    private Image dynamicOption2Img;
    private Button dynamicOption1Btn;
    private Button dynamicOption2Btn;
    private GameObject dynamicFinishBtnGO;

    void Start()
    {
        // Auto-find player movement if not assigned
        if (playerMovement == null)
        {
            playerMovement = FindFirstObjectByType<PlayerMovement>();
        }

        // Auto load sprites from Assets/face/ if empty
        LoadDefaultSprites();

        // Create UI dynamically in code
        CreateDynamicUI();

        isTaskCompleted = isSketchCompleted;

        if (pickupPromptGO != null)
        {
            pickupPromptGO.SetActive(false);
        }

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    void LoadDefaultSprites()
    {
#if UNITY_EDITOR
        if (face1 == null) face1 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/face/1.png");
        if (face2 == null) face2 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/face/2.png");
        if (face11 == null) face11 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/face/11.png");
        if (face12 == null) face12 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/face/12.png");
        if (face21 == null) face21 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/face/21.png");
        if (face22 == null) face22 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/face/22.png");
        if (face111 == null) face111 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/face/111.png");
        if (face112 == null) face112 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/face/112.png");
        if (face121 == null) face121 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/face/121.png");
        if (face122 == null) face122 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/face/122.png");
        if (face211 == null) face211 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/face/211.png");
        if (face212 == null) face212 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/face/212.png");
        if (face221 == null) face221 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/face/221.png");
        if (face222 == null) face222 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/face/222.png");
#endif
    }

    void Update()
    {
        if (menuOpen)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            return;
        }

        if (requireCallFinished && !isCallFinished)
            return;

        if (Keyboard.current == null) return;

        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            if (playerNearby)
            {
                OpenMenu();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerNearby = true;
            if (requireCallFinished && !isCallFinished)
            {
                // Phone call not done yet -> do not prompt
                return;
            }

            if (!menuOpen && pickupPromptGO != null)
            {
                pickupPromptGO.SetActive(true);
            }
            Debug.Log("Player entered face selection zone");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerNearby = false;
            if (pickupPromptGO != null)
            {
                pickupPromptGO.SetActive(false);
            }
            Debug.Log("Player left face selection zone");
        }
    }

    public void OpenMenu()
    {
        menuOpen = true;

        if (pickupPromptGO != null) pickupPromptGO.SetActive(false);
        if (dynamicCanvasGO != null) dynamicCanvasGO.SetActive(true);

        // Stop player movement
        if (playerMovement == null)
        {
            playerMovement = FindFirstObjectByType<PlayerMovement>();
        }

        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }

        // Unlock mouse cursor
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // If sketch is already finished from before -> show only the final sketch
        if (isSketchCompleted && savedFinalFace != null)
        {
            ShowCompletedSketchView();
            return;
        }

        // Otherwise, start step-by-step drawing
        currentChoice = "";
        UpdateTitle("<color=#66B2FF><b>SKETCHING THE FACE</b></color>\n<size=75%>Step 1 of 3: Choose the base face</size>");

        if (dynamicOptionsContainer != null) dynamicOptionsContainer.SetActive(true);
        if (dynamicFinishBtnGO != null) dynamicFinishBtnGO.SetActive(false);

        SetSidePreview(null);
        SetOptions(face1, face2);
        SetButtonActions("1", "2");
    }

    private void ShowCompletedSketchView()
    {
        UpdateTitle("<color=#55FF88><b>COMPLETED SKETCH</b></color>\n<size=75%>Your finished memory drawing</size>");

        // Hide options container
        if (dynamicOptionsContainer != null) dynamicOptionsContainer.SetActive(false);

        // Display final saved sketch on the side canvas
        SetSidePreview(savedFinalFace);

        // Show Close / Finish button
        if (dynamicFinishBtnGO != null) dynamicFinishBtnGO.SetActive(true);
    }

    public void CloseMenu()
    {
        menuOpen = false;

        if (dynamicCanvasGO != null) dynamicCanvasGO.SetActive(false);

        // Resume player movement
        if (playerMovement != null)
        {
            playerMovement.enabled = true;
        }

        // Lock mouse
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        if (playerNearby && pickupPromptGO != null)
        {
            pickupPromptGO.SetActive(true);
        }
    }

    private void SetOptions(Sprite s1, Sprite s2)
    {
        if (dynamicOption1Img != null) dynamicOption1Img.sprite = s1;
        if (dynamicOption2Img != null) dynamicOption2Img.sprite = s2;
    }

    private void SetSidePreview(Sprite s)
    {
        if (dynamicPreviewImg != null)
        {
            dynamicPreviewImg.sprite = s;
            dynamicPreviewImg.gameObject.SetActive(s != null);
        }

        if (dynamicPreviewPlaceholder != null)
        {
            dynamicPreviewPlaceholder.SetActive(s == null);
        }
    }

    private void UpdateTitle(string text)
    {
        if (dynamicStepTitle != null) dynamicStepTitle.text = text;
    }

    private void SetButtonActions(string choice1, string choice2)
    {
        if (dynamicOption1Btn != null)
        {
            dynamicOption1Btn.onClick.RemoveAllListeners();
            dynamicOption1Btn.onClick.AddListener(() => Choose(choice1));
        }

        if (dynamicOption2Btn != null)
        {
            dynamicOption2Btn.onClick.RemoveAllListeners();
            dynamicOption2Btn.onClick.AddListener(() => Choose(choice2));
        }
    }

    public void Choose(string choice)
    {
        currentChoice = choice;
        Debug.Log("Player selected face step: " + choice);

        // Level 1 -> Level 2
        if (choice == "1")
        {
            SetSidePreview(face1);
            SetOptions(face11, face12);
            UpdateTitle("<color=#66B2FF><b>SKETCHING THE FACE</b></color>\n<size=75%>Step 2 of 3: Choose facial structure</size>");
            SetButtonActions("11", "12");
            return;
        }

        if (choice == "2")
        {
            SetSidePreview(face2);
            SetOptions(face21, face22);
            UpdateTitle("<color=#66B2FF><b>SKETCHING THE FACE</b></color>\n<size=75%>Step 2 of 3: Choose facial structure</size>");
            SetButtonActions("21", "22");
            return;
        }

        // Level 2 -> Level 3
        if (choice == "11")
        {
            SetSidePreview(face11);
            SetOptions(face111, face112);
            UpdateTitle("<color=#66B2FF><b>SKETCHING THE FACE</b></color>\n<size=75%>Step 3 of 3: Choose the final details</size>");
            SetButtonActions("111", "112");
            return;
        }

        if (choice == "12")
        {
            SetSidePreview(face12);
            SetOptions(face121, face122);
            UpdateTitle("<color=#66B2FF><b>SKETCHING THE FACE</b></color>\n<size=75%>Step 3 of 3: Choose the final details</size>");
            SetButtonActions("121", "122");
            return;
        }

        if (choice == "21")
        {
            SetSidePreview(face21);
            SetOptions(face211, face212);
            UpdateTitle("<color=#66B2FF><b>SKETCHING THE FACE</b></color>\n<size=75%>Step 3 of 3: Choose the final details</size>");
            SetButtonActions("211", "212");
            return;
        }

        if (choice == "22")
        {
            SetSidePreview(face22);
            SetOptions(face221, face222);
            UpdateTitle("<color=#66B2FF><b>SKETCHING THE FACE</b></color>\n<size=75%>Step 3 of 3: Choose the final details</size>");
            SetButtonActions("221", "222");
            return;
        }

        // Final Level selections
        Sprite finalSprite = null;
        if (choice == "111") finalSprite = face111;
        else if (choice == "112") finalSprite = face112;
        else if (choice == "121") finalSprite = face121;
        else if (choice == "122") finalSprite = face122;
        else if (choice == "211") finalSprite = face211;
        else if (choice == "212") finalSprite = face212;
        else if (choice == "221") finalSprite = face221;
        else if (choice == "222") finalSprite = face222;

        FinishSelection(finalSprite);
    }

    void FinishSelection(Sprite finalSprite)
    {
        savedFinalFace = finalSprite;
        isSketchCompleted = true;
        isTaskCompleted = true;

        SetSidePreview(finalSprite);
        UpdateTitle("<color=#55FF88><b>Face Reconstruction Complete!</b></color>\n<size=75%>Sketch saved to your notebook</size>");
        Debug.Log("FINAL FACE SAVED: " + currentChoice);

        if (dynamicOptionsContainer != null) dynamicOptionsContainer.SetActive(false);
        if (dynamicFinishBtnGO != null) dynamicFinishBtnGO.SetActive(true);

        // Trigger Phase 3: 30s progressive full tunnel vision to complete pitch black
        PeripheralVisionEffect vision = FindFirstObjectByType<PeripheralVisionEffect>();
        if (vision != null)
        {
            vision.TriggerFullBlackoutTunnel(30f);
        }

        onFaceSelected?.Invoke(finalSprite);
    }

    private void EnsureEventSystem()
    {
        if (UnityEngine.EventSystems.EventSystem.current == null)
        {
            GameObject esGO = new GameObject("EventSystem");
            esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGO.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
        else
        {
            var legacy = UnityEngine.EventSystems.EventSystem.current.GetComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            if (legacy != null)
            {
                Destroy(legacy);
            }
            if (UnityEngine.EventSystems.EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() == null)
            {
                UnityEngine.EventSystems.EventSystem.current.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
        }
    }

    private void CreateDynamicUI()
    {
        EnsureEventSystem();

        // 1. Prompt Canvas
        promptCanvasGO = new GameObject("FacePromptCanvas");
        Canvas pCanvas = promptCanvasGO.AddComponent<Canvas>();
        pCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        pCanvas.sortingOrder = 998;

        CanvasScaler pScaler = promptCanvasGO.AddComponent<CanvasScaler>();
        pScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        pScaler.referenceResolution = new Vector2(1920, 1080);
        pScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        pScaler.matchWidthOrHeight = 0.5f;

        promptCanvasGO.AddComponent<GraphicRaycaster>();

        pickupPromptGO = new GameObject("PromptBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        pickupPromptGO.transform.SetParent(promptCanvasGO.transform, false);

        RectTransform pRect = pickupPromptGO.GetComponent<RectTransform>();
        pRect.anchorMin = new Vector2(0.5f, 0.15f);
        pRect.anchorMax = new Vector2(0.5f, 0.15f);
        pRect.pivot = new Vector2(0.5f, 0.5f);
        pRect.sizeDelta = new Vector2(320, 60);

        Image pImg = pickupPromptGO.GetComponent<Image>();
        pImg.color = new Color(0.1f, 0.13f, 0.18f, 0.92f);

        Button pBtn = pickupPromptGO.GetComponent<Button>();
        pBtn.onClick.AddListener(OpenMenu);

        GameObject pTxtObj = new GameObject("PromptText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        pTxtObj.transform.SetParent(pickupPromptGO.transform, false);

        RectTransform pTxtRect = pTxtObj.GetComponent<RectTransform>();
        pTxtRect.anchorMin = Vector2.zero;
        pTxtRect.anchorMax = Vector2.one;
        pTxtRect.sizeDelta = Vector2.zero;

        TextMeshProUGUI pTmp = pTxtObj.GetComponent<TextMeshProUGUI>();
        pTmp.text = promptText;
        pTmp.fontSize = 20;
        pTmp.color = Color.white;
        pTmp.alignment = TextAlignmentOptions.Center;
        pTmp.verticalAlignment = VerticalAlignmentOptions.Middle;
        pTmp.raycastTarget = false;

        // 2. Main Face Selection Canvas
        dynamicCanvasGO = new GameObject("FaceSelectionCanvas");
        Canvas canvasComp = dynamicCanvasGO.AddComponent<Canvas>();
        canvasComp.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasComp.sortingOrder = 999;

        CanvasScaler scaler = dynamicCanvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        dynamicCanvasGO.AddComponent<GraphicRaycaster>();

        // Dark Overlay Background
        GameObject bgObj = new GameObject("DarkOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgObj.transform.SetParent(dynamicCanvasGO.transform, false);

        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        Image bgImg = bgObj.GetComponent<Image>();
        bgImg.color = new Color(0.04f, 0.06f, 0.09f, 0.94f);
        bgImg.raycastTarget = false;

        // Central Window
        GameObject centerBox = new GameObject("CentralWindow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        centerBox.transform.SetParent(bgObj.transform, false);

        RectTransform cRect = centerBox.GetComponent<RectTransform>();
        cRect.anchorMin = new Vector2(0.06f, 0.06f);
        cRect.anchorMax = new Vector2(0.94f, 0.94f);
        cRect.sizeDelta = Vector2.zero;

        Image cImg = centerBox.GetComponent<Image>();
        cImg.color = new Color(0.08f, 0.10f, 0.14f, 0.96f);
        cImg.raycastTarget = false;

        // Header Title
        GameObject titleObj = new GameObject("TitleText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        titleObj.transform.SetParent(centerBox.transform, false);

        RectTransform tRect = titleObj.GetComponent<RectTransform>();
        tRect.anchorMin = new Vector2(0.05f, 0.88f);
        tRect.anchorMax = new Vector2(0.95f, 0.98f);
        tRect.sizeDelta = Vector2.zero;

        dynamicStepTitle = titleObj.GetComponent<TextMeshProUGUI>();
        dynamicStepTitle.text = "Step 1 of 3: Choose the base face";
        dynamicStepTitle.fontSize = 24;
        dynamicStepTitle.color = Color.white;
        dynamicStepTitle.alignment = TextAlignmentOptions.Center;
        dynamicStepTitle.verticalAlignment = VerticalAlignmentOptions.Middle;
        dynamicStepTitle.raycastTarget = false;

        // Close / Exit Button (Top Right)
        GameObject closeBtnObj = new GameObject("CloseBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        closeBtnObj.transform.SetParent(centerBox.transform, false);

        RectTransform closeRect = closeBtnObj.GetComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(0.94f, 0.91f);
        closeRect.anchorMax = new Vector2(0.98f, 0.97f);
        closeRect.sizeDelta = Vector2.zero;

        Image closeImg = closeBtnObj.GetComponent<Image>();
        closeImg.color = new Color(0.8f, 0.2f, 0.2f, 0.85f);

        Button closeBtn = closeBtnObj.GetComponent<Button>();
        closeBtn.onClick.AddListener(CloseMenu);

        GameObject closeTxtObj = new GameObject("X", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        closeTxtObj.transform.SetParent(closeBtnObj.transform, false);

        RectTransform clTxtRect = closeTxtObj.GetComponent<RectTransform>();
        clTxtRect.anchorMin = Vector2.zero;
        clTxtRect.anchorMax = Vector2.one;
        clTxtRect.sizeDelta = Vector2.zero;

        TextMeshProUGUI clTmp = closeTxtObj.GetComponent<TextMeshProUGUI>();
        clTmp.text = "✕";
        clTmp.fontSize = 20;
        clTmp.color = Color.white;
        clTmp.alignment = TextAlignmentOptions.Center;
        clTmp.verticalAlignment = VerticalAlignmentOptions.Middle;
        clTmp.raycastTarget = false;

        // ========================================================
        // LEFT PANEL: CURRENT DRAWING / SKETCHPAD (WHITE BACKGROUND)
        // ========================================================
        GameObject sketchSidePanel = new GameObject("SketchSidePanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        sketchSidePanel.transform.SetParent(centerBox.transform, false);

        RectTransform spRect = sketchSidePanel.GetComponent<RectTransform>();
        spRect.anchorMin = new Vector2(0.04f, 0.12f);
        spRect.anchorMax = new Vector2(0.38f, 0.86f);
        spRect.sizeDelta = Vector2.zero;

        Image spImg = sketchSidePanel.GetComponent<Image>();
        spImg.color = new Color(0.13f, 0.16f, 0.22f, 1f);
        spImg.raycastTarget = false;

        // Label above sketch
        GameObject spLabelObj = new GameObject("SketchLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        spLabelObj.transform.SetParent(sketchSidePanel.transform, false);

        RectTransform splRect = spLabelObj.GetComponent<RectTransform>();
        splRect.anchorMin = new Vector2(0.05f, 0.90f);
        splRect.anchorMax = new Vector2(0.95f, 0.98f);
        splRect.sizeDelta = Vector2.zero;

        TextMeshProUGUI splTmp = spLabelObj.GetComponent<TextMeshProUGUI>();
        splTmp.text = "CURRENT SKETCH";
        splTmp.fontSize = 18;
        splTmp.fontStyle = FontStyles.Bold;
        splTmp.color = new Color(0.9f, 0.75f, 0.3f, 1f);
        splTmp.alignment = TextAlignmentOptions.Center;
        splTmp.raycastTarget = false;

        // WHITE PAPER CANVAS FOR SKETCH
        GameObject paperCanvas = new GameObject("WhitePaperCanvas", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        paperCanvas.transform.SetParent(sketchSidePanel.transform, false);

        RectTransform paperRect = paperCanvas.GetComponent<RectTransform>();
        paperRect.anchorMin = new Vector2(0.06f, 0.05f);
        paperRect.anchorMax = new Vector2(0.94f, 0.88f);
        paperRect.sizeDelta = Vector2.zero;

        Image paperImg = paperCanvas.GetComponent<Image>();
        paperImg.color = Color.white; // Pure white background for sketch
        paperImg.raycastTarget = false;

        // Face image on paper
        GameObject previewImgObj = new GameObject("PreviewImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        previewImgObj.transform.SetParent(paperCanvas.transform, false);

        RectTransform prevRect = previewImgObj.GetComponent<RectTransform>();
        prevRect.anchorMin = new Vector2(0.04f, 0.04f);
        prevRect.anchorMax = new Vector2(0.96f, 0.96f);
        prevRect.sizeDelta = Vector2.zero;

        dynamicPreviewImg = previewImgObj.GetComponent<Image>();
        dynamicPreviewImg.preserveAspect = true;
        dynamicPreviewImg.color = Color.white;
        dynamicPreviewImg.raycastTarget = false;

        // Placeholder text when no choice made yet
        dynamicPreviewPlaceholder = new GameObject("PlaceholderText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        dynamicPreviewPlaceholder.transform.SetParent(paperCanvas.transform, false);

        RectTransform phRect = dynamicPreviewPlaceholder.GetComponent<RectTransform>();
        phRect.anchorMin = Vector2.zero;
        phRect.anchorMax = Vector2.one;
        phRect.sizeDelta = Vector2.zero;

        TextMeshProUGUI phTmp = dynamicPreviewPlaceholder.GetComponent<TextMeshProUGUI>();
        phTmp.text = "[ Choose options on the right to start sketch ]";
        phTmp.fontSize = 16;
        phTmp.color = new Color(0.4f, 0.4f, 0.4f, 1f);
        phTmp.alignment = TextAlignmentOptions.Center;
        phTmp.verticalAlignment = VerticalAlignmentOptions.Middle;
        phTmp.enableWordWrapping = true;
        phTmp.raycastTarget = false;

        // ========================================================
        // RIGHT PANEL: SELECTION OPTIONS (WHITE BACKGROUND FOR IMAGES)
        // ========================================================
        dynamicOptionsContainer = new GameObject("OptionsContainer", typeof(RectTransform));
        dynamicOptionsContainer.transform.SetParent(centerBox.transform, false);

        RectTransform ocRect = dynamicOptionsContainer.GetComponent<RectTransform>();
        ocRect.anchorMin = new Vector2(0.42f, 0.12f);
        ocRect.anchorMax = new Vector2(0.96f, 0.86f);
        ocRect.sizeDelta = Vector2.zero;

        // Option 1 Card (Left card in right container)
        CreateOptionCard("Option1Card", dynamicOptionsContainer.transform, new Vector2(0.02f, 0f), new Vector2(0.48f, 1f), out dynamicOption1Img, out dynamicOption1Btn, "Select Option A");

        // Option 2 Card (Right card in right container)
        CreateOptionCard("Option2Card", dynamicOptionsContainer.transform, new Vector2(0.52f, 0f), new Vector2(0.98f, 1f), out dynamicOption2Img, out dynamicOption2Btn, "Select Option B");

        // Bottom Finish / Done Button
        dynamicFinishBtnGO = new GameObject("FinishButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        dynamicFinishBtnGO.transform.SetParent(centerBox.transform, false);

        RectTransform fRect = dynamicFinishBtnGO.GetComponent<RectTransform>();
        fRect.anchorMin = new Vector2(0.52f, 0.04f);
        fRect.anchorMax = new Vector2(0.86f, 0.14f);
        fRect.sizeDelta = Vector2.zero;

        Image fImg = dynamicFinishBtnGO.GetComponent<Image>();
        fImg.color = new Color(0.18f, 0.55f, 0.32f, 1f);

        Button fBtn = dynamicFinishBtnGO.GetComponent<Button>();
        fBtn.onClick.AddListener(CloseMenu);

        GameObject fTxtObj = new GameObject("FinishText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        fTxtObj.transform.SetParent(dynamicFinishBtnGO.transform, false);

        RectTransform fTxtRect = fTxtObj.GetComponent<RectTransform>();
        fTxtRect.anchorMin = Vector2.zero;
        fTxtRect.anchorMax = Vector2.one;
        fTxtRect.sizeDelta = Vector2.zero;

        TextMeshProUGUI fTmp = fTxtObj.GetComponent<TextMeshProUGUI>();
        fTmp.text = "Save & Close";
        fTmp.fontSize = 20;
        fTmp.color = Color.white;
        fTmp.alignment = TextAlignmentOptions.Center;
        fTmp.verticalAlignment = VerticalAlignmentOptions.Middle;
        fTmp.raycastTarget = false;

        dynamicFinishBtnGO.SetActive(false);
        dynamicCanvasGO.SetActive(false);
    }

    private GameObject CreateOptionCard(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, out Image faceImg, out Button btn, string btnLabel)
    {
        GameObject cardObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        cardObj.transform.SetParent(parent, false);

        RectTransform cardRect = cardObj.GetComponent<RectTransform>();
        cardRect.anchorMin = anchorMin;
        cardRect.anchorMax = anchorMax;
        cardRect.sizeDelta = Vector2.zero;

        Image cardBg = cardObj.GetComponent<Image>();
        cardBg.color = new Color(0.13f, 0.16f, 0.22f, 1f);
        cardBg.raycastTarget = false;

        // WHITE BACKGROUND PAPER FOR OPTION IMAGE
        GameObject whiteBgObj = new GameObject("WhitePaperBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        whiteBgObj.transform.SetParent(cardObj.transform, false);

        RectTransform wRect = whiteBgObj.GetComponent<RectTransform>();
        wRect.anchorMin = new Vector2(0.06f, 0.18f);
        wRect.anchorMax = new Vector2(0.94f, 0.94f);
        wRect.sizeDelta = Vector2.zero;

        Image whiteImg = whiteBgObj.GetComponent<Image>();
        whiteImg.color = Color.white; // Pure white background for option image
        whiteImg.raycastTarget = false;

        // Image Preview Frame inside white paper
        GameObject imgFrame = new GameObject("FaceImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imgFrame.transform.SetParent(whiteBgObj.transform, false);

        RectTransform iRect = imgFrame.GetComponent<RectTransform>();
        iRect.anchorMin = new Vector2(0.04f, 0.04f);
        iRect.anchorMax = new Vector2(0.96f, 0.96f);
        iRect.sizeDelta = Vector2.zero;

        faceImg = imgFrame.GetComponent<Image>();
        faceImg.preserveAspect = true;
        faceImg.raycastTarget = false;

        // Select Button
        GameObject btnObj = new GameObject("SelectButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(cardObj.transform, false);

        RectTransform bRect = btnObj.GetComponent<RectTransform>();
        bRect.anchorMin = new Vector2(0.06f, 0.03f);
        bRect.anchorMax = new Vector2(0.94f, 0.14f);
        bRect.sizeDelta = Vector2.zero;

        Image btnImg = btnObj.GetComponent<Image>();
        btnImg.color = new Color(0.20f, 0.35f, 0.55f, 1f);
        btnImg.raycastTarget = true;

        btn = btnObj.GetComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = new Color(0.20f, 0.35f, 0.55f, 1f);
        cb.highlightedColor = new Color(0.30f, 0.50f, 0.80f, 1f);
        cb.pressedColor = new Color(0.15f, 0.25f, 0.40f, 1f);
        cb.selectedColor = cb.highlightedColor;
        btn.colors = cb;

        GameObject btnTxt = new GameObject("BtnLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        btnTxt.transform.SetParent(btnObj.transform, false);

        RectTransform btRect = btnTxt.GetComponent<RectTransform>();
        btRect.anchorMin = Vector2.zero;
        btRect.anchorMax = Vector2.one;
        btRect.sizeDelta = Vector2.zero;

        TextMeshProUGUI bTmp = btnTxt.GetComponent<TextMeshProUGUI>();
        bTmp.text = btnLabel;
        bTmp.fontSize = 18;
        bTmp.color = Color.white;
        bTmp.alignment = TextAlignmentOptions.Center;
        bTmp.verticalAlignment = VerticalAlignmentOptions.Middle;
        bTmp.raycastTarget = false;

        return cardObj;
    }
}