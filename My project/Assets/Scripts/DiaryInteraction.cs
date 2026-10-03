using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DiaryInteraction : MonoBehaviour
{
    public GameObject diaryCanvas;
    public Image diaryPage;
    public Sprite[] pages;

    [Header("Player Movement")]
    public Behaviour playerMovement;

    private bool playerNearby = false;
    private bool diaryOpen = false;
    private int currentPage = 0;

    void Start()
    {
        diaryCanvas.SetActive(false);

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        if (Keyboard.current == null)
            return;

        // Check F only ONCE per press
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
            Debug.Log("Player entered diary interaction zone");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerNearby = false;
            Debug.Log("Player left diary interaction zone");
        }
    }

    void OpenDiary()
    {
        diaryOpen = true;

        diaryCanvas.SetActive(true);

        currentPage = 0;
        diaryPage.sprite = pages[currentPage];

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

        diaryCanvas.SetActive(false);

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
        if (currentPage < pages.Length - 1)
        {
            currentPage++;

            diaryPage.sprite = pages[currentPage];
        }
    }

    public void PreviousPage()
    {
        if (currentPage > 0)
        {
            currentPage--;

            diaryPage.sprite = pages[currentPage];
        }
    }
}