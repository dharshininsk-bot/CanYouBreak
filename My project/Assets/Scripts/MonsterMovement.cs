using UnityEngine;
using UnityEngine.InputSystem;

public class MonsterMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 3.0f;
    public float rotationSpeed = 10.0f;

    [Header("Story Flow Requirement")]
    [Tooltip("If true, the monster cannot move until the face selection task is completed.")]
    public bool requireFaceSelectionCompleted = true;

    private Animator animator;

    void Start()
    {
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        if (requireFaceSelectionCompleted && !StoryFlowManager.isMonsterSpawned)
        {
            if (animator != null) animator.speed = 0.0f;
            return;
        }

        // 1. Read Keyboard Input (WASD / Arrow Keys)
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
        else
        {
            try
            {
                moveX = Input.GetAxisRaw("Horizontal");
                moveZ = Input.GetAxisRaw("Vertical");
            }
            catch { }
        }

        Vector3 moveDirection = new Vector3(moveX, 0f, moveZ).normalized;
        bool isMoving = moveDirection.sqrMagnitude > 0.01f;

        // 2. Handle Movement and Rotation
        if (isMoving)
        {
            // Move monster in world space
            transform.Translate(moveDirection * moveSpeed * Time.deltaTime, Space.World);

            // Rotate monster smoothly towards the input direction
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        // 3. Handle Animation
        // Since the Animator component only has a single moving animation:
        // - Play animation at normal speed (1.0) when moving.
        // - Pause animation (speed = 0.0) when stationary so it doesn't walk in place and stops rotating.
        if (animator != null)
        {
            animator.speed = isMoving ? 1.0f : 0.0f;
        }
    }
}