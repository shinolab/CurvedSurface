using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class Experiment1DisplayMmCalibrationHelper
{
    [SerializeField] private float calibrationBarPx = 300.0f;
    [SerializeField] private float calibrationBarMeasuredMm = 86.3f;

    public float CalibrationBarPx => Mathf.Max(0.001f, calibrationBarPx);
    public float CalibrationBarMeasuredMm => Mathf.Max(0.001f, calibrationBarMeasuredMm);
    public float ScreenMmPerPx => CalibrationBarMeasuredMm / CalibrationBarPx;
    public float PxPerMm => CalibrationBarPx / CalibrationBarMeasuredMm;

    public void Validate()
    {
        calibrationBarPx = Mathf.Max(0.001f, calibrationBarPx);
        calibrationBarMeasuredMm = Mathf.Max(0.001f, calibrationBarMeasuredMm);
    }

    public float MmToPx(float mm)
    {
        return mm * PxPerMm;
    }

    public float MToPx(float meters)
    {
        return MmToPx(meters * 1000.0f);
    }
}

public enum Experiment1ReferenceCurveDisplayMode
{
    FixedWidthArc,
    SmallSemicircle
}

public readonly struct Experiment1ExtendedReferenceCurveMapping
{
    public Experiment1ExtendedReferenceCurveMapping(
        float rDisplayMm,
        float x,
        float visualReferenceWidthMm,
        float rSemicircleMm,
        Experiment1ReferenceCurveDisplayMode displayMode,
        float displayWidthMm,
        float matchedVisualCurvature)
    {
        RDisplayMm = rDisplayMm;
        X = x;
        VisualReferenceWidthMm = visualReferenceWidthMm;
        RSemicircleMm = rSemicircleMm;
        DisplayMode = displayMode;
        DisplayWidthMm = displayWidthMm;
        MatchedVisualCurvature = matchedVisualCurvature;
    }

    public float RDisplayMm { get; }
    public float X { get; }
    public float VisualReferenceWidthMm { get; }
    public float RSemicircleMm { get; }
    public Experiment1ReferenceCurveDisplayMode DisplayMode { get; }
    public float DisplayWidthMm { get; }
    public float DisplayHalfWidthMm => DisplayWidthMm * 0.5f;
    public float MatchedVisualCurvature { get; }
}

public static class Experiment1ExtendedReferenceCurveMapper
{
    public static Experiment1ExtendedReferenceCurveMapping Map(
        float rDisplayMm,
        float rDisplayMinExtendedMm,
        float visualReferenceWidthMm,
        float rDisplayMaxMm)
    {
        var minRadius = Mathf.Max(0.001f, rDisplayMinExtendedMm);
        var maxRadius = Mathf.Max(minRadius, rDisplayMaxMm);
        var referenceWidth = Mathf.Max(0.001f, visualReferenceWidthMm);
        var semicircleRadius = referenceWidth * 0.5f;
        var clampedRadius = Mathf.Clamp(rDisplayMm, minRadius, maxRadius);
        var mode = clampedRadius < semicircleRadius
            ? Experiment1ReferenceCurveDisplayMode.SmallSemicircle
            : Experiment1ReferenceCurveDisplayMode.FixedWidthArc;
        var displayWidth = mode == Experiment1ReferenceCurveDisplayMode.SmallSemicircle
            ? clampedRadius * 2.0f
            : referenceWidth;

        return new Experiment1ExtendedReferenceCurveMapping(
            clampedRadius,
            XFromRDisplayMm(clampedRadius, minRadius, maxRadius),
            referenceWidth,
            semicircleRadius,
            mode,
            displayWidth,
            1.0f / Mathf.Max(0.000001f, clampedRadius));
    }

    public static float XFromRDisplayMm(float rDisplayMm, float rDisplayMinExtendedMm, float rDisplayMaxMm)
    {
        var minRadius = Mathf.Max(0.001f, rDisplayMinExtendedMm);
        var maxRadius = Mathf.Max(minRadius, rDisplayMaxMm);
        var clampedRadius = Mathf.Clamp(rDisplayMm, minRadius, maxRadius);
        var logRange = Mathf.Log(maxRadius / minRadius);
        return logRange > 0.000001f
            ? Mathf.Clamp01(Mathf.Log(clampedRadius / minRadius) / logRange)
            : 0.0f;
    }

    public static float RDisplayMmFromX(float x, float rDisplayMinExtendedMm, float rDisplayMaxMm)
    {
        var minRadius = Mathf.Max(0.001f, rDisplayMinExtendedMm);
        var maxRadius = Mathf.Max(minRadius, rDisplayMaxMm);
        return minRadius * Mathf.Pow(maxRadius / minRadius, Mathf.Clamp01(x));
    }
}

internal static class Experiment1TuningGuiDraw
{
    private static Texture2D _whiteTexture;

