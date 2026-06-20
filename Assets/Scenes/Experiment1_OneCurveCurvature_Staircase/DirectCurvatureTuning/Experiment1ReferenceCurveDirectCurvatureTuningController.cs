using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

public class Experiment1ReferenceCurveDirectCurvatureTuningController : MonoBehaviour
{
    private readonly struct DirectCurveMapping
    {
        public DirectCurveMapping(
            float curvaturePerMm,
            float radiusMm,
            float fixedDisplayWidthMm,
            Experiment1ReferenceCurveDisplayMode displayMode,
            float displayWidthMm)
        {
            CurvaturePerMm = curvaturePerMm;
            RadiusMm = radiusMm;
            FixedDisplayWidthMm = fixedDisplayWidthMm;
            SemicircleRadiusMm = fixedDisplayWidthMm * 0.5f;
            DisplayMode = displayMode;
            DisplayWidthMm = displayWidthMm;
        }

        public float CurvaturePerMm { get; }
        public float RadiusMm { get; }
        public float FixedDisplayWidthMm { get; }
        public float SemicircleRadiusMm { get; }
        public Experiment1ReferenceCurveDisplayMode DisplayMode { get; }
        public float DisplayWidthMm { get; }
        public float DisplayHalfWidthMm => DisplayWidthMm * 0.5f;
    }

    [Header("Display Calibration")]
    [SerializeField] private Experiment1DisplayMmCalibrationHelper displayCalibration = new Experiment1DisplayMmCalibrationHelper();

    [Header("Direct Curvature Range")]
    [SerializeField] private float rDisplayMinMm = 2.5f;
    [SerializeField] private float rDisplayMaxMm = 1000.0f;
    [SerializeField] private float currentCurvaturePerMm = 0.06666667f;

    [Header("Display Width")]
    [SerializeField] private float fixedDisplayWidthMm = 30.0f;
    [SerializeField] private float comparisonScaleBarMm = 10.0f;
    [SerializeField] private float comparisonScaleBarAboveArcPx = 38.0f;

    [Header("Adjustment")]
    [SerializeField] private KeyCode increaseCurvatureKey = KeyCode.UpArrow;
    [SerializeField] private KeyCode decreaseCurvatureKey = KeyCode.DownArrow;
    [SerializeField] private float currentStepKPerMm = 0.04f;
    [SerializeField] private KeyCode step1Key = KeyCode.Z;
    [SerializeField] private float step1DeltaKPerMm = 0.04f;
    [SerializeField] private KeyCode step2Key = KeyCode.X;
    [SerializeField] private float step2DeltaKPerMm = 0.02f;
    [SerializeField] private KeyCode step3Key = KeyCode.C;
    [SerializeField] private float step3DeltaKPerMm = 0.01f;
    [SerializeField] private KeyCode step4Key = KeyCode.V;
    [SerializeField] private float step4DeltaKPerMm = 0.05f;
    [SerializeField] private KeyCode step5Key = KeyCode.B;
    [SerializeField] private float step5DeltaKPerMm = 0.0025f;
    [SerializeField] private float keyRepeatDelaySec = 0.35f;
    [SerializeField] private float keyRepeatIntervalSec = 0.06f;

    [Header("Drawing")]
    [SerializeField, Range(0.2f, 0.9f)] private float arcBaselineYNormalized = 0.58f;
    [SerializeField] private Vector2 arcCenterOffsetPx = new Vector2(0.0f, 20.0f);
    [SerializeField] private int sampleCount = 512;
    [SerializeField] private float lineThicknessPx = 7.0f;
    [SerializeField] private int debugFontSize = 14;
    [SerializeField] private float debugPanelWidthPx = 660.0f;
    [SerializeField] private float instructionPanelWidthPx = 740.0f;

