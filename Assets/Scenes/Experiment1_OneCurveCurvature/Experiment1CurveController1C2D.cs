using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class Experiment1CurveController1C2D : MonoBehaviour
{
    [SerializeField] private Experiment1Manager1C2D manager;
    [SerializeField] private float width = 0.004f;
    [SerializeField] private int quality = 100;

    private Mesh _mesh;
    private float _previousHalfWidth = -1.0f;
    private float _previousCurveRadius = -1.0f;
    private float _previousCurveHeightDepth = -1.0f;
    private float _previousThetaMax = -1.0f;
    private Vector3 _previousPlaneYZ = new Vector3(float.NaN, float.NaN, float.NaN);
    private bool _overridePreviewThetaMax;
    private float _previewThetaMaxOverrideRad = Mathf.PI / 4.0f;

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
            _mesh = new Mesh { name = "Experiment1CurveMesh" };
            meshFilter.sharedMesh = _mesh;
        }

        _mesh.MarkDynamic();
        RebuildIfNeeded(true);
    }

    public void SetPreviewThetaMaxOverride(bool enabled, float thetaMaxRad)
    {
        var safeTheta = Mathf.Clamp(thetaMaxRad, 0.0001f, Mathf.PI * 0.5f);
        if (_overridePreviewThetaMax == enabled && Mathf.Approximately(_previewThetaMaxOverrideRad, safeTheta))
        {
            return;
        }

        _overridePreviewThetaMax = enabled;
        _previewThetaMaxOverrideRad = safeTheta;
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
        var thetaMax = _overridePreviewThetaMax ? _previewThetaMaxOverrideRad : manager.ThetaMax;
        var curveRadius = manager.CurveRadius;
        var curveHeightDepth = manager.CurveHeightDepth;
        var planeYZ = manager.PlaneYZ;

        if (_overridePreviewThetaMax)
        {
            var sinTheta = Mathf.Max(0.000001f, Mathf.Sin(thetaMax));
            curveRadius = halfWidth / sinTheta;
            curveHeightDepth = halfWidth * Mathf.Tan(thetaMax * 0.5f);
        }

        if (!force &&
            Mathf.Approximately(_previousHalfWidth, halfWidth) &&
            Mathf.Approximately(_previousCurveRadius, curveRadius) &&
            Mathf.Approximately(_previousCurveHeightDepth, curveHeightDepth) &&
            Mathf.Approximately(_previousThetaMax, thetaMax) &&
            Approximately(_previousPlaneYZ, planeYZ))
        {
            return;
        }

        CreateConvex(halfWidth, curveRadius, curveHeightDepth, thetaMax);

        _previousHalfWidth = halfWidth;
        _previousCurveRadius = curveRadius;
        _previousCurveHeightDepth = curveHeightDepth;
        _previousThetaMax = thetaMax;
        _previousPlaneYZ = planeYZ;
    }

    private void UpdateColor()
    {
        if (manager == null)
        {
            return;
        }

        var rendererComponent = GetComponent<MeshRenderer>();

        switch (manager.FlagLM)
        {
            case 1:
            case 4:
                rendererComponent.material.color = new Color32(92, 135, 245, 255);
                break;
            case 2:
            case 5:
                rendererComponent.material.color = new Color32(185, 105, 235, 255);
                break;
            case 0:
            case 3:
            default:
                rendererComponent.material.color = new Color32(245, 110, 120, 255);
                break;
        }
    }

    private void CreateConvex(float halfCurveLength, float curveRadius, float curveHeightDepth, float thetaMax)
    {
        if (halfCurveLength <= 0.0f || curveRadius <= 0.0f || thetaMax <= 0.0f)
        {
            _mesh.Clear();
            return;
        }

        var startAngle = 90.0f - thetaMax * Mathf.Rad2Deg;
        var areaAngle = 2.0f * thetaMax * Mathf.Rad2Deg;
        var max = Mathf.Max(1, Mathf.RoundToInt(quality * areaAngle / 180.0f));
        var planeYZ = manager.PlaneYZ;
        var innerRadius = Mathf.Max(0.0001f, curveRadius - width);

        var vertices = new List<Vector3>();
        var triangles = new List<int>();

        for (var i = 0; i <= max; i++)
        {
            var angle = i * areaAngle / (float)max + startAngle;
            var sin = Mathf.Sin(angle * Mathf.Deg2Rad);
            var cos = Mathf.Cos(angle * Mathf.Deg2Rad);

            vertices.Add(new Vector3(cos * innerRadius, sin * innerRadius, 0.0f) + planeYZ);
            vertices.Add(new Vector3(cos * curveRadius, sin * curveRadius, 0.0f) + planeYZ);

            if (i <= max - 1)
            {
                var baseIndex = 2 * i;
                triangles.Add(baseIndex);
                triangles.Add(baseIndex + 3);
                triangles.Add(baseIndex + 1);
                triangles.Add(baseIndex);
                triangles.Add(baseIndex + 2);
                triangles.Add(baseIndex + 3);
            }
        }

        ApplyMesh(vertices, triangles);

        var pos = transform.position;
        pos.y = curveHeightDepth - curveRadius;
        transform.position = pos;
    }

    private void ApplyMesh(List<Vector3> vertices, List<int> triangles)
    {
        _mesh.Clear();
        _mesh.SetVertices(vertices);
        _mesh.SetTriangles(triangles, 0);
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
