using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class CurveController2C2D_Experiment2ToH : MonoBehaviour
{
    [SerializeField] private Experiment2ToHManager2C2D manager;
    [SerializeField] private float width = 0.004f;
    [SerializeField] private int quality = 100;

    private Mesh _mesh;
    private float _previousHalfWidth = -1.0f;
    private float _previousRadius = -1.0f;
    private float _previousHeight = -1.0f;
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
            _mesh = new Mesh { name = "Experiment2ToHCurveMesh" };
            meshFilter.sharedMesh = _mesh;
        }

        _mesh.MarkDynamic();
        RebuildIfNeeded(true);
    }

    private void Update()
    {
        RebuildIfNeeded(false);
        UpdateColor();
    }

    private void RebuildIfNeeded(bool force)
    {
        if (manager == null || _mesh == null)
        {
            return;
        }

        var halfWidth = manager.HalfStimulusWidth;
        var radius = manager.CurveRadius;
        var height = manager.CurveHeightDepth;
        var curveDistance = manager.CurveDistance;
        var planeYZ = manager.PlaneYZ;

        if (!force &&
            Mathf.Approximately(_previousHalfWidth, halfWidth) &&
            Mathf.Approximately(_previousRadius, radius) &&
            Mathf.Approximately(_previousHeight, height) &&
            Mathf.Approximately(_previousCurveDistance, curveDistance) &&
            Approximately(_previousPlaneYZ, planeYZ))
        {
            return;
        }

        CreateConvex();

        _previousHalfWidth = halfWidth;
        _previousRadius = radius;
        _previousHeight = height;
        _previousCurveDistance = curveDistance;
        _previousPlaneYZ = planeYZ;
    }

    private void UpdateColor()
    {
        if (manager == null)
        {
            return;
        }

        var rendererComponent = GetComponent<MeshRenderer>();
        rendererComponent.material.color = manager.FlagLM == 1
            ? new Color32(92, 135, 245, 255)
            : new Color32(245, 110, 120, 255);
    }

    private void CreateConvex()
    {
        var halfWidth = manager.HalfStimulusWidth;
        var curveRadius = manager.CurveRadius;
        var curveHeight = manager.CurveHeightDepth;
        var curveDistance = manager.CurveDistance;
        var thetaMax = manager.ThetaMax;

        if (halfWidth <= 0.0f || curveRadius <= 0.0f || thetaMax <= 0.0f)
        {
            _mesh.Clear();
            return;
        }

        var areaAngle = 2.0f * thetaMax * Mathf.Rad2Deg;
        var fullSegmentCount = Mathf.Max(1, Mathf.RoundToInt(quality * areaAngle / 180.0f));
        var planeYZ = manager.PlaneYZ;

        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        var innerRadius = Mathf.Max(0.0001f, curveRadius - width);
        var halfDistance = curveDistance * 0.5f;

        var leftLocalMinX = -halfWidth;
        var leftLocalMaxX = Mathf.Min(halfWidth, halfDistance);
        var rightLocalMinX = Mathf.Max(-halfWidth, -halfDistance);
        var rightLocalMaxX = halfWidth;

        AddConvexArcSegment(
            vertices,
            triangles,
            -halfDistance,
            leftLocalMinX,
            leftLocalMaxX,
            curveRadius,
            innerRadius,
            SegmentCountForRange(leftLocalMinX, leftLocalMaxX, halfWidth, fullSegmentCount),
            planeYZ);

        AddConvexArcSegment(
            vertices,
            triangles,
            halfDistance,
            rightLocalMinX,
            rightLocalMaxX,
            curveRadius,
            innerRadius,
            SegmentCountForRange(rightLocalMinX, rightLocalMaxX, halfWidth, fullSegmentCount),
            planeYZ);

        _mesh.Clear();
        _mesh.SetVertices(vertices);
        _mesh.SetTriangles(triangles, 0);
        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();

        var pos = transform.position;
        pos.y = curveHeight - curveRadius;
        transform.position = pos;
    }

    private static int SegmentCountForRange(float localMinX, float localMaxX, float halfWidth, int fullSegmentCount)
    {
        if (localMaxX <= localMinX || halfWidth <= 0.0f)
        {
            return 0;
        }

        var normalizedWidth = Mathf.Clamp01((localMaxX - localMinX) / (2.0f * halfWidth));
        return Mathf.Max(1, Mathf.RoundToInt(fullSegmentCount * normalizedWidth));
    }

    private static void AddConvexArcSegment(
        List<Vector3> vertices,
        List<int> triangles,
        float curveCenterX,
        float localMinX,
        float localMaxX,
        float curveRadius,
        float innerRadius,
        int segmentCount,
        Vector3 planeYZ)
    {
        if (segmentCount <= 0 || localMaxX <= localMinX)
        {
            return;
        }

        var curveStartIndex = vertices.Count;

        for (var i = 0; i <= segmentCount; i++)
        {
            var t = i / (float)segmentCount;
            var localX = Mathf.Lerp(localMaxX, localMinX, t);
            var angle = Mathf.Acos(Mathf.Clamp(localX / curveRadius, -1.0f, 1.0f));
            var sin = Mathf.Sin(angle);
            var cos = Mathf.Cos(angle);

            vertices.Add(new Vector3(curveCenterX + cos * innerRadius, sin * innerRadius, 0.0f) + planeYZ);
            vertices.Add(new Vector3(curveCenterX + cos * curveRadius, sin * curveRadius, 0.0f) + planeYZ);

            if (i >= segmentCount)
            {
                continue;
            }

            var baseIndex = curveStartIndex + 2 * i;
            triangles.Add(baseIndex);
            triangles.Add(baseIndex + 3);
            triangles.Add(baseIndex + 1);
            triangles.Add(baseIndex);
            triangles.Add(baseIndex + 2);
            triangles.Add(baseIndex + 3);
        }
    }

    private static bool Approximately(Vector3 a, Vector3 b)
    {
        return Mathf.Approximately(a.x, b.x) &&
               Mathf.Approximately(a.y, b.y) &&
               Mathf.Approximately(a.z, b.z);
    }
}
