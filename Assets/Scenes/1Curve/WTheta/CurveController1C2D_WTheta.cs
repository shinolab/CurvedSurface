using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class CurveController1C2D_WTheta : MonoBehaviour
{
    [SerializeField] private Manager1C2D_WTheta manager;
    [SerializeField] private float width = 0.004f;
    [SerializeField] private int quality = 100;

    private Mesh _mesh;
    private float _previousHalfWidth = -1.0f;
    private float _previousRadius = -1.0f;
    private float _previousHeight = -1.0f;
    private Vector3 _previousPlaneYZ = new Vector3(float.NaN, float.NaN, float.NaN);

    private void Start()
    {
        if (manager == null)
        {
            manager = FindObjectOfType<Manager1C2D_WTheta>();
        }

        var meshFilter = GetComponent<MeshFilter>();
        _mesh = meshFilter.sharedMesh;

        if (_mesh == null)
        {
            _mesh = new Mesh { name = "WThetaCurveMesh" };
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
        var planeYZ = manager.PlaneYZ;

        if (!force &&
            Mathf.Approximately(_previousHalfWidth, halfWidth) &&
            Mathf.Approximately(_previousRadius, radius) &&
            Mathf.Approximately(_previousHeight, height) &&
            Approximately(_previousPlaneYZ, planeYZ))
        {
            return;
        }

        CreateConvex();

        _previousHalfWidth = halfWidth;
        _previousRadius = radius;
        _previousHeight = height;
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
        var thetaMax = manager.ThetaMax;

        if (halfWidth <= 0.0f || curveRadius <= 0.0f || thetaMax <= 0.0f)
        {
            _mesh.Clear();
            return;
        }

        var startAngle = 90.0f - thetaMax * Mathf.Rad2Deg;
        var areaAngle = 2.0f * thetaMax * Mathf.Rad2Deg;
        var max = Mathf.Max(1, Mathf.RoundToInt(quality * areaAngle / 180.0f));
        var planeYZ = manager.PlaneYZ;

        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        var innerRadius = Mathf.Max(0.0001f, curveRadius - width);

        for (var i = 0; i <= max; i++)
        {
            var angle = i * areaAngle / max + startAngle;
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

        _mesh.Clear();
        _mesh.SetVertices(vertices);
        _mesh.SetTriangles(triangles, 0);
        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();

        var pos = transform.position;
        pos.y = curveHeight - curveRadius;
        transform.position = pos;
    }

    private static bool Approximately(Vector3 a, Vector3 b)
    {
        return Mathf.Approximately(a.x, b.x) &&
               Mathf.Approximately(a.y, b.y) &&
               Mathf.Approximately(a.z, b.z);
    }
}
