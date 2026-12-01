
using UnityEngine;
using UnityEngine.AI;

[ExecuteAlways]
public class NavMeshVisualizer : MonoBehaviour
{
    [SerializeField] private float heightOffset = 0.2f;

    private void OnDrawGizmos()
    {
        NavMeshTriangulation mesh =
            NavMesh.CalculateTriangulation();

        if (mesh.vertices == null || mesh.indices == null)
            return;

        Vector3 offset = Vector3.up * heightOffset;

        // Ve cac tam giac NavMesh
        Gizmos.color = Color.green;

        for (int i = 0; i < mesh.indices.Length; i += 3)
        {
            Vector3 a = mesh.vertices[mesh.indices[i]] + offset;
            Vector3 b = mesh.vertices[mesh.indices[i + 1]] + offset;
            Vector3 c = mesh.vertices[mesh.indices[i + 2]] + offset;

            Gizmos.DrawLine(a, b);
            Gizmos.DrawLine(b, c);
            Gizmos.DrawLine(c, a);
        }

        // Ve cac dinh bang hinh cau mau do
        Gizmos.color = Color.red;

        foreach (Vector3 vertex in mesh.vertices)
        {
            Gizmos.DrawSphere(vertex + offset, 0.08f);
        }
    }
}
