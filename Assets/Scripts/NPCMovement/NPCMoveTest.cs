
using UnityEngine;
using UnityEngine.AI;

public class NPCMoveTest : MonoBehaviour
{
    public Transform target;

    private NavMeshAgent agent;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        if (agent == null)
        {
            Debug.LogError("NPC chua co NavMeshAgent!");
            return;
        }

        if (!agent.isOnNavMesh)
        {
            Debug.LogError("NPC chua nam tren NavMesh!");
            return;
        }

        if (target != null)
        {
            agent.SetDestination(target.position);
        }
    }
}
