using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class Experiment1PlaneController1C2D : MonoBehaviour
{
    [SerializeField] private Experiment1Manager1C2D manager;
    [SerializeField] private float width = 0.004f;
    [SerializeField] private float length = 0.25f;
    [SerializeField] private Color planeColor = new Color(0.25f, 0.9f, 0.35f, 1.0f);

    private Mesh _mesh;
    private float _previousHalfWidth = -1.0f;
    private Vector3 _previousPlaneYZ = new Vector3(float.NaN, float.NaN, float.NaN);

    private void Start()
    {
        if (manager == null)
        {
            manager = FindObjectOfType<Experiment1Manager1C2D>();
        }

        var meshFilter = GetComponent<MeshFilter>();
        _mesh = meshFilter.sharedMesh;

        if (_mesh == null)
        {
            _mesh = new Mesh { name = "Experiment1PlaneMesh" };
            meshFilter.sharedMesh = _mesh;
        }

        _mesh.MarkDynamic();
        GetComponent<MeshRenderer>().material.color = planeColor;
        RebuildIfNeeded(true);
    }

    private void Update()
    {
        RebuildIfNeeded(false);
    }

    private void RebuildIfNeeded(bool force)
    {
        if (manager == null || _mesh == null)
        {
            return;
        }

        var halfWidth = manager.HalfStimulusWidth;
        var planeYZ = manager.PlaneYZ;

        if (!force &&
            Mathf.Approximately(_previousHalfWidth, halfWidth) &&
            Approximately(_previousPlaneYZ, planeYZ))
        {
            return;
        }

        RebuildMesh(halfWidth, planeYZ);
        _previousHalfWidth = halfWidth;
        _previousPlaneYZ = planeYZ;
    }

    private void RebuildMesh(float halfCurveLength, Vector3 planeYZ)
    {
        var vertices = new Vector3[8];
        var triangles = new int[12];

        vertices[0] = new Vector3(halfCurveLength, 0.0f, -0.001f) + planeYZ;
        vertices[1] = new Vector3(halfCurveLength + length, 0.0f, -0.001f) + planeYZ;
        vertices[2] = new Vector3(halfCurveLength, -width, -0.001f) + planeYZ;
        vertices[3] = new Vector3(halfCurveLength + length, -width, -0.001f) + planeYZ;

        triangles[0] = 0;
        triangles[1] = 1;
        triangles[2] = 2;
        triangles[3] = 2;
        triangles[4] = 1;
        triangles[5] = 3;

        vertices[4] = new Vector3(-halfCurveLength - length, 0.0f, -0.001f) + planeYZ;
        vertices[5] = new Vector3(-halfCurveLength, 0.0f, -0.001f) + planeYZ;
        vertices[6] = new Vector3(-halfCurveLength - length, -width, -0.001f) + planeYZ;
        vertices[7] = new Vector3(-halfCurveLength, -width, -0.001f) + planeYZ;

        triangles[6] = 6;
        triangles[7] = 4;
        triangles[8] = 5;
        triangles[9] = 6;
        triangles[10] = 5;
        triangles[11] = 7;

        _mesh.Clear();
        _mesh.vertices = vertices;
        _mesh.triangles = triangles;
        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();
    }

    private static bool Approximately(Vector3 a, Vector3 b)
    {
        return Mathf.Approximately(a.x, b.x) &&
               Mathf.Approximately(a.y, b.y) &&
               Mathf.Approximately(a.z, b.z);
    }
}
