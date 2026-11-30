
using UnityEngine;
using UnityEngine.AI;

public class CustomerSpawnPoint : MonoBehaviour
{
    [Header("Thong tin vi tri sinh NPC")]
    [Min(1)]
    public int spawnIndex = 1;

    public bool isAvailable = true;

    [Header("Cau hinh kiem tra NavMesh")]
    [Min(0.1f)]
    public float sampleDistance = 1f;

    [Header("Hien thi Gizmos")]
    public float gizmoRadius = 0.2f;
    public float directionLength = 0.8f;
    public Color gizmoColor = Color.blue;

    // Tim vi tri hop le tren NavMesh
    public bool TryGetSpawnPosition(out Vector3 spawnPosition)
    {
        spawnPosition = transform.position;

        if (!isAvailable)
            return false;

        if (NavMesh.SamplePosition(
            transform.position,
            out NavMeshHit hit,
            sampleDistance,
            NavMesh.AllAreas))
        {
            spawnPosition = hit.position;
            return true;
        }

        return false;
    }

    // Kiem tra vi tri spawn
    [ContextMenu("Check Spawn Point")]
    public void CheckSpawnPoint()
    {
        if (TryGetSpawnPosition(out Vector3 position))
        {
            Vector3 offset = position - transform.position;

            float offsetXZ = new Vector2(
                offset.x,
                offset.z
            ).magnitude;

            Debug.Log(
                gameObject.name +
                " | Vi tri goc: " + transform.position +
                " | NavMesh: " + position +
                " | Offset XZ: " + offsetXZ.ToString("F3"),
                this
            );
        }
        else
        {
            Debug.LogWarning(
                gameObject.name +
                ": SpawnPoint khong kha dung " +
                "hoac khong tim thay NavMesh!",
                this
            );
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = isAvailable
            ? gizmoColor
            : Color.red;

        // Hien thi tam SpawnPoint
        Gizmos.DrawSphere(
            transform.position,
            gizmoRadius
        );

        // Hien thi huong mat NPC
        Vector3 start = transform.position;
        Vector3 end = start +
            transform.forward * directionLength;

        Gizmos.DrawLine(start, end);

        Vector3 right = Quaternion.Euler(0, 150, 0)
            * transform.forward;

        Vector3 left = Quaternion.Euler(0, -150, 0)
            * transform.forward;

        Gizmos.DrawLine(end, end + right * 0.25f);
        Gizmos.DrawLine(end, end + left * 0.25f);

#if UNITY_EDITOR
        UnityEditor.Handles.Label(
            transform.position + Vector3.up * 0.4f,
            "Spawn " + spawnIndex
        );
#endif
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.white;

        Gizmos.DrawWireSphere(
            transform.position,
            sampleDistance
        );
    }
}
