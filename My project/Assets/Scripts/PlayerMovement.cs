using UnityEngine;
using UnityEngine.InputSystem;
using CharacterController = UnityEngine.CharacterController; // Fixes CS0411 namespace collision

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 3.0f;
    public float gravity = -9.81f;

    [Header("FPS Camera Settings")]
    public Transform playerCamera;
    public float mouseSensitivity = 100.0f;
    public float minPitch = -80.0f;
    public float maxPitch = 80.0f;

    private CharacterController controller;
    private Animator animator;
    private Vector3 velocity;
    private float xRotation = 0f;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();

        // Lock cursor for FPS controls
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        // 1. FPS Mouse Look (Pitch up/down on camera, Yaw left/right on player body)
        var mouse = Mouse.current;
        if (mouse != null)
        {
            Vector2 mouseDelta = mouse.delta.ReadValue() * (mouseSensitivity * 0.01f);
            
            xRotation -= mouseDelta.y;
            xRotation = Mathf.Clamp(xRotation, minPitch, maxPitch);

            if (playerCamera != null)
            {
                playerCamera.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
            }

            transform.Rotate(Vector3.up * mouseDelta.x);
        }

        // 2. Read Keyboard Input
        float moveX = 0f;
        float moveZ = 0f;

        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) moveZ += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) moveZ -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) moveX += 1f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) moveX -= 1f;
        }

        // 3. FPS Movement (relative to player's facing direction)
        Vector3 moveInput = (transform.right * moveX + transform.forward * moveZ).normalized;
        controller.Move(moveInput * moveSpeed * Time.deltaTime);

        // 4. Gravity
        if (controller.isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);

        // 5. Update Animator
        if (animator != null)
        {
            bool isWalking = moveInput.magnitude >= 0.1f;
            animator.SetBool("isWalking", isWalking);
        }
    }
}