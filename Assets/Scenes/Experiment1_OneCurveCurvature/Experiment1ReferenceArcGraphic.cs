using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public class Experiment1ReferenceArcGraphic : MaskableGraphic
{
    private readonly List<Vector2> _points = new List<Vector2>();
    private float _lineThicknessPx = 8.0f;
    public void SetArc(IList<Vector2> points, float lineThicknessPx, Color lineColor)
    {
        canvasRenderer.Clear();
        _points.Clear();

        if (points != null)
        {
            for (var i = 0; i < points.Count; i++)
            {
                _points.Add(points[i]);
            }
        }

        _lineThicknessPx = Mathf.Max(1.0f, lineThicknessPx);
        color = lineColor;
        SetAllDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        if (_points.Count < 2)
        {
            return;
        }

        var vertex = UIVertex.simpleVert;
        vertex.color = color;
        var halfWidth = _lineThicknessPx * 0.5f;

        for (var i = 0; i < _points.Count; i++)
        {
            var offset = ComputeJoinOffset(i, halfWidth);

            vertex.position = _points[i] - offset;
            vh.AddVert(vertex);
            vertex.position = _points[i] + offset;
            vh.AddVert(vertex);
        }

        for (var i = 0; i < _points.Count - 1; i++)
        {
            var startIndex = i * 2;
            vh.AddTriangle(startIndex, startIndex + 1, startIndex + 3);
            vh.AddTriangle(startIndex, startIndex + 3, startIndex + 2);
        }
    }

    private Vector2 ComputeJoinOffset(int index, float halfWidth)
    {
        if (_points.Count < 2)
        {
            return Vector2.up * halfWidth;
        }

        if (index <= 0)
        {
            return SegmentNormal(_points[0], _points[1]) * halfWidth;
        }

        if (index >= _points.Count - 1)
        {
            return SegmentNormal(_points[_points.Count - 2], _points[_points.Count - 1]) * halfWidth;
        }

        var previousNormal = SegmentNormal(_points[index - 1], _points[index]);
        var nextNormal = SegmentNormal(_points[index], _points[index + 1]);
        var miter = previousNormal + nextNormal;
        if (miter.sqrMagnitude <= 0.000001f)
        {
            return nextNormal * halfWidth;
        }

        miter.Normalize();
        var denominator = Mathf.Max(0.35f, Mathf.Abs(Vector2.Dot(miter, previousNormal)));
        return miter * Mathf.Min(halfWidth / denominator, halfWidth * 2.5f);
    }

    private static Vector2 SegmentNormal(Vector2 start, Vector2 end)
    {
        var delta = end - start;
        var length = delta.magnitude;
        return length <= 0.001f
            ? Vector2.up
            : new Vector2(-delta.y, delta.x) / length;
    }

    protected override void OnDisable()
    {
        canvasRenderer.Clear();
        base.OnDisable();
    }
}
