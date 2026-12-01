using UnityEngine;
using UnityEngine.AI;

public class QueuePositionDebugger : MonoBehaviour
{
    [Header("NPC dung de kiem tra")]
    public NavMeshAgent referenceAgent;

    [Header("Cac diem xep hang")]
    public Transform[] queuePoints;

    [Header("Thong so kiem tra")]
    public float sampleDistance = 2f;
    public float allowedOffset = 0.1f;

    // Tinh khoang cach tren mat phang XZ
    private float DistanceXZ(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;

        return Vector3.Distance(a, b);
    }

    // Kiem tra QueuePoint voi NavMesh
    [ContextMenu("Check Queue Positions")]
    public void CheckQueuePositions()
    {
        if (referenceAgent == null)
        {
            Debug.LogError("Chua gan Reference Agent!");
            return;
        }

        NavMeshQueryFilter filter = new NavMeshQueryFilter
        {
            agentTypeID = referenceAgent.agentTypeID,
            areaMask = referenceAgent.areaMask
        };

        Debug.Log("===== CHECK QUEUE POSITIONS =====");

        foreach (Transform point in queuePoints)
        {
            if (point == null)
                continue;

            Vector3 originalPosition = point.position;

            if (NavMesh.SamplePosition(
                originalPosition,
                out NavMeshHit hit,
                sampleDistance,
                filter))
            {
                float offset = DistanceXZ(
                    originalPosition,
                    hit.position
                );

                Debug.Log(
                    point.name +
                    " | Original: " +
                    originalPosition.ToString("F3") +
                    " | NavMesh: " +
                    hit.position.ToString("F3") +
                    " | Offset XZ: " +
                    offset.ToString("F3"),
                    point
                );

                if (offset > allowedOffset)
                {
                    Debug.LogWarning(
                        point.name +
                        " bi lech khoi NavMesh!",
                        point
                    );
                }
            }
            else
            {
                Debug.LogError(
                    point.name +
                    " khong tim thay NavMesh!",
                    point
                );
            }
        }
    }

    // Kiem tra vi tri thuc te cua NPC
    [ContextMenu("Check NPC Positions")]
    public void CheckNPCPositions()
    {
        CheckoutQueueManager manager =
            CheckoutQueueManager.Instance;

        if (manager == null)
        {
            Debug.LogError(
                "Khong tim thay CheckoutQueueManager!"
            );

            return;
        }

        CustomerAI[] customers =
            FindObjectsByType<CustomerAI>();

        Debug.Log("===== CHECK NPC POSITIONS =====");

        foreach (CustomerAI customer in customers)
        {
            if (!manager.IsInQueue(customer))
                continue;

            Transform assignedPoint =
                manager.GetAssignedPoint(customer);

            if (assignedPoint == null)
                continue;

            NavMeshAgent agent =
                customer.GetComponent<NavMeshAgent>();

            if (agent == null || !agent.isOnNavMesh)
                continue;

            Vector3 npcPosition =
                customer.transform.position;

            Vector3 pointPosition =
                assignedPoint.position;

            float npcOffset = DistanceXZ(
                npcPosition,
                pointPosition
            );

            float agentOffset = DistanceXZ(
                agent.nextPosition,
                pointPosition
            );

            float destinationOffset = DistanceXZ(
                agent.destination,
                pointPosition
            );

            Debug.Log(
                "\nNPC: " + customer.name +
                "\nQueue Index: " +
                manager.GetQueuePosition(customer) +
                "\nAssigned Point: " +
                assignedPoint.name +
                "\nPoint Position: " +
                pointPosition.ToString("F3") +
                "\nNPC Position: " +
                npcPosition.ToString("F3") +
                "\nAgent Position: " +
                agent.nextPosition.ToString("F3") +
                "\nAgent Destination: " +
                agent.destination.ToString("F3") +
                "\nNPC Offset XZ: " +
                npcOffset.ToString("F3") +
                "\nAgent Offset XZ: " +
                agentOffset.ToString("F3") +
                "\nDestination Offset XZ: " +
                destinationOffset.ToString("F3") +
                "\nRemaining Distance: " +
                agent.remainingDistance.ToString("F3") +
                "\nVelocity: " +
                agent.velocity.magnitude.ToString("F3") +
                "\nIs Stopped: " +
                agent.isStopped +
                "\nHas Path: " +
                agent.hasPath +
                "\nPath Pending: " +
                agent.pathPending,
                customer
            );

            if (npcOffset > allowedOffset)
            {
                Debug.LogWarning(
                    customer.name +
                    " dang lech khoi " +
                    assignedPoint.name +
                    " | Offset: " +
                    npcOffset.ToString("F3"),
                    customer
                );
            }

            Debug.DrawLine(
                npcPosition,
                pointPosition + Vector3.up,
                npcOffset > allowedOffset
                    ? Color.red
                    : Color.green,
                30f
            );

            // Kiem tra model nhan vat
            Animator animator =
                customer.GetComponentInChildren<Animator>();

            if (animator != null)
            {
                float modelOffset = DistanceXZ(
                    animator.transform.position,
                    npcPosition
                );

                Debug.Log(
                    customer.name +
                    " | Model: " +
                    animator.gameObject.name +
                    " | Model Local Position: " +
                    animator.transform.localPosition
                        .ToString("F3") +
                    " | Model Offset XZ: " +
                    modelOffset.ToString("F3") +
                    " | Apply Root Motion: " +
                    animator.applyRootMotion,
                    customer
                );
            }
        }
    }
}