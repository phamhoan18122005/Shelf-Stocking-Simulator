
using UnityEngine;
using UnityEngine.AI;

public class NavMeshDebugger : MonoBehaviour
{
    void Start()
    {
        NavMeshTriangulation mesh =
            NavMesh.CalculateTriangulation();

        Debug.Log("NavMesh triangles: " +
                  mesh.indices.Length / 3);

        Vector3 point = new Vector3(0, 0.2f, 0);

        if (NavMesh.SamplePosition(
            point,
            out NavMeshHit hit,
            5f,
            NavMesh.AllAreas))
        {
            Debug.Log("NavMesh FOUND at: " +
                      hit.position);
        }
        else
        {
            Debug.LogWarning(
                "NO NAVMESH near test point!");
        }
    }
}
