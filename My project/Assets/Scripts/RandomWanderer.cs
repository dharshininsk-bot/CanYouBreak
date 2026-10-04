using UnityEngine;
using UnityEngine.AI;

public class RandomWanderer : MonoBehaviour
{
    [Header("Wander Settings")]
    public float wanderRadius = 15f;
    public float wanderTimer = 4f;

    [Header("Chase Settings")]
    public float detectionDistance = 8f;
    public float chaseDuration = 5f;
    public Transform playerTransform;

    [Header("Story Flow Requirement")]
    [Tooltip("If true, the monster will only start wandering or chasing after the face selection task is completed.")]
    public bool requireFaceSelectionCompleted = true;

    private NavMeshAgent agent;
    private float wanderTimerCounter;
    private float chaseTimerCounter;
    private bool isChasing = false;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        wanderTimerCounter = wanderTimer;

        // Auto-find player if not explicitly assigned
        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
            }
        }

        if (!requireFaceSelectionCompleted || StoryFlowManager.isMonsterSpawned)
        {
            SetNewDestination();
        }
    }

    void OnEnable()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (!requireFaceSelectionCompleted || StoryFlowManager.isMonsterSpawned)
        {
            SetNewDestination();
        }
    }

    void Update()
    {
        if (requireFaceSelectionCompleted && !StoryFlowManager.isMonsterSpawned)
        {
            return;
        }
        // 1. Check distance to player if player transform is available
        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) playerTransform = playerObj.transform;
        }

        if (playerTransform != null)
        {
            float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);

            // Trigger chase if player enters detection range
            if (distanceToPlayer <= detectionDistance && !isChasing)
            {
                isChasing = true;
                chaseTimerCounter = chaseDuration;
                Debug.Log($"[Monster AI] Player detected within {distanceToPlayer:F1}m! Starting 5-second chase.");
            }
        }

        // 2. Handle Behavior Logic (Chasing vs Wandering)
        if (isChasing)
        {
            chaseTimerCounter -= Time.deltaTime;

            if (playerTransform != null)
            {
                agent.SetDestination(playerTransform.position);
            }

            if (chaseTimerCounter <= 0f)
            {
                isChasing = false;
                wanderTimerCounter = wanderTimer; // Reset wander timer to trigger new wander destination immediately
                SetNewDestination();
                Debug.Log("[Monster AI] Chase ended. Resuming random wandering.");
            }
        }
        else
        {
            // Wandering state
            wanderTimerCounter += Time.deltaTime;

            if (wanderTimerCounter >= wanderTimer || (agent.hasPath && agent.remainingDistance <= agent.stoppingDistance))
            {
                SetNewDestination();
                wanderTimerCounter = 0f;
            }
        }
    }

    void SetNewDestination()
    {
        Vector3 newPos = RandomNavSphere(transform.position, wanderRadius, NavMesh.AllAreas);
        if (newPos != Vector3.zero)
        {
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

    private void OnDrawGizmosSelected()
    {
        // Draw red wire sphere in Scene view showing detection radius
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionDistance);

        // Draw yellow wire sphere showing wander radius
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, wanderRadius);
    }
}