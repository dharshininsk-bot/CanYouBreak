using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class PhoneInteraction : MonoBehaviour
{
    [System.Serializable]
    public class DialogueChoice
    {
        [TextArea(1, 3)]
        public string choiceText;
        [Tooltip("Optional voice clip for the player when this option is chosen.")]
        public AudioClip playerVoiceClip;
    }

    public enum DialogueNodeType
    {
        SpeakerLine,    // Standard line spoken by NPC/Sara
        PlayerChoice    // Multiple choice buttons for the player
    }

    [System.Serializable]
    public class DialogueNode
    {
        public DialogueNodeType nodeType = DialogueNodeType.SpeakerLine;
        
        [Header("Speaker Line Settings")]
        public string speakerName = "Sara";
        [TextArea(2, 5)]
        public string lineText;
        [Tooltip("Voice clip for this line.")]
        public AudioClip voiceClip;
        [Tooltip("Fallback display time if no voice clip is provided.")]
        public float duration = 3.5f;

        [Header("Player Choice Settings (If nodeType == PlayerChoice)")]
        public List<DialogueChoice> choices = new List<DialogueChoice>();
    }

    [Header("UI References")]
    [Tooltip("The main Canvas or Panel showing the phone call screen.")]
    public GameObject phoneCallCanvas;
    
    [Tooltip("Text displaying speaker name (e.g., 'Sara' or 'Me').")]
    public TMP_Text speakerNameText;
    
    [Tooltip("Text displaying dialogue subtitles / transcripts.")]
    public TMP_Text dialogueBodyText;
    
    [Tooltip("Panel holding the choice buttons.")]
    public GameObject choicePanel;
    
    [Tooltip("Pre-created choice buttons in your UI (supports 2, 3, or more buttons).")]
    public Button[] choiceButtons;

    [Tooltip("Optional: Interaction prompt UI (e.g., 'Press [F] to Answer').")]
    public GameObject interactPromptUI;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip callPickupSound;
    public AudioClip callHangupSound;

    [Header("Player Movement Reference")]
    [Tooltip("Drag the player GameObject or PlayerMovement script here to freeze movement during call.")]
    public Behaviour playerMovement;

    [Header("Conversation Settings")]
    [Tooltip("Typewriter speed (seconds per char). Set to 0 for instant text.")]
    public float typingSpeed = 0.03f;
    
    [Tooltip("Pause (in seconds) after audio completes before moving forward.")]
    public float delayBetweenLines = 0.8f;

    [Tooltip("If true, the phone cannot be answered again after the call finishes.")]
    public bool oneTimeCallOnly = true;

    [Header("Conversation Nodes (Pre-configured)")]
    public List<DialogueNode> conversation = new List<DialogueNode>();

    [Header("Events")]
    public UnityEvent onConversationStart;
    public UnityEvent onConversationEnd;

    // Internal state
    private bool playerNearby = false;
    private bool isCallActive = false;
    private bool hasBeenAnswered = false;
    private int currentNodeIndex = 0;
    private Coroutine dialogueCoroutine;
    private bool waitingForPlayerChoice = false;

    void Reset()
    {
        // Populate the exact conversation requested by default
        SetupDefaultConversation();
    }

    void Start()
    {
        if (phoneCallCanvas != null)
            phoneCallCanvas.SetActive(false);

        if (choicePanel != null)
            choicePanel.SetActive(false);

        if (interactPromptUI != null)
            interactPromptUI.SetActive(false);

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>() ?? GetComponentInParent<AudioSource>() ?? GetComponentInChildren<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        if (conversation == null || conversation.Count == 0)
        {
            SetupDefaultConversation();
        }
    }

    void SetupDefaultConversation()
    {
        conversation = new List<DialogueNode>()
        {
            // 1. Sara speaks
            new DialogueNode
            {
                nodeType = DialogueNodeType.SpeakerLine,
                speakerName = "Sara",
                lineText = "How are you? You took a sick leave today.",
                duration = 3.0f
            },
            // 2. Player chooses between 2 options
            new DialogueNode
            {
                nodeType = DialogueNodeType.PlayerChoice,
                speakerName = "Me",
                choices = new List<DialogueChoice>()
                {
                    new DialogueChoice { choiceText = "Fine, but my vision is still a little blurry. I booked an appointment to the doctor." },
                    new DialogueChoice { choiceText = "I have to go to hospital to get it checked." }
                }
            },
            // 3. Sara speaks
            new DialogueNode
            {
                nodeType = DialogueNodeType.SpeakerLine,
                speakerName = "Sara",
                lineText = "Take care, take your boyfriend to the hospital with you. And what's his name?",
                duration = 4.0f
            },
            // 4. Player chooses between 3 options
            new DialogueNode
            {
                nodeType = DialogueNodeType.PlayerChoice,
                speakerName = "Me",
                choices = new List<DialogueChoice>()
                {
                    new DialogueChoice { choiceText = "Deyan" },
                    new DialogueChoice { choiceText = "Delan" },
                    new DialogueChoice { choiceText = "..." }
                }
            },
            // 5. Sara concludes
            new DialogueNode
            {
                nodeType = DialogueNodeType.SpeakerLine,
                speakerName = "Sara",
                lineText = "Okay, bye, I got caught up with a work here.",
                duration = 3.2f
            }
        };
    }

    void Update()
    {
        if (Keyboard.current == null)
            return;

        // Press F to answer phone
        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            if (!isCallActive && playerNearby && (!oneTimeCallOnly || !hasBeenAnswered))
            {
                StartPhoneCall();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerNearby = true;
            if (!isCallActive && (!oneTimeCallOnly || !hasBeenAnswered))
            {
                if (interactPromptUI != null)
                    interactPromptUI.SetActive(true);
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerNearby = false;
            if (interactPromptUI != null)
                interactPromptUI.SetActive(false);
        }
    }

    public void StartPhoneCall()
    {
        if (isCallActive) return;

        isCallActive = true;
        hasBeenAnswered = true;
        waitingForPlayerChoice = false;

        if (interactPromptUI != null)
            interactPromptUI.SetActive(false);

        if (phoneCallCanvas != null)
            phoneCallCanvas.SetActive(true);

        if (choicePanel != null)
            choicePanel.SetActive(false);

        // Freeze player movement
        if (playerMovement != null)
            playerMovement.enabled = false;

        // Show mouse cursor for interacting with dialogue choices
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (callPickupSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(callPickupSound);
        }

        onConversationStart?.Invoke();

        if (dialogueCoroutine != null)
            StopCoroutine(dialogueCoroutine);

        dialogueCoroutine = StartCoroutine(RunConversationRoutine());
    }

    private IEnumerator RunConversationRoutine()
    {
        currentNodeIndex = 0;

        while (currentNodeIndex < conversation.Count)
        {
            DialogueNode node = conversation[currentNodeIndex];

            if (node.nodeType == DialogueNodeType.SpeakerLine)
            {
                // Hide choice buttons during NPC speech
                if (choicePanel != null)
                    choicePanel.SetActive(false);

                // Update Speaker Title
                if (speakerNameText != null)
                    speakerNameText.text = node.speakerName;

                // Play voice clip if assigned
                float waitTime = node.duration;
                if (node.voiceClip != null && audioSource != null)
                {
                    audioSource.clip = node.voiceClip;
                    audioSource.Play();
                    waitTime = node.voiceClip.length;
                }

                // Show subtitle with typewriter effect
                if (dialogueBodyText != null)
                {
                    if (typingSpeed > 0f)
                        yield return StartCoroutine(TypeText(node.lineText));
                    else
                        dialogueBodyText.text = node.lineText;
                }

                // Wait for voice clip / duration to finish
                yield return new WaitForSeconds(Mathf.Max(waitTime, 1f));
                yield return new WaitForSeconds(delayBetweenLines);

                currentNodeIndex++;
            }
            else if (node.nodeType == DialogueNodeType.PlayerChoice)
            {
                // Display choices and pause until player selects an option
                if (speakerNameText != null)
                    speakerNameText.text = node.speakerName;

                if (dialogueBodyText != null)
                    dialogueBodyText.text = "";

                ShowChoices(node.choices);
                waitingForPlayerChoice = true;

                // Wait until the player clicks one of the buttons
                while (waitingForPlayerChoice)
                {
                    yield return null;
                }

                currentNodeIndex++;
            }
        }

        EndPhoneCall();
    }

    private void ShowChoices(List<DialogueChoice> choices)
    {
        if (choicePanel != null)
            choicePanel.SetActive(true);

        // Ensure cursor is visible
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // Auto-find buttons if not assigned in Inspector
        if ((choiceButtons == null || choiceButtons.Length == 0) && choicePanel != null)
        {
            choiceButtons = choicePanel.GetComponentsInChildren<Button>(true);
        }

        if (choiceButtons == null || choiceButtons.Length == 0)
        {
            Debug.LogWarning("PhoneInteraction: No choice buttons assigned or found in ChoicePanel!");
            return;
        }

        for (int i = 0; i < choiceButtons.Length; i++)
        {
            if (i < choices.Count)
            {
                choiceButtons[i].gameObject.SetActive(true);
                
                // Set button text (supports TMP_Text or legacy Text)
                TMP_Text btnText = choiceButtons[i].GetComponentInChildren<TMP_Text>(true);
                if (btnText != null)
                {
                    btnText.text = $"{i + 1}. {choices[i].choiceText}";
                    btnText.enableWordWrapping = true;
                }
                else
                {
                    Text legacyText = choiceButtons[i].GetComponentInChildren<Text>(true);
                    if (legacyText != null)
                    {
                        legacyText.text = $"{i + 1}. {choices[i].choiceText}";
                    }
                }

                int choiceIndex = i;
                choiceButtons[i].onClick.RemoveAllListeners();
                choiceButtons[i].onClick.AddListener(() => OnChoiceSelected(choices[choiceIndex]));
            }
            else
            {
                choiceButtons[i].gameObject.SetActive(false);
            }
        }
    }

    private void OnChoiceSelected(DialogueChoice chosenOption)
    {
        if (!waitingForPlayerChoice) return;

        // Hide choice buttons immediately
        if (choicePanel != null)
            choicePanel.SetActive(false);

        StartCoroutine(ProcessPlayerChoice(chosenOption));
    }

    private IEnumerator ProcessPlayerChoice(DialogueChoice chosenOption)
    {
        // Show player's selected text in subtitles
        if (dialogueBodyText != null)
            dialogueBodyText.text = $"\"{chosenOption.choiceText}\"";

        float waitTime = 1.5f;

        // Play player voice clip if present
        if (chosenOption.playerVoiceClip != null && audioSource != null)
        {
            audioSource.clip = chosenOption.playerVoiceClip;
            audioSource.Play();
            waitTime = chosenOption.playerVoiceClip.length;
        }

        yield return new WaitForSeconds(waitTime);

        // Signal routine to proceed to the next dialogue line
        waitingForPlayerChoice = false;
    }

    private IEnumerator TypeText(string text)
    {
        dialogueBodyText.text = "";
        for (int i = 0; i < text.Length; i++)
        {
            dialogueBodyText.text += text[i];
            yield return new WaitForSeconds(typingSpeed);
        }
    }

    public void EndPhoneCall()
    {
        if (dialogueCoroutine != null)
        {
            StopCoroutine(dialogueCoroutine);
            dialogueCoroutine = null;
        }

        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
        }

        if (callHangupSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(callHangupSound);
        }

        if (choicePanel != null)
            choicePanel.SetActive(false);

        if (phoneCallCanvas != null)
            phoneCallCanvas.SetActive(false);

        if (interactPromptUI != null && playerNearby && (!oneTimeCallOnly || !hasBeenAnswered))
            interactPromptUI.SetActive(true);

        // Resume player movement
        if (playerMovement != null)
            playerMovement.enabled = true;

        // Relock cursor for FPS gameplay
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        isCallActive = false;
        waitingForPlayerChoice = false;

        onConversationEnd?.Invoke();
        Debug.Log("Phone conversation finished.");
    }
}