    [Header("Colors")]
    [SerializeField] private Color backgroundColor = Color.white;
    [SerializeField] private Color arcColor = new Color(1.0f, 0.6352941f, 0.6352941f, 1.0f);
    [SerializeField] private Color widthMarkerColor = new Color(0.05f, 0.05f, 0.05f, 0.75f);
    [SerializeField] private Color scaleBarColor = new Color(0.0f, 0.22f, 0.65f, 0.95f);
    [SerializeField] private Color calibrationColor = new Color(0.35f, 0.35f, 0.35f, 1.0f);
    [SerializeField] private Color panelBackgroundColor = new Color(1.0f, 1.0f, 1.0f, 0.9f);
    [SerializeField] private Color textColor = new Color(0.04f, 0.04f, 0.04f, 1.0f);

    private readonly List<Vector2> _arcPoints = new List<Vector2>(160);
    private float _nextIncreaseRepeatRealtime;
    private float _nextDecreaseRepeatRealtime;
    private string _lastAction = "initial";

    private float MinCurvaturePerMm => 1.0f / Mathf.Max(0.001f, rDisplayMaxMm);
    private float MaxCurvaturePerMm => 1.0f / Mathf.Max(0.001f, rDisplayMinMm);

    private void OnValidate()
    {
        if (displayCalibration == null)
        {
            displayCalibration = new Experiment1DisplayMmCalibrationHelper();
        }

        displayCalibration.Validate();
        rDisplayMinMm = Mathf.Max(0.001f, rDisplayMinMm);
        rDisplayMaxMm = Mathf.Max(rDisplayMinMm, rDisplayMaxMm);
        fixedDisplayWidthMm = Mathf.Max(0.001f, fixedDisplayWidthMm);
        comparisonScaleBarMm = Mathf.Max(0.001f, comparisonScaleBarMm);
        comparisonScaleBarAboveArcPx = Mathf.Max(8.0f, comparisonScaleBarAboveArcPx);
        step1DeltaKPerMm = Mathf.Max(0.000001f, step1DeltaKPerMm);
        step2DeltaKPerMm = Mathf.Max(0.000001f, step2DeltaKPerMm);
        step3DeltaKPerMm = Mathf.Max(0.000001f, step3DeltaKPerMm);
        step4DeltaKPerMm = Mathf.Max(0.000001f, step4DeltaKPerMm);
        step5DeltaKPerMm = Mathf.Max(0.000001f, step5DeltaKPerMm);
        currentStepKPerMm = Mathf.Max(0.000001f, currentStepKPerMm);
        currentCurvaturePerMm = ClampCurvature(currentCurvaturePerMm);
        keyRepeatDelaySec = Mathf.Max(0.0f, keyRepeatDelaySec);
        keyRepeatIntervalSec = Mathf.Max(0.01f, keyRepeatIntervalSec);
        sampleCount = Mathf.Max(64, sampleCount);
        lineThicknessPx = Mathf.Max(1.0f, lineThicknessPx);
        debugFontSize = Mathf.Max(10, debugFontSize);
        debugPanelWidthPx = Mathf.Max(360.0f, debugPanelWidthPx);
        instructionPanelWidthPx = Mathf.Max(520.0f, instructionPanelWidthPx);
    }

    private void Update()
    {
        ClampCurrentCurvature();
        HandleStepSelectionKeys();
        HandleAdjustmentKey(increaseCurvatureKey, true, ref _nextIncreaseRepeatRealtime);
        HandleAdjustmentKey(decreaseCurvatureKey, false, ref _nextDecreaseRepeatRealtime);
    }

    private void OnGUI()
    {
        Experiment1TuningGuiDraw.Rect(new Rect(0.0f, 0.0f, Screen.width, Screen.height), backgroundColor);

        var mapping = GetCurrentMapping();
        var pxPerMm = displayCalibration.PxPerMm;
        var baselineCenter = new Vector2(
            Screen.width * 0.5f + arcCenterOffsetPx.x,
            Screen.height * arcBaselineYNormalized + arcCenterOffsetPx.y);

        DrawReferenceArc(mapping, baselineCenter, pxPerMm);
        DrawComparisonScaleBar(mapping, baselineCenter, pxPerMm);
        DrawScaleMarkers(mapping, baselineCenter, pxPerMm);
        DrawPanels(mapping);
    }

