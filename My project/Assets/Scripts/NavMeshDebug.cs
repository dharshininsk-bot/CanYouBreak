using UnityEngine;
using UnityEngine.AI;

public class NavMeshDebug : MonoBehaviour
{
    private NavMeshAgent agent;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    void Update()
    {
        if (agent == null) return;

        Debug.Log($"[NavMesh Check] On NavMesh: {agent.isOnNavMesh} | Has Path: {agent.hasPath} | Status: {agent.pathStatus} | Velocity: {agent.velocity}");
    }
}