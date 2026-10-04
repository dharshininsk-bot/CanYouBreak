using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Autonomous wander and chase AI for the Monster:
/// - Wanders randomly across the NavMesh.
/// - Chases player within detection distance.
/// - Switches Animator to Attack state when within attack distance and reduces 1 HP per attack loop.
/// - Resumes wandering/chasing and plays movement animation ONLY while actively moving.
/// </summary>
public class RandomWanderer : MonoBehaviour
{
    [Header("Wander Settings")]
    public float wanderRadius = 15f;
    public float wanderTimer = 4f;

    [Header("Chase Settings")]
    public float detectionDistance = 8f;
    public float chaseDuration = 5f;
    public Transform playerTransform;

    [Header("Attack Settings")]
    [Range(0.5f, 3.0f)]
    [Tooltip("Proximity distance in meters for monster to attack player (reduced so monster must be closer to attack).")]
    public float attackDistance = 1.0f;

    [Tooltip("Name of the Attack state in the Animator.")]
    public string attackStateName = "Attack";

    [Tooltip("Name of the default/walking state in the Animator.")]
    public string defaultWalkStateName = "Scene";

    [Tooltip("Time in seconds for 1 attack animation loop (reduces 1 HP per loop).")]
    public float attackLoopDuration = 1.0f;

    [Tooltip("Damage dealt per attack loop.")]
    public int damagePerLoop = 1;

    [Tooltip("Optional sound effect when monster attacks.")]
    public AudioClip attackSoundClip;
    public AudioSource audioSource;

    [Header("Wall & Collision Protection")]
    [Tooltip("If true, automatically configures NavMeshAgent radius, CapsuleCollider, and disables Root Motion so monster never clips into walls.")]
    public bool autoConfigureCollision = true;

    [Tooltip("Physical radius of the monster in meters. Increasing this prevents arms, shoulders, and body from penetrating walls.")]
    [Range(0.3f, 1.5f)]
    public float monsterBodyRadius = 0.75f;

    [Tooltip("Height of the monster in meters.")]
    public float monsterHeight = 2.0f;

    [Header("Active Wall Repulsion (Anti-Clipping)")]
    [Tooltip("If true, shoots horizontal sensory rays around arms/shoulders to actively push the monster away from walls in real-time.")]
    public bool enableWallRepulsion = true;

    [Range(0.4f, 1.8f)]
    [Tooltip("Safe clearance distance in meters to keep shoulders and arms away from walls.")]
    public float wallClearanceDistance = 0.85f;

    [Tooltip("Vertical height of shoulder/arm sensory raycasts.")]
    public float sensoryRayHeight = 1.1f;

    [Header("Story Flow Requirement")]
    [Tooltip("If true, the monster will only start wandering or chasing after the face selection task is completed.")]
    public bool requireFaceSelectionCompleted = true;

    private NavMeshAgent agent;
    private Animator animator;
    private PlayerHealth targetPlayerHealth;

    private float wanderTimerCounter;
    private float chaseTimerCounter;
    private float attackLoopTimer;
    private bool isChasing = false;
    private bool isAttacking = false;
    private int attackStateHash;
    private int defaultStateHash;

    void Awake()
    {
        ApplyCollisionProtection();
    }

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
        wanderTimerCounter = wanderTimer;
        attackLoopTimer = 0f;
        attackStateHash = Animator.StringToHash(attackStateName);
        defaultStateHash = Animator.StringToHash(defaultWalkStateName);

