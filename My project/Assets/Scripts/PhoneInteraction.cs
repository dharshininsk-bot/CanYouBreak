using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class PhoneInteraction : MonoBehaviour
{
    [Header("Player Movement")]
    [Tooltip("If true, freezes player in place during the call. If false, player can walk around while on the phone.")]
    public bool freezePlayerDuringCall = false;
    public Behaviour playerMovement;

    [Header("Interaction Prompt Text")]
    public string promptText = "Press [F] to Pick Up Phone";

    [Header("Events")]
    public UnityEngine.Events.UnityEvent onPhoneOpened;
    public UnityEngine.Events.UnityEvent onPhoneClosed;

    private bool playerNearby = false;
    private bool phoneOpen = false;
    private int currentNodeIndex = 0;

    // Generated UI references
    private GameObject phoneCanvasGO;
    private GameObject promptCanvasGO;
    private GameObject pickupPromptGO;
    private TextMeshProUGUI saraTextUI;
    private Transform optionsContainerUI;

    [System.Serializable]
    public class ChoiceOption
    {
        [TextArea(2, 4)]
        public string optionText;
        public int nextNodeIndex = -1; // -1 to hang up
    }

    [System.Serializable]
    public class DialogueNode
    {
        public string speakerName = "Sara";
        [TextArea(2, 5)]
        public string dialogueText;
        public List<ChoiceOption> choices = new List<ChoiceOption>();
        public int defaultNextNode = -1;
    }

    [Header("Dialogue Script")]
    public List<DialogueNode> dialogueNodes = new List<DialogueNode>();

    public bool oneTimeCallOnly = true;

    void Start()
    {
        // Setup default conversation data
        SetupDefaultDialogue();

        // Auto-find player movement if not assigned
        if (playerMovement == null)
        {
            playerMovement = FindFirstObjectByType<PlayerMovement>();
        }

        // Create all Canvas & UI elements dynamically in code
        CreateDynamicUI();

        if (phoneCanvasGO != null) phoneCanvasGO.SetActive(false);
        if (pickupPromptGO != null) pickupPromptGO.SetActive(false);

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        if (phoneOpen)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            return;
        }

        if (Keyboard.current == null) return;

        // Check F key to open phone
        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            if (playerNearby)
            {
                OpenPhone();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerNearby = true;
            if (!phoneOpen && pickupPromptGO != null)
            {
                pickupPromptGO.SetActive(true);
            }
            Debug.Log("Player entered phone interaction zone");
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
            Debug.Log("Player left phone interaction zone");
        }
    }

    public void OpenPhone()
    {
        phoneOpen = true;

        if (pickupPromptGO != null) pickupPromptGO.SetActive(false);
        if (phoneCanvasGO != null) phoneCanvasGO.SetActive(true);

        currentNodeIndex = 0;
        DisplayNode(currentNodeIndex);

        // Auto-find and Stop player movement completely (identical to Diary)
        if (playerMovement == null)
        {
            playerMovement = FindFirstObjectByType<PlayerMovement>();
        }

        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }

        // Show mouse cursor
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        Debug.Log("Phone OPENED (Player movement stopped, mouse enabled)");
        onPhoneOpened?.Invoke();
    }

    public void ClosePhone()
    {
        phoneOpen = false;

        if (phoneCanvasGO != null) phoneCanvasGO.SetActive(false);

        // Resume player movement
        if (playerMovement != null)
        {
            playerMovement.enabled = true;
        }

        // Hide mouse cursor
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        Debug.Log("Phone CLOSED");
        onPhoneClosed?.Invoke();

        if (oneTimeCallOnly)
        {
            if (pickupPromptGO != null) pickupPromptGO.SetActive(false);
            this.enabled = false;
            gameObject.SetActive(false);
        }
        else if (playerNearby && pickupPromptGO != null)
        {
            pickupPromptGO.SetActive(true);
        }
    }

    private void DisplayNode(int index)
    {
        if (index < 0 || index >= dialogueNodes.Count)
        {
            ClosePhone();
            return;
        }

        DialogueNode node = dialogueNodes[index];

        // Left Side: Sara Dialogue
        if (saraTextUI != null)
        {
            saraTextUI.text = $"<color=#66B2FF><b><size=125%>{node.speakerName}</size></b></color>\n\n{node.dialogueText}";
        }

        // Right Side: Clear previous buttons & generate new choice buttons
        if (optionsContainerUI != null)
        {
            foreach (Transform child in optionsContainerUI)
            {
                Destroy(child.gameObject);
            }

            if (node.choices != null && node.choices.Count > 0)
            {
                for (int i = 0; i < node.choices.Count; i++)
                {
                    ChoiceOption choice = node.choices[i];
                    CreateOptionButton(choice.optionText, choice.nextNodeIndex);
                }
            }
            else
            {
                string nextLabel = (node.defaultNextNode == -1) ? "Bye" : "Continue";
                CreateOptionButton(nextLabel, node.defaultNextNode);
            }
        }
    }

    private void CreateOptionButton(string labelText, int targetNodeIndex)
    {
        GameObject btnObj = new GameObject("ChoiceButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
        btnObj.transform.SetParent(optionsContainerUI, false);

        LayoutElement le = btnObj.GetComponent<LayoutElement>();
        le.minHeight = 65f;
        le.preferredHeight = 75f;
        le.flexibleWidth = 1f;

        Image img = btnObj.GetComponent<Image>();
        img.color = new Color(0.18f, 0.22f, 0.30f, 1f);
        img.raycastTarget = true;

        Button btn = btnObj.GetComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = new Color(0.18f, 0.22f, 0.30f, 1f);
        colors.highlightedColor = new Color(0.32f, 0.45f, 0.65f, 1f);
        colors.pressedColor = new Color(0.10f, 0.12f, 0.18f, 1f);
        colors.selectedColor = colors.highlightedColor;
        btn.colors = colors;

        GameObject txtObj = new GameObject("BtnText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(btnObj.transform, false);

        RectTransform txtRect = txtObj.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.sizeDelta = Vector2.zero;
        txtRect.offsetMin = new Vector2(15, 10);
        txtRect.offsetMax = new Vector2(-15, -10);

        TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
        tmp.text = labelText;
        tmp.fontSize = 20;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Left;
        tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
        tmp.enableWordWrapping = true;
        tmp.raycastTarget = false; // Don't block button clicks

        btn.onClick.AddListener(() => OnSelectChoice(targetNodeIndex));
    }

    private void OnSelectChoice(int targetIndex)
    {
        if (targetIndex == -1)
        {
            ClosePhone();
        }
        else
        {
            currentNodeIndex = targetIndex;
            DisplayNode(currentNodeIndex);
        }
    }

    private void EnsureEventSystem()
    {
        if (UnityEngine.EventSystems.EventSystem.current == null)
        {
            GameObject esGO = new GameObject("EventSystem");
            esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGO.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            Debug.Log("[PhoneInteraction] Auto-created EventSystem with InputSystemUIInputModule.");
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

        // Prompt UI Canvas
        promptCanvasGO = new GameObject("PhonePromptCanvas");
        Canvas promptCanvas = promptCanvasGO.AddComponent<Canvas>();
        promptCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        promptCanvas.sortingOrder = 998;

        CanvasScaler promptScaler = promptCanvasGO.AddComponent<CanvasScaler>();
        promptScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        promptScaler.referenceResolution = new Vector2(1920, 1080);
        promptScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        promptScaler.matchWidthOrHeight = 0.5f;

        promptCanvasGO.AddComponent<GraphicRaycaster>();

        // 1. Pickup Prompt Popup ("Press [F] to Pick Up Phone")
        pickupPromptGO = new GameObject("PickupPrompt", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        pickupPromptGO.transform.SetParent(promptCanvasGO.transform, false);

        RectTransform promptRect = pickupPromptGO.GetComponent<RectTransform>();
        promptRect.anchorMin = new Vector2(0.5f, 0.15f);
        promptRect.anchorMax = new Vector2(0.5f, 0.15f);
        promptRect.pivot = new Vector2(0.5f, 0.5f);
        promptRect.sizeDelta = new Vector2(320, 60);

        Image promptImg = pickupPromptGO.GetComponent<Image>();
        promptImg.color = new Color(0.12f, 0.15f, 0.22f, 0.9f);
        promptImg.raycastTarget = true;

        Button promptBtn = pickupPromptGO.GetComponent<Button>();
        promptBtn.onClick.AddListener(OpenPhone);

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

        // Dialogue UI Canvas
        phoneCanvasGO = new GameObject("PhoneDialogueCanvas");
        Canvas canvas = phoneCanvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        CanvasScaler scaler = phoneCanvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        phoneCanvasGO.AddComponent<GraphicRaycaster>();

        // Fullscreen Background Overlay
        GameObject bgObj = new GameObject("BackgroundOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgObj.transform.SetParent(phoneCanvasGO.transform, false);

        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        Image bgImg = bgObj.GetComponent<Image>();
        bgImg.color = new Color(0.05f, 0.07f, 0.1f, 0.88f);
        bgImg.raycastTarget = false; // Don't block clicks to children

        // Central Window
        GameObject centralBox = new GameObject("CentralBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        centralBox.transform.SetParent(bgObj.transform, false);

        RectTransform cRect = centralBox.GetComponent<RectTransform>();
        cRect.anchorMin = new Vector2(0.12f, 0.18f);
        cRect.anchorMax = new Vector2(0.88f, 0.82f);
        cRect.sizeDelta = Vector2.zero;

        Image cImg = centralBox.GetComponent<Image>();
        cImg.color = new Color(0.09f, 0.11f, 0.15f, 0.95f);
        cImg.raycastTarget = false;

        // Left Panel (Sara Text)
        GameObject leftPanel = new GameObject("SaraPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        leftPanel.transform.SetParent(centralBox.transform, false);

        RectTransform lRect = leftPanel.GetComponent<RectTransform>();
        lRect.anchorMin = new Vector2(0.02f, 0.04f);
        lRect.anchorMax = new Vector2(0.48f, 0.96f);
        lRect.sizeDelta = Vector2.zero;

        Image lImg = leftPanel.GetComponent<Image>();
        lImg.color = new Color(0.14f, 0.17f, 0.24f, 1f);
        lImg.raycastTarget = false;

        GameObject sTxtObj = new GameObject("SaraText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        sTxtObj.transform.SetParent(leftPanel.transform, false);

        RectTransform sTxtRect = sTxtObj.GetComponent<RectTransform>();
        sTxtRect.anchorMin = Vector2.zero;
        sTxtRect.anchorMax = Vector2.one;
        sTxtRect.offsetMin = new Vector2(25, 25);
        sTxtRect.offsetMax = new Vector2(-25, -25);

        saraTextUI = sTxtObj.GetComponent<TextMeshProUGUI>();
        saraTextUI.fontSize = 24;
        saraTextUI.color = Color.white;
        saraTextUI.enableWordWrapping = true;
        saraTextUI.alignment = TextAlignmentOptions.TopLeft;
        saraTextUI.raycastTarget = false;

        // Right Panel (Player Options Vertical Layout)
        GameObject rightPanel = new GameObject("OptionsPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VerticalLayoutGroup));
        rightPanel.transform.SetParent(centralBox.transform, false);

        RectTransform rRect = rightPanel.GetComponent<RectTransform>();
        rRect.anchorMin = new Vector2(0.52f, 0.04f);
        rRect.anchorMax = new Vector2(0.98f, 0.96f);
        rRect.sizeDelta = Vector2.zero;

        Image rImg = rightPanel.GetComponent<Image>();
        rImg.color = new Color(0.07f, 0.09f, 0.12f, 0.5f);
        rImg.raycastTarget = false;

        VerticalLayoutGroup vlg = rightPanel.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(20, 20, 20, 20);
        vlg.spacing = 15;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;

        optionsContainerUI = rightPanel.transform;
    }

    private void SetupDefaultDialogue()
    {
        dialogueNodes = new List<DialogueNode>
        {
            new DialogueNode
            {
                speakerName = "Sara",
                dialogueText = "How are you? You took a sick leave today.",
                choices = new List<ChoiceOption>
                {
                    new ChoiceOption { optionText = "Fine, but my vision is still a little blurry. I booked an appointment with the doctor.", nextNodeIndex = 1 },
                    new ChoiceOption { optionText = "It's still a little blurry... I think I should get it checked.", nextNodeIndex = 1 }
                }
            },
            new DialogueNode
            {
                speakerName = "Sara",
                dialogueText = "You definitely should. Take your boyfriend with you. He can keep an eye on you.",
                choices = new List<ChoiceOption>(),
                defaultNextNode = 2
            },
            new DialogueNode
            {
                speakerName = "Sara",
                dialogueText = "Wait... what's his name again?",
                choices = new List<ChoiceOption>
                {
                    new ChoiceOption { optionText = "Deyan.", nextNodeIndex = 3 },
                    new ChoiceOption { optionText = "Delan.", nextNodeIndex = 3 },
                    new ChoiceOption { optionText = "...Deyan?\nYeah. Deyan.", nextNodeIndex = 3 }
                }
            },
            new DialogueNode
            {
                speakerName = "Sara",
                dialogueText = "Right. Deyan.",
                choices = new List<ChoiceOption>(),
                defaultNextNode = 4
            },
            new DialogueNode
            {
                speakerName = "Sara",
                dialogueText = "Okay, I'll let you go. I got caught up with work here. Bye!",
                choices = new List<ChoiceOption>
                {
                    new ChoiceOption { optionText = "Bye.", nextNodeIndex = -1 }
                }
            }
        };
    }
}
