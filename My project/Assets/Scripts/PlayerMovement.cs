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

    [Header("Footstep Audio Settings")]
    [Tooltip("AudioSource component for footsteps. If empty, one will be added automatically.")]
    public AudioSource footstepAudioSource;
    [Tooltip("Array of footstep audio clips (or single clip). Picks randomly if multiple clips are assigned.")]
    public AudioClip[] footstepClips;
    [Tooltip("Time interval between footsteps while walking (in seconds).")]
    public float stepInterval = 0.5f;
    [Tooltip("Minimum actual physical speed required to produce footsteps (prevents footsteps when hitting a wall).")]
    public float minActualMoveSpeed = 0.5f;
    [Range(0f, 1f)]
    public float footstepVolume = 0.8f;
    [Tooltip("Slight pitch variation for natural walking sound.")]
    public float pitchVariation = 0.05f;

    private CharacterController controller;
    private Animator animator;
    private Vector3 velocity;
    private float xRotation = 0f;
    private float stepTimer = 0f;
    private Vector3 lastPosition;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();

        // Lock cursor for FPS controls
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Setup Footstep AudioSource
        if (footstepAudioSource == null)
            footstepAudioSource = GetComponent<AudioSource>();

        if (footstepAudioSource == null)
            footstepAudioSource = gameObject.AddComponent<AudioSource>();

        footstepAudioSource.playOnAwake = false;
        footstepAudioSource.loop = false;
        footstepAudioSource.spatialBlend = 0f; // 2D sound for player's own footsteps

        lastPosition = transform.position;
    }

    void Update()
    {
        // 1. FPS Mouse Look (Pitch up/down on camera, Yaw left/right on player body)
        var mouse = Mouse.current;
        if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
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

        // 5. Calculate Actual Physical Movement (Horizontal Displacement)
        Vector3 horizontalDisplacement = new Vector3(transform.position.x - lastPosition.x, 0, transform.position.z - lastPosition.z);
        float actualSpeed = horizontalDisplacement.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        lastPosition = transform.position;

        // Is player actually moving in world space and on the ground?
        bool isActuallyMoving = controller.isGrounded && actualSpeed >= minActualMoveSpeed;

        // 6. Handle Footstep Audio
        HandleFootsteps(isActuallyMoving);

        // 7. Update Animator
        if (animator != null)
        {
            animator.SetBool("isWalking", isActuallyMoving);
        }
    }

    private void HandleFootsteps(bool isActuallyMoving)
    {
        if (!isActuallyMoving || footstepClips == null || footstepClips.Length == 0)
        {
            stepTimer = stepInterval; // Reset timer so first step plays promptly when moving resumes
            return;
        }

        stepTimer += Time.deltaTime;

        if (stepTimer >= stepInterval)
        {
            PlayFootstepSound();
            stepTimer = 0f;
        }
    }

    private void PlayFootstepSound()
    {
        if (footstepClips == null || footstepClips.Length == 0) return;

        // Pick random clip if multiple clips exist
        AudioClip clip = footstepClips[Random.Range(0, footstepClips.Length)];
        if (clip != null && footstepAudioSource != null)
        {
            // Slight pitch variation for realism
            footstepAudioSource.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
            footstepAudioSource.PlayOneShot(clip, footstepVolume);
        }
    }
}