    private void HandleAdjustmentKey(KeyCode keyCode, bool increaseCurvature, ref float nextRepeatRealtime)
    {
        var now = Time.realtimeSinceStartup;

        if (Input.GetKeyDown(keyCode))
        {
            AdjustByCurvature(increaseCurvature, false);
            nextRepeatRealtime = now + keyRepeatDelaySec;
            return;
        }

        if (Input.GetKey(keyCode) && now >= nextRepeatRealtime)
        {
            AdjustByCurvature(increaseCurvature, true);
            nextRepeatRealtime = now + keyRepeatIntervalSec;
        }

        if (Input.GetKeyUp(keyCode))
        {
            nextRepeatRealtime = 0.0f;
        }
    }

    private void AdjustByCurvature(bool increaseCurvature, bool isHoldStep)
    {
        var step = Mathf.Max(0.000001f, currentStepKPerMm);
        var nextCurvature = currentCurvaturePerMm + (increaseCurvature ? step : -step);
        currentCurvaturePerMm = ClampCurvature(nextCurvature);
        _lastAction = (increaseCurvature ? "increase curvature" : "decrease curvature")
            + (isHoldStep ? " hold" : " single")
            + " deltaK="
            + Format(step, 6);
    }

    private void HandleStepSelectionKeys()
    {
        TrySelectStep(step1Key, step1DeltaKPerMm, "step1");
        TrySelectStep(step2Key, step2DeltaKPerMm, "step2");
        TrySelectStep(step3Key, step3DeltaKPerMm, "step3");
        TrySelectStep(step4Key, step4DeltaKPerMm, "step4");
        TrySelectStep(step5Key, step5DeltaKPerMm, "step5");
    }

    private void TrySelectStep(KeyCode keyCode, float stepKPerMm, string label)
    {
        if (!Input.GetKeyDown(keyCode))
        {
            return;
        }

        currentStepKPerMm = Mathf.Max(0.000001f, stepKPerMm);
        _lastAction = label + " key " + keyCode + ": deltaK=" + Format(currentStepKPerMm, 6);
    }

    private DirectCurveMapping GetCurrentMapping()
    {
        ClampCurrentCurvature();
        var radiusMm = RadiusMmFromCurvature(currentCurvaturePerMm);
        var semicircleRadiusMm = fixedDisplayWidthMm * 0.5f;
        var mode = radiusMm < semicircleRadiusMm
            ? Experiment1ReferenceCurveDisplayMode.SmallSemicircle
            : Experiment1ReferenceCurveDisplayMode.FixedWidthArc;
        var displayWidthMm = mode == Experiment1ReferenceCurveDisplayMode.SmallSemicircle
            ? radiusMm * 2.0f
            : fixedDisplayWidthMm;

        return new DirectCurveMapping(
            currentCurvaturePerMm,
            radiusMm,
            fixedDisplayWidthMm,
            mode,
            displayWidthMm);
    }

    private void ClampCurrentCurvature()
    {
        currentCurvaturePerMm = ClampCurvature(currentCurvaturePerMm);
        currentStepKPerMm = Mathf.Max(0.000001f, currentStepKPerMm);
    }

    private float ClampCurvature(float curvaturePerMm)
    {
        return Mathf.Clamp(curvaturePerMm, MinCurvaturePerMm, MaxCurvaturePerMm);
    }

    private static float RadiusMmFromCurvature(float curvaturePerMm)
    {
        return 1.0f / Mathf.Max(0.000001f, curvaturePerMm);
    }

    private void DrawReferenceArc(
        DirectCurveMapping mapping,
        Vector2 baselineCenter,
        float pxPerMm)
    {
        BuildArcPoints(mapping, baselineCenter, pxPerMm);
        Experiment1TuningGuiDraw.Polyline(_arcPoints, arcColor, lineThicknessPx);

        var left = new Vector2(baselineCenter.x - mapping.DisplayHalfWidthMm * pxPerMm, baselineCenter.y);
        var right = new Vector2(baselineCenter.x + mapping.DisplayHalfWidthMm * pxPerMm, baselineCenter.y);
        DrawTick(left.x, baselineCenter.y, 24.0f, widthMarkerColor, 2.0f);
        DrawTick(right.x, baselineCenter.y, 24.0f, widthMarkerColor, 2.0f);
        DrawTick(baselineCenter.x, baselineCenter.y, 42.0f, widthMarkerColor, 2.0f);
    }

