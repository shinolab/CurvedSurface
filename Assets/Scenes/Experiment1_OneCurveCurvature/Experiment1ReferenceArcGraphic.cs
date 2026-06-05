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

        for (var i = 0; i < _points.Count - 1; i++)
        {
            AddSegment(vh, _points[i], _points[i + 1]);
        }
    }

    private void AddSegment(VertexHelper vh, Vector2 start, Vector2 end)
    {
        var delta = end - start;
        var length = delta.magnitude;

        if (length <= 0.001f)
        {
            return;
        }

        var normal = new Vector2(-delta.y, delta.x) / length;
        var halfWidth = _lineThicknessPx * 0.5f;
        var offset = normal * halfWidth;

        var vertex = UIVertex.simpleVert;
        vertex.color = color;

        var startIndex = vh.currentVertCount;

        vertex.position = start - offset;
        vh.AddVert(vertex);
        vertex.position = start + offset;
        vh.AddVert(vertex);
        vertex.position = end + offset;
        vh.AddVert(vertex);
        vertex.position = end - offset;
        vh.AddVert(vertex);

        vh.AddTriangle(startIndex, startIndex + 1, startIndex + 2);
        vh.AddTriangle(startIndex, startIndex + 2, startIndex + 3);
    }

    protected override void OnDisable()
    {
        canvasRenderer.Clear();
        base.OnDisable();
    }
}
