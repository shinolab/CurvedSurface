using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class PlaneController2C2D_NoAwaitCompare : MonoBehaviour
{
    [SerializeField] private Manager2C2D_NoAwaitCompare _manager;

    private Mesh _mesh;

    private float _curveDistance;
    private float _halfCurveLength;
    private Vector3 _planeYZ;

    private float _previousCurveDistance = -1.0f;
    private float _previousHalfCurveLength = -1.0f;

    private const float Length = 0.25f;
    private const float Width = 0.004f;
    private static readonly Color PlaneColor = new Color(0.3176471f, 1.0f, 0.3058824f, 1.0f);

    private void Start()
    {
        if (_manager == null)
        {
            var managerObj = GameObject.Find("Manager");
            if (managerObj != null) _manager = managerObj.GetComponent<Manager2C2D_NoAwaitCompare>();
        }

        var meshFilter = GetComponent<MeshFilter>();
        if (meshFilter.sharedMesh == null)
        {
            _mesh = new Mesh { name = "Plane2CurvesMesh" };
            _mesh.MarkDynamic();
            meshFilter.sharedMesh = _mesh;
        }
        else
        {
            _mesh = meshFilter.sharedMesh;
            _mesh.MarkDynamic();
        }

        GetComponent<MeshRenderer>().material.color = PlaneColor;
    }

    private void Update()
    {
        if (_manager == null) return;

        _curveDistance = _manager.CurveDistance;
        _halfCurveLength = _manager.HalfCurveLength;
        _planeYZ = _manager.PlaneYZ;

        if (_previousCurveDistance != _curveDistance || _previousHalfCurveLength != _halfCurveLength)
        {
            DetectPlane();
            _previousCurveDistance = _curveDistance;
            _previousHalfCurveLength = _halfCurveLength;
        }
    }

    private void DetectPlane()
    {
        if (_mesh == null) return;

        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        var halfDistance = _curveDistance * 0.5f;

        AppendQuad(vertices, triangles,
            halfDistance + _halfCurveLength,
            halfDistance + _halfCurveLength + Length);

        AppendQuad(vertices, triangles,
            -halfDistance - _halfCurveLength - Length,
            -halfDistance - _halfCurveLength);

        if (halfDistance > _halfCurveLength)
        {
            AppendQuad(vertices, triangles,
                -halfDistance + _halfCurveLength,
                halfDistance - _halfCurveLength);
        }

        _mesh.Clear();
        _mesh.SetVertices(vertices);
        _mesh.SetTriangles(triangles, 0);
        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();

        var pos = transform.position;
        pos.x = _planeYZ.x;
        pos.y = _planeYZ.y;
        pos.z = _planeYZ.z;
        transform.position = pos;
    }

    private static void AppendQuad(List<Vector3> vertices, List<int> triangles, float xMin, float xMax)
    {
        var start = vertices.Count;
        vertices.Add(new Vector3(xMin, 0.0f, -0.001f));
        vertices.Add(new Vector3(xMax, 0.0f, -0.001f));
        vertices.Add(new Vector3(xMin, -Width, -0.001f));
        vertices.Add(new Vector3(xMax, -Width, -0.001f));

        triangles.Add(start + 0);
        triangles.Add(start + 1);
        triangles.Add(start + 2);
        triangles.Add(start + 2);
        triangles.Add(start + 1);
        triangles.Add(start + 3);
    }
}