    private void BuildArcPoints(
        DirectCurveMapping mapping,
        Vector2 baselineCenter,
        float pxPerMm)
    {
        _arcPoints.Clear();

        var samples = Mathf.Max(64, sampleCount);
        var rMm = Mathf.Max(0.001f, mapping.RadiusMm);
        var halfWidthMm = Mathf.Min(mapping.DisplayHalfWidthMm, rMm);
        var edgeRoot = Mathf.Sqrt(Mathf.Max(0.0f, rMm * rMm - halfWidthMm * halfWidthMm));

        for (var i = 0; i < samples; i++)
        {
            var t = samples <= 1 ? 0.5f : i / (float)(samples - 1);
            var xMm = Mathf.Lerp(-halfWidthMm, halfWidthMm, t);
            var root = Mathf.Sqrt(Mathf.Max(0.0f, rMm * rMm - xMm * xMm));
            var yMm = root - edgeRoot;
            _arcPoints.Add(new Vector2(
                baselineCenter.x + xMm * pxPerMm,
                baselineCenter.y - yMm * pxPerMm));
        }
    }

    private void DrawComparisonScaleBar(
        DirectCurveMapping mapping,
        Vector2 baselineCenter,
        float pxPerMm)
    {
        var arcTopY = baselineCenter.y - ArcHeightMm(mapping) * pxPerMm;
        var y = Mathf.Max(12.0f, arcTopY - comparisonScaleBarAboveArcPx);
        DrawMmLine(
            baselineCenter.x,
            y,
            comparisonScaleBarMm,
            "10 mm scale",
            pxPerMm,
            scaleBarColor,
            3.0f,
            22.0f,
            true);
    }

    private void DrawScaleMarkers(
        DirectCurveMapping mapping,
        Vector2 baselineCenter,
        float pxPerMm)
    {
        DrawMmLine(
            baselineCenter.x,
            baselineCenter.y + 34.0f,
            mapping.DisplayWidthMm,
            "current display width",
            pxPerMm,
            widthMarkerColor);
        DrawMmLine(
            baselineCenter.x,
            baselineCenter.y + 72.0f,
            fixedDisplayWidthMm,
            "fixed width target",
            pxPerMm,
            widthMarkerColor);
        DrawMmLineFromCenter(
            baselineCenter.x,
            baselineCenter.y + 110.0f,
            mapping.SemicircleRadiusMm,
            "R threshold",
            pxPerMm,
            calibrationColor);
        DrawMmLine(
            baselineCenter.x,
            baselineCenter.y + 148.0f,
            50.0f,
            "50 mm calibration line",
            pxPerMm,
            calibrationColor);
    }

    private float ArcHeightMm(DirectCurveMapping mapping)
    {
        var rMm = Mathf.Max(0.001f, mapping.RadiusMm);
        var halfWidthMm = Mathf.Min(mapping.DisplayHalfWidthMm, rMm);
        var edgeRoot = Mathf.Sqrt(Mathf.Max(0.0f, rMm * rMm - halfWidthMm * halfWidthMm));
        return rMm - edgeRoot;
    }

    private void DrawPanels(DirectCurveMapping mapping)
    {
        var debugRect = new Rect(16.0f, 16.0f, debugPanelWidthPx, 690.0f);
        Experiment1TuningGuiDraw.TextPanel(
            debugRect,
            BuildDebugText(mapping),
            debugFontSize,
            textColor,
            panelBackgroundColor);

        var instructionRect = new Rect(
            Mathf.Max(12.0f, Screen.width - instructionPanelWidthPx - 16.0f),
            16.0f,
            instructionPanelWidthPx,
            220.0f);
        Experiment1TuningGuiDraw.TextPanel(
            instructionRect,
            BuildInstructionText(),
            debugFontSize,
            textColor,
            panelBackgroundColor);
    }

