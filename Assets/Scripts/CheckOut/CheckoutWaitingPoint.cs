using UnityEngine;

public class CheckoutWaitingPoint : MonoBehaviour
{
    [Header("Thong tin vi tri cho")]
    [Min(1)]
    public int waitingIndex = 1;

    [Header("Hien thi Gizmos")]
    public float gizmoRadius = 0.15f;

    public float directionLength = 0.5f;

    public Color gizmoColor = Color.yellow;

    private void OnDrawGizmos()
    {
        Gizmos.color = gizmoColor;

        Vector3 position = transform.position;

        // Hien thi vi tri cho
        Gizmos.DrawSphere(position, gizmoRadius);

        // Hien thi huong dung cua NPC
        Vector3 direction =
            transform.forward * directionLength;

        Gizmos.DrawLine(
            position,
            position + direction
        );

#if UNITY_EDITOR
        UnityEditor.Handles.color = gizmoColor;

        UnityEditor.Handles.Label(
            position + Vector3.up * 0.25f,
            "Waiting " + waitingIndex
        );
#endif
    }
}