
using UnityEngine;

public class NPCDestinationPoint : MonoBehaviour
{
    public enum DestinationType
    {
        Entrance,
        Shelf,
        Refrigerator,
        Checkout,
        Exit
    }

    [Header("Loai diem den")]
    public DestinationType destinationType;

    [Header("Thoi gian cho")]
    [Min(0f)]
    public float waitTime = 3f;

    [Header("Diem nhin")]
    public Transform lookPoint;

    [Header("Hien thi Gizmos")]
    public float gizmoRadius = 0.15f;

    private void OnDrawGizmos()
    {
        switch (destinationType)
        {
            case DestinationType.Entrance:
                Gizmos.color = Color.green;
                break;

            case DestinationType.Shelf:
                Gizmos.color = Color.cyan;
                break;

            case DestinationType.Refrigerator:
                Gizmos.color = Color.blue;
                break;

            case DestinationType.Checkout:
                Gizmos.color = Color.yellow;
                break;

            case DestinationType.Exit:
                Gizmos.color = Color.red;
                break;
        }

        Gizmos.DrawSphere(
            transform.position,
            gizmoRadius
        );

        if (lookPoint != null)
        {
            Gizmos.color = Color.magenta;

            Gizmos.DrawLine(
                transform.position,
                lookPoint.position
            );

            Gizmos.DrawWireSphere(
                lookPoint.position,
                gizmoRadius
            );
        }
    }
}