        ApplyCollisionProtection();

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>() ?? GetComponentInChildren<AudioSource>();
        }

        // Auto-find player if not explicitly assigned
        FindPlayer();

        if (!requireFaceSelectionCompleted || StoryFlowManager.isMonsterSpawned)
        {
            SetNewDestination();
        }
    }

    void OnEnable()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
        
        ApplyCollisionProtection();
        FindPlayer();

        if (!requireFaceSelectionCompleted || StoryFlowManager.isMonsterSpawned)
        {
            SetNewDestination();
        }
    }

    private void ApplyCollisionProtection()
    {
        if (!autoConfigureCollision) return;

        // 1. Disable conflicting manual translate scripts if present
        MonsterMovement mm = GetComponent<MonsterMovement>();
        if (mm != null && mm.enabled)
        {
            mm.enabled = false;
            Debug.Log("[RandomWanderer] Disabled conflicting MonsterMovement script to prevent transform.Translate clipping through walls.");
        }

        // 2. CRITICAL: Turn OFF Root Motion so animation clips do not push monster through walls!
        if (animator == null) animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.applyRootMotion = false;
        }

        // 3. Configure NavMeshAgent boundaries & quality
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agent.radius = monsterBodyRadius;
            agent.height = monsterHeight;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            agent.avoidancePriority = 40;
            agent.autoBraking = true;
        }

        // 4. Ensure Capsule Collider matches body dimensions
        CapsuleCollider col = GetComponent<CapsuleCollider>();
        if (col == null)
        {
            col = gameObject.AddComponent<CapsuleCollider>();
        }
        if (col != null)
        {
            col.radius = monsterBodyRadius;
            col.height = monsterHeight;
            col.center = new Vector3(0f, monsterHeight * 0.5f, 0f);
        }

        // 5. If Rigidbody is present, make it kinematic to cooperate with NavMeshAgent
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }

    void OnDisable()
    {
        if (animator != null)
        {
            animator.speed = 0f;
        }
    }

    private void FindPlayer()
    {
        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
            }
        }

        if (targetPlayerHealth == null)
        {
            if (playerTransform != null)
            {
                targetPlayerHealth = playerTransform.GetComponent<PlayerHealth>() 
                                  ?? playerTransform.GetComponentInChildren<PlayerHealth>() 
                                  ?? playerTransform.GetComponentInParent<PlayerHealth>();
            }

            if (targetPlayerHealth == null)
            {
                targetPlayerHealth = FindFirstObjectByType<PlayerHealth>();
            }
        }
    }

    void Update()
    {
        if (requireFaceSelectionCompleted && !StoryFlowManager.isMonsterSpawned)
        {
            if (animator != null) animator.speed = 0f;
            return;
        }

        if (playerTransform == null)
        {
            FindPlayer();
        }

        float distanceToPlayer = float.MaxValue;
        if (playerTransform != null)
        {
            distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
        }

        // 1. ATTACK STATE: Monster is within attack distance of the player
        if (playerTransform != null && distanceToPlayer <= attackDistance)
        {
            HandleAttackState();
            return;
        }
        else if (isAttacking)
        {
            // Player has moved away -> exit attack state
            ExitAttackState();
        }

        // 2. CHASE TRIGGER: Player is within detection range
        if (distanceToPlayer <= detectionDistance && !isChasing)
        {
            isChasing = true;
            chaseTimerCounter = chaseDuration;
            Debug.Log($"[Monster AI] Player detected within {distanceToPlayer:F1}m! Starting chase.");
        }

        // 3. BEHAVIOR: Chasing vs Wandering
        if (isChasing)
        {
            chaseTimerCounter -= Time.deltaTime;

            if (playerTransform != null && agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.SetDestination(playerTransform.position);
            }

            if (chaseTimerCounter <= 0f)
            {
                isChasing = false;
                wanderTimerCounter = wanderTimer;
                SetNewDestination();
                Debug.Log("[Monster AI] Chase ended. Resuming random wandering.");
            }
        }
        else
        {
            // Wandering state
            wanderTimerCounter += Time.deltaTime;

            if (wanderTimerCounter >= wanderTimer || (agent != null && agent.hasPath && agent.remainingDistance <= agent.stoppingDistance))
            {
                SetNewDestination();
                wanderTimerCounter = 0f;
            }
        }

        // 4. ANIMATION: Play walk animation ONLY while actively moving across NavMesh
        if (animator != null)
        {
            float currentSpeed = (agent != null && !agent.isStopped) ? agent.velocity.magnitude : 0f;
            bool isMoving = currentSpeed > 0.08f;
            animator.speed = isMoving ? 1.0f : 0.0f;
        }
    }

    private void HandleAttackState()
    {
        if (!isAttacking)
        {
            isAttacking = true;
            attackLoopTimer = 0f;

            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }

            if (animator != null)
            {
                animator.speed = 1.0f;
                TryTriggerAttackAnimation();
            }

            Debug.Log("[Monster AI] Player within attack range! Entering Attack state.");
        }

        // Rotate monster smoothly towards the player
        if (playerTransform != null)
        {
            Vector3 lookDirection = playerTransform.position - transform.position;
            lookDirection.y = 0;
            if (lookDirection.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(lookDirection);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 8.0f);
            }
        }

        // Attack Loop Timer (reduces 1 HP per attack animation loop)
        attackLoopTimer += Time.deltaTime;
        if (attackLoopTimer >= attackLoopDuration)
        {
            attackLoopTimer = 0f;

            if (targetPlayerHealth == null)
            {
                FindPlayer();
            }

            if (targetPlayerHealth != null)
            {
                targetPlayerHealth.TakeDamage(damagePerLoop);
            }

            if (audioSource != null && attackSoundClip != null)
            {
                audioSource.PlayOneShot(attackSoundClip);
            }

            if (animator != null)
            {
                animator.speed = 1.0f;
                TryTriggerAttackAnimation();
            }
        }
    }

    private void TryTriggerAttackAnimation()
    {
        if (animator == null) return;

        // Play/Crossfade directly to the Attack state in Animator
        if (animator.HasState(0, attackStateHash))
        {
            animator.CrossFade(attackStateHash, 0.15f);
        }
        else
        {
            animator.Play(attackStateName);
        }
    }

    private void ExitAttackState()
    {
        isAttacking = false;
        attackLoopTimer = 0f;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = false;
        }

        // Return back to the default/walking state (Scene)
        if (animator != null)
        {
            if (animator.HasState(0, defaultStateHash))
            {
                animator.CrossFade(defaultStateHash, 0.2f);
            }
            else
            {
                animator.Play(defaultWalkStateName);
            }
        }

        Debug.Log("[Monster AI] Player moved out of attack range. Resuming chase/movement.");
    }

    void SetNewDestination()
    {
        if (agent == null || !agent.isOnNavMesh) return;

        Vector3 newPos = RandomNavSphere(transform.position, wanderRadius, NavMesh.AllAreas);
        if (newPos != Vector3.zero)
        {
            agent.isStopped = false;
            agent.SetDestination(newPos);
            Debug.Log($"[Monster Wanderer] New wander destination set to: {newPos}");
        }
        else
        {
            Debug.LogWarning("[Monster Wanderer] Could not find valid NavMesh destination!");
        }
    }

    public static Vector3 RandomNavSphere(Vector3 origin, float dist, int layermask)
    {
        for (int i = 0; i < 5; i++)
        {
            Vector3 randDirection = Random.insideUnitSphere * dist + origin;
            NavMeshHit navHit;
            if (NavMesh.SamplePosition(randDirection, out navHit, dist, layermask))
            {
                return navHit.position;
            }
        }
        return origin;
    }

    void LateUpdate()
    {
        if (!enableWallRepulsion || agent == null || !agent.isOnNavMesh) return;

        Vector3 rayOrigin = transform.position + Vector3.up * sensoryRayHeight;
        Vector3 repulsionOffset = Vector3.zero;

        // 8 directional sensory rays around the monster (Front, Back, Left, Right, Diagonals)
        Vector3[] directions = new Vector3[]
        {
            transform.forward,
            -transform.forward,
            transform.right,
            -transform.right,
            (transform.forward + transform.right).normalized,
            (transform.forward - transform.right).normalized,
            (-transform.forward + transform.right).normalized,
            (-transform.forward - transform.right).normalized
        };

        for (int i = 0; i < directions.Length; i++)
        {
            Vector3 dir = directions[i];
            if (Physics.Raycast(rayOrigin, dir, out RaycastHit hit, wallClearanceDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                // Skip player or self
                if (playerTransform != null && (hit.transform == playerTransform || hit.transform.IsChildOf(playerTransform))) continue;
                if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;

                float penetration = wallClearanceDistance - hit.distance;
                if (penetration > 0f)
                {
                    repulsionOffset += hit.normal * penetration;
                }
            }
        }

        // Apply smooth corrective repulsion away from walls
        if (repulsionOffset.sqrMagnitude > 0.0001f)
        {
            repulsionOffset.y = 0f;
            Vector3 targetPos = transform.position + repulsionOffset;

            if (NavMesh.SamplePosition(targetPos, out NavMeshHit navHit, 0.8f, NavMesh.AllAreas))
            {
                transform.position = Vector3.Lerp(transform.position, navHit.position, Time.deltaTime * 14.0f);
                agent.nextPosition = transform.position;
            }
            else
            {
                transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 14.0f);
                agent.nextPosition = transform.position;
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        // Wall clearance boundary
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.4f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * sensoryRayHeight, wallClearanceDistance);

        // Attack range
        Gizmos.color = new Color(1f, 0.1f, 0.1f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, attackDistance);

        // Chase detection range
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionDistance);

        // Wander range
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, wanderRadius);
    }
}