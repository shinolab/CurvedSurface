using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class PlaneController2C2D_Experiment2ToH : MonoBehaviour
{
    [SerializeField] private Experiment2ToHManager2C2D manager;
    [SerializeField] private float width = 0.004f;
    [SerializeField] private float length = 0.25f;
    [SerializeField] private Color planeColor = new Color(0.25f, 0.9f, 0.35f, 1.0f);

    private Mesh _mesh;
    private float _previousHalfWidth = -1.0f;
    private float _previousCurveDistance = -1.0f;
    private Vector3 _previousPlaneYZ = new Vector3(float.NaN, float.NaN, float.NaN);

    private void Start()
    {
        if (manager == null)
        {
            manager = FindObjectOfType<Experiment2ToHManager2C2D>();
        }

        var meshFilter = GetComponent<MeshFilter>();
        _mesh = meshFilter.sharedMesh;

        if (_mesh == null)
        {
            _mesh = new Mesh { name = "Experiment2ToHPlaneMesh" };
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
        var curveDistance = manager.CurveDistance;
        var planeYZ = manager.PlaneYZ;

        if (!force &&
            Mathf.Approximately(_previousHalfWidth, halfWidth) &&
            Mathf.Approximately(_previousCurveDistance, curveDistance) &&
            Approximately(_previousPlaneYZ, planeYZ))
        {
            return;
        }

        RebuildMesh(halfWidth, curveDistance, planeYZ);
        _previousHalfWidth = halfWidth;
        _previousCurveDistance = curveDistance;
        _previousPlaneYZ = planeYZ;
    }

    private void RebuildMesh(float halfWidth, float curveDistance, Vector3 planeYZ)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        var halfDistance = curveDistance * 0.5f;
        var leftOuterEnd = -halfDistance - halfWidth;
        var rightOuterStart = halfDistance + halfWidth;

        AddPlaneSegment(vertices, triangles, leftOuterEnd - length, leftOuterEnd, planeYZ);

        if (halfDistance > halfWidth)
        {
            AddPlaneSegment(vertices, triangles, -halfDistance + halfWidth, halfDistance - halfWidth, planeYZ);
        }

        AddPlaneSegment(vertices, triangles, rightOuterStart, rightOuterStart + length, planeYZ);

        _mesh.Clear();
        _mesh.SetVertices(vertices);
        _mesh.SetTriangles(triangles, 0);
        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();
    }

    private void AddPlaneSegment(List<Vector3> vertices, List<int> triangles, float startX, float endX, Vector3 planeYZ)
    {
        var baseIndex = vertices.Count;

        vertices.Add(new Vector3(startX, 0.0f, -0.001f) + planeYZ);
        vertices.Add(new Vector3(endX, 0.0f, -0.001f) + planeYZ);
        vertices.Add(new Vector3(startX, -width, -0.001f) + planeYZ);
        vertices.Add(new Vector3(endX, -width, -0.001f) + planeYZ);

        triangles.Add(baseIndex);
        triangles.Add(baseIndex + 1);
        triangles.Add(baseIndex + 2);
        triangles.Add(baseIndex + 2);
        triangles.Add(baseIndex + 1);
        triangles.Add(baseIndex + 3);
    }

    private static bool Approximately(Vector3 a, Vector3 b)
    {
        return Mathf.Approximately(a.x, b.x) &&
               Mathf.Approximately(a.y, b.y) &&
               Mathf.Approximately(a.z, b.z);
    }
}
