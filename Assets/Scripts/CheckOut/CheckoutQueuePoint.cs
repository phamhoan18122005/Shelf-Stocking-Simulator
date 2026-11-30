
using UnityEngine;

public class CheckoutQueuePoint : MonoBehaviour
{
    [Header("Thong tin vi tri xep hang")]
    [Min(1)]
    public int queueIndex = 1;

    [Header("Hien thi Gizmos")]
    [Min(0.01f)]
    public float gizmoRadius = 0.15f;

    public float directionLength = 0.5f;

    public Color gizmoColor = Color.cyan;

    private void OnDrawGizmos()
    {
        // Hien thi vi tri xep hang
        Gizmos.color = gizmoColor;

        Gizmos.DrawSphere(
            transform.position,
            gizmoRadius
        );

        // Hien thi huong nhin cua NPC
        Vector3 forward =
            transform.forward * directionLength;

        Gizmos.DrawLine(
            transform.position,
            transform.position + forward
        );

        // Hien thi mui ten chi huong
        Vector3 arrowEnd =
            transform.position + forward;

        Vector3 right =
            Quaternion.Euler(0f, 150f, 0f)
            * transform.forward;

        Vector3 left =
            Quaternion.Euler(0f, -150f, 0f)
            * transform.forward;

        Gizmos.DrawLine(
            arrowEnd,
            arrowEnd + right * 0.15f
        );

        Gizmos.DrawLine(
            arrowEnd,
            arrowEnd + left * 0.15f
        );

#if UNITY_EDITOR
        UnityEditor.Handles.Label(
            transform.position + Vector3.up * 0.3f,
            "Queue " + queueIndex
        );
#endif
    }
}
