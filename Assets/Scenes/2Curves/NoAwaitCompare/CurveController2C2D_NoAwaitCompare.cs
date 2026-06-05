using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class CurveController2C2D_NoAwaitCompare : MonoBehaviour
{
    [SerializeField] private Manager2C2D_NoAwaitCompare _manager;

    private Mesh _mesh;

    private float _curveRadius;
    private float _curveHeightDepth;
    private float _curveDistance;
    private float _delay;
    private float _halfCurveLength;
    private bool _flagVideoConvex = true;
    private int _flagLM;
    private Vector3 _planeYZ;

    private float _previousCurveRadius = -1.0f;
    private float _previousCurveHeightDepth = -1.0f;
    private float _previousCurveDistance = -1.0f;
    private float _previousDelay = -1.0f;
    private float _previousHalfCurveLength = -1.0f;
    private bool _previousFlagVideoConvex;
    private int _previousFlagLM = -1;

    private const float Width = 0.004f;
    private const int Quality180 = 240;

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
            _mesh = new Mesh { name = "Curve2CurvesMesh" };
            _mesh.MarkDynamic();
            meshFilter.sharedMesh = _mesh;
        }
        else
        {
            _mesh = meshFilter.sharedMesh;
            _mesh.MarkDynamic();
        }
    }

    private void Update()
    {
        if (_manager == null) return;

        _curveRadius = _manager.CurveRadius;
        _curveHeightDepth = _manager.CurveHeightDepth;
        _curveDistance = _manager.CurveDistance;
        _delay = _manager.Delay;
        _halfCurveLength = _manager.HalfCurveLength;
        _flagVideoConvex = _manager.FlagVideoConvex;
        _flagLM = _manager.FlagLM;
        _planeYZ = _manager.PlaneYZ;

        if (_previousCurveRadius != _curveRadius ||
            _previousCurveHeightDepth != _curveHeightDepth ||
            _previousCurveDistance != _curveDistance ||
            _previousDelay != _delay ||
            _previousHalfCurveLength != _halfCurveLength ||
            _previousFlagVideoConvex != _flagVideoConvex)
        {
            RebuildMesh();
            _previousCurveRadius = _curveRadius;
            _previousCurveHeightDepth = _curveHeightDepth;
            _previousCurveDistance = _curveDistance;
            _previousDelay = _delay;
            _previousHalfCurveLength = _halfCurveLength;
            _previousFlagVideoConvex = _flagVideoConvex;
        }

        if (_previousFlagLM != _flagLM)
        {
            ApplyColor();
            _previousFlagLM = _flagLM;
        }
    }

    private void RebuildMesh()
    {
        if (_mesh == null) return;

        if (_curveRadius <= 0.0f || _halfCurveLength <= 0.0f)
        {
            _mesh.Clear();
            ApplyTransform();
            return;
        }

        var vertices = new List<Vector3>();
        var triangles = new List<int>();

        if (_flagVideoConvex)
        {
            BuildConvex(vertices, triangles);
        }
        else
        {
            BuildConcave(vertices, triangles);
        }

        _mesh.Clear();
        _mesh.SetVertices(vertices);
        _mesh.SetTriangles(triangles, 0);
        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();

        ApplyTransform();
        ApplyColor();
    }

    private void BuildConvex(List<Vector3> vertices, List<int> triangles)
    {
        if (Mathf.Approximately(_curveDistance, 0.0f))
        {
            var angle = Mathf.Atan2(Mathf.Abs(_curveRadius - _curveHeightDepth), Mathf.Max(_halfCurveLength, 0.0001f)) * Mathf.Rad2Deg;
            AppendArcStrip(vertices, triangles, 0.0f, Mathf.Max(0.0001f, _curveRadius - Width), _curveRadius, angle, 180.0f - 2.0f * angle, false);
            return;
        }

        var halfDistance = _curveDistance * 0.5f;
        var overlap = halfDistance < _halfCurveLength;
        var angle1 = Mathf.Atan2(Mathf.Abs(_curveRadius - _curveHeightDepth), Mathf.Max(_halfCurveLength, 0.0001f)) * Mathf.Rad2Deg;
        var startRight = angle1;
        var startLeft = angle1;
        var areaAngle = 180.0f - 2.0f * angle1;

        if (overlap)
        {
            var cosArgument = Mathf.Clamp(halfDistance / Mathf.Max(_curveRadius, 0.0001f), -1.0f, 1.0f);
            var angle2 = Mathf.Acos(cosArgument) * Mathf.Rad2Deg;
            startLeft = angle2;
            areaAngle = 180.0f - angle1 - angle2;
        }

        AppendArcStrip(vertices, triangles, -halfDistance, Mathf.Max(0.0001f, _curveRadius - Width), _curveRadius, startLeft, areaAngle, false);
        AppendArcStrip(vertices, triangles, halfDistance, Mathf.Max(0.0001f, _curveRadius - Width), _curveRadius, startRight, areaAngle, false);
    }

    private void BuildConcave(List<Vector3> vertices, List<int> triangles)
    {
        if (Mathf.Approximately(_curveDistance, 0.0f))
        {
            var angle = Mathf.Atan2(Mathf.Abs(_curveRadius - _curveHeightDepth), Mathf.Max(_halfCurveLength, 0.0001f)) * Mathf.Rad2Deg;
            AppendArcStrip(vertices, triangles, 0.0f, _curveRadius, _curveRadius + Width, 180.0f + angle, 180.0f - 2.0f * angle, true);
            return;
        }

        var halfDistance = _curveDistance * 0.5f;
        var overlap = halfDistance < _halfCurveLength;
        var angle1 = Mathf.Atan2(Mathf.Abs(_curveRadius - _curveHeightDepth), Mathf.Max(_halfCurveLength, 0.0001f)) * Mathf.Rad2Deg;
        var startLeft = 180.0f + angle1;
        var startRight = 180.0f + angle1;
        var areaAngle = 180.0f - 2.0f * angle1;

        if (overlap)
        {
            var cosArgument = Mathf.Clamp(halfDistance / Mathf.Max(_curveRadius, 0.0001f), -1.0f, 1.0f);
            var angle2 = Mathf.Acos(cosArgument) * Mathf.Rad2Deg;
            startRight = 180.0f + angle2;
            areaAngle = 180.0f - angle1 - angle2;
        }

        AppendArcStrip(vertices, triangles, -halfDistance, _curveRadius, _curveRadius + Width, startLeft, areaAngle, true);
        AppendArcStrip(vertices, triangles, halfDistance, _curveRadius, _curveRadius + Width, startRight, areaAngle, true);
    }

    private static void AppendArcStrip(
        List<Vector3> vertices,
        List<int> triangles,
        float centerX,
        float innerRadius,
        float outerRadius,
        float startAngleDeg,
        float areaAngleDeg,
        bool reverseWinding)
    {
        var segments = Mathf.Max(1, Mathf.RoundToInt(Quality180 * Mathf.Clamp(areaAngleDeg, 0.0f, 180.0f) / 180.0f));
        var baseIndex = vertices.Count;

        for (var i = 0; i <= segments; i++)
        {
            var t = i / (float)segments;
            var theta = (startAngleDeg + areaAngleDeg * t) * Mathf.Deg2Rad;
            var sin = Mathf.Sin(theta);
            var cos = Mathf.Cos(theta);

            vertices.Add(new Vector3(centerX + cos * innerRadius, sin * innerRadius, 0.0f));
            vertices.Add(new Vector3(centerX + cos * outerRadius, sin * outerRadius, 0.0f));

            if (i >= segments) continue;

            var idx = baseIndex + i * 2;
            if (reverseWinding)
            {
                triangles.Add(idx + 3);
                triangles.Add(idx + 1);
                triangles.Add(idx);
                triangles.Add(idx + 3);
                triangles.Add(idx);
                triangles.Add(idx + 2);
            }
            else
            {
                triangles.Add(idx);
                triangles.Add(idx + 3);
                triangles.Add(idx + 1);
                triangles.Add(idx);
                triangles.Add(idx + 2);
                triangles.Add(idx + 3);
            }
        }
    }

    private void ApplyTransform()
    {
        var pos = transform.position;
        pos.x = _planeYZ.x;
        pos.y = _flagVideoConvex
            ? _planeYZ.y - _curveRadius + _curveHeightDepth
            : _planeYZ.y + _curveRadius - _curveHeightDepth;
        pos.z = _planeYZ.z;
        transform.position = pos;
    }

    private void ApplyColor()
    {
        var renderer = GetComponent<MeshRenderer>();
        renderer.material.color = _flagLM switch
        {
            0 or 3 => new Color32(255, 162, 162, 255),
            1 or 4 => new Color32(162, 190, 255, 255),
            2 or 5 => new Color32(205, 134, 255, 255),
            _ => renderer.material.color
        };
    }
}
