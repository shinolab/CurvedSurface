using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

[DefaultExecutionOrder(100)]
public sealed class Experiment1CurvatureReferenceView : MonoBehaviour
{
    [Header("Display Calibration")]
    [SerializeField] private Experiment1DisplayMmCalibrationHelper displayCalibration = new Experiment1DisplayMmCalibrationHelper();

    [Header("Reference Arc")]
    [SerializeField] private float fixedDisplayWidthMm = Experiment1CurvatureDoubleStaircaseDefaults.FixedVisualReferenceWidthMm;
    [SerializeField] private float kappaDisplay = Experiment1CurvatureDoubleStaircaseDefaults.PracticeKappa;
    [SerializeField] private float comparisonScaleBarMm = 30.0f;
    [SerializeField] private bool visible;
    [SerializeField] private bool drawFromOwnOnGUI;

    [Header("Drawing")]
    [SerializeField, Range(0.2f, 0.85f)] private float baselineYNormalized = 0.57f;
    [SerializeField] private Vector2 centerOffsetPx = new Vector2(0.0f, 18.0f);
    [SerializeField] private int sampleCount = 192;
    [SerializeField] private float lineThicknessPx = 8.0f;
    [SerializeField] private float scaleBarAboveArcPx = 38.0f;
    [SerializeField] private Color arcColor = new Color(1.0f, 0.6352941f, 0.6352941f, 1.0f);
    [SerializeField] private Color scaleBarColor = new Color(0.04f, 0.04f, 0.04f, 0.95f);

    private readonly List<Vector2> _arcPoints = new List<Vector2>(256);

    public bool Visible => visible;
    public float KappaDisplay => kappaDisplay;
    public float RDisplayMm => RadiusMmFromKappa(kappaDisplay);
    public float ComparisonScaleBarMm => comparisonScaleBarMm;
    public string DebugSummary => string.Format(
        CultureInfo.InvariantCulture,
        "reference: kappa={0:F6} 1/mm R={1:F2}mm scaleBar={2:0.#}mm",
        kappaDisplay,
        RDisplayMm,
        comparisonScaleBarMm);

    private void OnValidate()
    {
        if (displayCalibration == null)
        {
            displayCalibration = new Experiment1DisplayMmCalibrationHelper();
        }

        displayCalibration.Validate();
        fixedDisplayWidthMm = Mathf.Max(0.001f, fixedDisplayWidthMm);
        kappaDisplay = Experiment1CurvatureDoubleStaircaseTrack.ClampKappa(kappaDisplay);
        comparisonScaleBarMm = Mathf.Max(0.001f, comparisonScaleBarMm);
        sampleCount = Mathf.Max(16, sampleCount);
        lineThicknessPx = Mathf.Max(1.0f, lineThicknessPx);
        scaleBarAboveArcPx = Mathf.Max(4.0f, scaleBarAboveArcPx);
    }

    public void Show(float nextKappaDisplay, float nextComparisonScaleBarMm)
    {
        kappaDisplay = Experiment1CurvatureDoubleStaircaseTrack.ClampKappa(nextKappaDisplay);
        comparisonScaleBarMm = Mathf.Max(0.001f, nextComparisonScaleBarMm);
        visible = true;
    }

    public void Hide()
    {
        visible = false;
    }

    private void OnGUI()
    {
        if (drawFromOwnOnGUI)
        {
            DrawNow();
        }
    }

    public void DrawNow()
    {
        if (!visible)
        {
            return;
        }

        var pxPerMm = displayCalibration.PxPerMm;
        var center = new Vector2(
            Screen.width * 0.5f + centerOffsetPx.x,
            Screen.height * baselineYNormalized + centerOffsetPx.y);
        var radiusMm = RadiusMmFromKappa(kappaDisplay);
        var displayWidthMm = ResolveDrawableDisplayWidthMm(radiusMm);
        var arcHeightMm = BuildArcPoints(center, pxPerMm, radiusMm, displayWidthMm);

        Experiment1TuningGuiDraw.Polyline(_arcPoints, arcColor, lineThicknessPx);
        DrawComparisonScaleBar(center, pxPerMm, arcHeightMm);
    }

    private float BuildArcPoints(Vector2 center, float pxPerMm, float radiusMm, float displayWidthMm)
    {
        _arcPoints.Clear();

        var samples = Mathf.Max(16, sampleCount);
        var safeRadiusMm = Mathf.Max(0.001f, radiusMm);
        var halfWidthMm = Mathf.Min(displayWidthMm * 0.5f, safeRadiusMm);
        var edgeRoot = Mathf.Sqrt(Mathf.Max(0.0f, safeRadiusMm * safeRadiusMm - halfWidthMm * halfWidthMm));

        for (var i = 0; i < samples; i++)
        {
            var t = samples <= 1 ? 0.5f : i / (float)(samples - 1);
            var xMm = Mathf.Lerp(-halfWidthMm, halfWidthMm, t);
            var root = Mathf.Sqrt(Mathf.Max(0.0f, safeRadiusMm * safeRadiusMm - xMm * xMm));
            var yMm = root - edgeRoot;
            _arcPoints.Add(new Vector2(
                center.x + xMm * pxPerMm,
                center.y - yMm * pxPerMm));
        }

        return safeRadiusMm - edgeRoot;
    }

    private void DrawComparisonScaleBar(Vector2 center, float pxPerMm, float arcHeightMm)
    {
        var y = Mathf.Max(14.0f, center.y - arcHeightMm * pxPerMm - scaleBarAboveArcPx);
        var widthPx = comparisonScaleBarMm * pxPerMm;
        var leftX = center.x - widthPx * 0.5f;
        var rightX = center.x + widthPx * 0.5f;
        Experiment1TuningGuiDraw.Line(new Vector2(leftX, y), new Vector2(rightX, y), scaleBarColor, 3.0f);
        DrawTick(leftX, y, 20.0f, scaleBarColor, 2.0f);
        DrawTick(rightX, y, 20.0f, scaleBarColor, 2.0f);
    }

    private void DrawTick(float x, float y, float heightPx, Color color, float thicknessPx)
    {
        Experiment1TuningGuiDraw.Line(
            new Vector2(x, y - heightPx * 0.5f),
            new Vector2(x, y + heightPx * 0.5f),
            color,
            thicknessPx);
    }

    private float ResolveDrawableDisplayWidthMm(float radiusMm)
    {
        var safeRadiusMm = Mathf.Max(0.001f, radiusMm);
        var fixedWidth = Mathf.Max(0.001f, fixedDisplayWidthMm);
        return safeRadiusMm < fixedWidth * 0.5f ? safeRadiusMm * 2.0f : fixedWidth;
    }

    private static float RadiusMmFromKappa(float kappa)
    {
        return 1.0f / Mathf.Max(0.000001f, kappa);
    }
}