    private string BuildDebugText(DirectCurveMapping mapping)
    {
        var builder = new StringBuilder(1536);
        var kAfterUp = ClampCurvature(mapping.CurvaturePerMm + currentStepKPerMm);
        var kAfterDown = ClampCurvature(mapping.CurvaturePerMm - currentStepKPerMm);
        var rAfterUp = RadiusMmFromCurvature(kAfterUp);
        var rAfterDown = RadiusMmFromCurvature(kAfterDown);
        var deltaRUp = rAfterUp - mapping.RadiusMm;
        var deltaRDown = rAfterDown - mapping.RadiusMm;
        var ratioUp = mapping.RadiusMm > 0.000001f ? rAfterUp / mapping.RadiusMm : 0.0f;
        var ratioDown = mapping.RadiusMm > 0.000001f ? rAfterDown / mapping.RadiusMm : 0.0f;

        builder.AppendLine("Reference Curve Direct Curvature Tuning");
        builder.AppendLine();
        builder.AppendLine("Range");
        builder.AppendLine("  R_min: " + Format(rDisplayMinMm) + " mm");
        builder.AppendLine("  R_max: " + Format(rDisplayMaxMm) + " mm");
        builder.AppendLine("  k_min = 1/R_max: " + Format(MinCurvaturePerMm, 6) + " 1/mm");
        builder.AppendLine("  k_max = 1/R_min: " + Format(MaxCurvaturePerMm, 6) + " 1/mm");
        builder.AppendLine("Mapping");
        builder.AppendLine("  k = 1 / R_display_mm");
        builder.AppendLine("  R_display_mm = 1 / k");
        builder.AppendLine("  no log-radius x is used");
        builder.AppendLine();
        builder.AppendLine("Current");
        builder.AppendLine("  k: " + Format(mapping.CurvaturePerMm, 6) + " 1/mm");
        builder.AppendLine("  R_display: " + Format(mapping.RadiusMm) + " mm");
        builder.AppendLine("  displayMode: " + mapping.DisplayMode);
        builder.AppendLine("  fixedDisplayWidthMm: " + Format(mapping.FixedDisplayWidthMm));
        builder.AppendLine("  displayWidthMm: " + Format(mapping.DisplayWidthMm));
        builder.AppendLine("  semicircle threshold R: " + Format(mapping.SemicircleRadiusMm) + " mm");
        builder.AppendLine("  comparisonScaleBarMm: " + Format(comparisonScaleBarMm) + " mm");
        builder.AppendLine();
        builder.AppendLine("Step schedule");
        AppendStepLine(builder, "step1", step1Key, step1DeltaKPerMm);
        AppendStepLine(builder, "step2", step2Key, step2DeltaKPerMm);
        AppendStepLine(builder, "step3", step3Key, step3DeltaKPerMm);
        AppendStepLine(builder, "step4", step4Key, step4DeltaKPerMm);
        AppendStepLine(builder, "step5", step5Key, step5DeltaKPerMm);
        builder.AppendLine("  currentDeltaK: " + Format(currentStepKPerMm, 6) + " 1/mm");
        builder.AppendLine("After one Up / more curved");
        builder.AppendLine("  k + deltaK: " + Format(kAfterUp, 6) + " 1/mm");
        builder.AppendLine("  R: " + Format(rAfterUp) + " mm");
        builder.AppendLine("  deltaR: " + Format(deltaRUp) + " mm");
        builder.AppendLine("  radius ratio: " + Format(ratioUp, 6));
        builder.AppendLine("After one Down / flatter");
        builder.AppendLine("  k - deltaK: " + Format(kAfterDown, 6) + " 1/mm");
        builder.AppendLine("  R: " + Format(rAfterDown) + " mm");
        builder.AppendLine("  deltaR: " + Format(deltaRDown) + " mm");
        builder.AppendLine("  radius ratio: " + Format(ratioDown, 6));
        builder.AppendLine();
        builder.AppendLine("calibrationBarPx: " + Format(displayCalibration.CalibrationBarPx));
        builder.AppendLine("calibrationBarMeasuredMm: " + Format(displayCalibration.CalibrationBarMeasuredMm));
        builder.AppendLine("screenMmPerPx: " + Format(displayCalibration.ScreenMmPerPx, 6));
        builder.AppendLine("pxPerMm: " + Format(displayCalibration.PxPerMm, 6));
        builder.AppendLine();
        builder.AppendLine("lastAction: " + _lastAction);

        return builder.ToString();
    }