    private static Texture2D WhiteTexture
    {
        get
        {
            if (_whiteTexture != null)
            {
                return _whiteTexture;
            }

            _whiteTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            _whiteTexture.SetPixel(0, 0, Color.white);
            _whiteTexture.Apply();
            return _whiteTexture;
        }
    }

    public static void Rect(Rect rect, Color color)
    {
        var oldColor = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, WhiteTexture);
        GUI.color = oldColor;
    }

    public static void Line(Vector2 start, Vector2 end, Color color, float thicknessPx)
    {
        var delta = end - start;
        var length = delta.magnitude;
        if (length <= 0.001f)
        {
            return;
        }

        var oldMatrix = GUI.matrix;
        var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
        GUIUtility.RotateAroundPivot(angle, start);
        Rect(new Rect(start.x, start.y - thicknessPx * 0.5f, length, thicknessPx), color);
        GUI.matrix = oldMatrix;
    }

    public static void Polyline(IList<Vector2> points, Color color, float thicknessPx)
    {
        if (points == null || points.Count < 2)
        {
            return;
        }

        for (var i = 0; i < points.Count - 1; i++)
        {
            Line(points[i], points[i + 1], color, thicknessPx);
        }

        var capRadius = Mathf.Max(0.5f, thicknessPx * 0.55f);
        for (var i = 0; i < points.Count; i++)
        {
            FilledCircle(points[i], capRadius, color);
        }
    }

    public static void Circle(Vector2 center, float radiusPx, Color color, float thicknessPx, int segments = 96)
    {
        var safeRadius = Mathf.Max(0.5f, radiusPx);
        var safeSegments = Mathf.Max(8, segments);
        var previous = center + new Vector2(safeRadius, 0.0f);

        for (var i = 1; i <= safeSegments; i++)
        {
            var angle = (i / (float)safeSegments) * Mathf.PI * 2.0f;
            var next = center + new Vector2(Mathf.Cos(angle) * safeRadius, Mathf.Sin(angle) * safeRadius);
            Line(previous, next, color, thicknessPx);
            previous = next;
        }
    }

    public static void Arc(
        Vector2 center,
        float radiusPx,
        float startAngleDeg,
        float endAngleDeg,
        Color color,
        float thicknessPx,
        int segments = 96)
    {
        var safeRadius = Mathf.Max(0.5f, radiusPx);
        var safeSegments = Mathf.Max(2, segments);
        var startRad = startAngleDeg * Mathf.Deg2Rad;
        var endRad = endAngleDeg * Mathf.Deg2Rad;
        var previous = center + new Vector2(Mathf.Cos(startRad) * safeRadius, Mathf.Sin(startRad) * safeRadius);

        for (var i = 1; i <= safeSegments; i++)
        {
            var t = i / (float)safeSegments;
            var angle = Mathf.Lerp(startRad, endRad, t);
            var next = center + new Vector2(Mathf.Cos(angle) * safeRadius, Mathf.Sin(angle) * safeRadius);
            Line(previous, next, color, thicknessPx);
            previous = next;
        }
    }

    public static void FilledCircle(Vector2 center, float radiusPx, Color color)
    {
        var safeRadius = Mathf.Max(0.5f, radiusPx);
        var steps = Mathf.CeilToInt(safeRadius);

        for (var y = -steps; y <= steps; y++)
        {
            var halfWidth = Mathf.Sqrt(Mathf.Max(0.0f, safeRadius * safeRadius - y * y));
            Rect(new Rect(center.x - halfWidth, center.y + y, halfWidth * 2.0f, 1.5f), color);
        }
    }

    public static GUIStyle MakeLabelStyle(int fontSize, Color textColor, FontStyle fontStyle = FontStyle.Normal)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.Max(8, fontSize),
            normal = { textColor = textColor },
            fontStyle = fontStyle,
            wordWrap = true,
            richText = false
        };
        ApplyTextColorToAllStates(style, textColor);
        return style;
    }

    public static void TextPanel(Rect rect, string text, int fontSize, Color textColor, Color backgroundColor)
    {
        Rect(rect, backgroundColor);
        var style = MakeLabelStyle(fontSize, textColor);
        GUI.Label(new Rect(rect.x + 12.0f, rect.y + 10.0f, rect.width - 24.0f, rect.height - 20.0f), text, style);
    }

    private static void ApplyTextColorToAllStates(GUIStyle style, Color textColor)
    {
        if (style == null)
        {
            return;
        }

        style.normal.textColor = textColor;
        style.hover.textColor = textColor;
        style.active.textColor = textColor;
        style.focused.textColor = textColor;
        style.onNormal.textColor = textColor;
        style.onHover.textColor = textColor;
        style.onActive.textColor = textColor;
        style.onFocused.textColor = textColor;
    }
}