    private void AppendStepLine(StringBuilder builder, string label, KeyCode keyCode, float stepKPerMm)
    {
        builder.AppendLine("  " + label + " " + keyCode + " = " + Format(stepKPerMm, 6) + " 1/mm");
    }

    private string BuildInstructionText()
    {
        return "Step keys: "
            + step1Key + "=" + Format(step1DeltaKPerMm, 6) + ", "
            + step2Key + "=" + Format(step2DeltaKPerMm, 6) + ", "
            + step3Key + "=" + Format(step3DeltaKPerMm, 6) + ", "
            + step4Key + "=" + Format(step4DeltaKPerMm, 6) + ", "
            + step5Key + "=" + Format(step5DeltaKPerMm, 6) + "\n"
            + "Up: increase curvature / k += currentDeltaK\n"
            + "Down: decrease curvature / k -= currentDeltaK\n"
            + "Display width target: " + Format(fixedDisplayWidthMm) + " mm; below R="
            + Format(fixedDisplayWidthMm * 0.5f) + " mm, draw the continuing semicircle\n"
            + "A centered " + Format(comparisonScaleBarMm) + " mm scale bar is drawn above the arc.";
    }

    private void DrawTick(float x, float y, float heightPx, Color color, float thicknessPx)
    {
        Experiment1TuningGuiDraw.Line(
            new Vector2(x, y - heightPx * 0.5f),
            new Vector2(x, y + heightPx * 0.5f),
            color,
            thicknessPx);
    }

    private void DrawMmLine(
        float centerX,
        float y,
        float widthMm,
        string label,
        float pxPerMm,
        Color color,
        float thicknessPx = 3.0f,
        float tickHeightPx = 18.0f,
        bool labelAbove = false)
    {
        var widthPx = widthMm * pxPerMm;
        var leftX = centerX - widthPx * 0.5f;
        var rightX = centerX + widthPx * 0.5f;
        Experiment1TuningGuiDraw.Line(new Vector2(leftX, y), new Vector2(rightX, y), color, thicknessPx);
        DrawTick(leftX, y, tickHeightPx, color, 2.0f);
        DrawTick(rightX, y, tickHeightPx, color, 2.0f);
        var labelY = labelAbove ? y - 30.0f : y - 11.0f;
        DrawSmallLabel(new Vector2(rightX + 10.0f, labelY), label + " (" + Format(widthMm) + " mm)", color);
    }

    private void DrawMmLineFromCenter(float centerX, float y, float widthMm, string label, float pxPerMm, Color color)
    {
        var widthPx = widthMm * pxPerMm;
        var rightX = centerX + widthPx;
        Experiment1TuningGuiDraw.Line(new Vector2(centerX, y), new Vector2(rightX, y), color, 3.0f);
        DrawTick(centerX, y, 18.0f, color, 2.0f);
        DrawTick(rightX, y, 18.0f, color, 2.0f);
        DrawSmallLabel(new Vector2(rightX + 10.0f, y - 11.0f), label + " (" + Format(widthMm) + " mm)", color);
    }

    private void DrawSmallLabel(Vector2 position, string text, Color color)
    {
        var style = Experiment1TuningGuiDraw.MakeLabelStyle(Mathf.Max(10, debugFontSize - 2), color);
        GUI.Label(new Rect(position.x, position.y, 300.0f, 28.0f), text, style);
    }

    private static string Format(float value, int digits = 3)
    {
        return value.ToString("F" + digits, CultureInfo.InvariantCulture);
    }
}
