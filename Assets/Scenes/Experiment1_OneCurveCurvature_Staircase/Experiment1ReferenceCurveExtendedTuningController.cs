using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

public class Experiment1ReferenceCurveExtendedTuningController : MonoBehaviour
{
    private struct WidthRange
    {
        public float VisualReferenceWidthMm;
        public float RMinMm;
        public float RSemicircleMm;
        public float RMaxMm;
        public float Ratio => RMinMm > 0.000001f ? RMaxMm / RMinMm : 0.0f;
    }

    [Header("Display Calibration")]
    [SerializeField] private Experiment1DisplayMmCalibrationHelper displayCalibration = new Experiment1DisplayMmCalibrationHelper();

    [Header("Current W-dependent Radius Range")]
    [SerializeField] private float rDisplayMinExtendedMm = 2.5f;
    [SerializeField] private float rDisplaySemicircleMm = 5.0f;
    [SerializeField] private float rDisplayMaxMm = 100.0f;
    [SerializeField] private float currentRDisplayMm = 2.5f;

    [Header("Visual Reference Width")]
    [SerializeField] private float visualReferenceWidthMm = 10.0f;
    [SerializeField] private KeyCode width10Key = KeyCode.Q;
    [SerializeField] private KeyCode width30Key = KeyCode.W;
    [SerializeField] private KeyCode width50Key = KeyCode.E;

    [Header("Adjustment")]
    [SerializeField] private KeyCode increaseCurvatureKey = KeyCode.UpArrow;
    [SerializeField] private KeyCode decreaseCurvatureKey = KeyCode.DownArrow;
    [SerializeField] private float currentStepX = 0.015f;
    [SerializeField] private float stepZValueX = 0.20f;
    [SerializeField] private float stepXValueX = 0.05f;
    [SerializeField] private float stepCValueX = 0.015f;
    [SerializeField] private KeyCode step020Key = KeyCode.Z;
    [SerializeField] private KeyCode step005Key = KeyCode.X;
    [SerializeField] private KeyCode step0015Key = KeyCode.C;
    [SerializeField] private float keyRepeatDelaySec = 0.35f;
    [SerializeField] private float keyRepeatIntervalSec = 0.06f;

    [Header("Drawing")]
    [SerializeField, Range(0.2f, 0.9f)] private float arcBaselineYNormalized = 0.58f;
    [SerializeField] private Vector2 arcCenterOffsetPx = new Vector2(0.0f, 20.0f);
    [SerializeField] private int sampleCount = 512;
    [SerializeField] private float lineThicknessPx = 7.0f;
    [SerializeField] private int debugFontSize = 14;
    [SerializeField] private float debugPanelWidthPx = 620.0f;
    [SerializeField] private float instructionPanelWidthPx = 680.0f;

    [Header("Colors")]
    [SerializeField] private Color backgroundColor = Color.white;
    [SerializeField] private Color arcColor = new Color(1.0f, 0.6352941f, 0.6352941f, 1.0f);
    [SerializeField] private Color widthMarkerColor = new Color(0.05f, 0.05f, 0.05f, 0.75f);
    [SerializeField] private Color calibrationColor = new Color(0.35f, 0.35f, 0.35f, 1.0f);
    [SerializeField] private Color panelBackgroundColor = new Color(1.0f, 1.0f, 1.0f, 0.9f);
    [SerializeField] private Color textColor = new Color(0.04f, 0.04f, 0.04f, 1.0f);

    private readonly List<Vector2> _arcPoints = new List<Vector2>(160);
    private float _nextIncreaseRepeatRealtime;
    private float _nextDecreaseRepeatRealtime;
    private string _lastAction = "initial";

    private void OnValidate()
    {
        if (displayCalibration == null)
        {
            displayCalibration = new Experiment1DisplayMmCalibrationHelper();
        }

        displayCalibration.Validate();
        var range = ResolveCurrentWidthRange();
        ApplyRangeCache(range);
        currentRDisplayMm = Mathf.Clamp(currentRDisplayMm, range.RMinMm, range.RMaxMm);
        stepZValueX = Mathf.Clamp(stepZValueX, 0.0001f, 1.0f);
        stepXValueX = Mathf.Clamp(stepXValueX, 0.0001f, 1.0f);
        stepCValueX = Mathf.Clamp(stepCValueX, 0.0001f, 1.0f);
        currentStepX = Mathf.Clamp(currentStepX, 0.0001f, 1.0f);
        keyRepeatDelaySec = Mathf.Max(0.0f, keyRepeatDelaySec);
        keyRepeatIntervalSec = Mathf.Max(0.01f, keyRepeatIntervalSec);
        sampleCount = Mathf.Max(64, sampleCount);
        lineThicknessPx = Mathf.Max(1.0f, lineThicknessPx);
        debugFontSize = Mathf.Max(10, debugFontSize);
        debugPanelWidthPx = Mathf.Max(280.0f, debugPanelWidthPx);
        instructionPanelWidthPx = Mathf.Max(440.0f, instructionPanelWidthPx);
    }

    private WidthRange ResolveCurrentWidthRange()
    {
        return ResolveWidthRange(visualReferenceWidthMm);
    }

    private static WidthRange ResolveWidthRange(float requestedWidthMm)
    {
        var canonicalWidth = CanonicalizeReferenceWidth(requestedWidthMm);
        var rMax = canonicalWidth <= 10.0f
            ? 100.0f
            : canonicalWidth <= 30.0f
                ? 750.0f
                : 2000.0f;

        return new WidthRange
        {
            VisualReferenceWidthMm = canonicalWidth,
            RMinMm = canonicalWidth * 0.25f,
            RSemicircleMm = canonicalWidth * 0.5f,
            RMaxMm = rMax
        };
    }

    private static float CanonicalizeReferenceWidth(float requestedWidthMm)
    {
        if (requestedWidthMm < 20.0f)
        {
            return 10.0f;
        }

        return requestedWidthMm < 40.0f ? 30.0f : 50.0f;
    }

    private void ApplyRangeCache(WidthRange range)
    {
        visualReferenceWidthMm = range.VisualReferenceWidthMm;
        rDisplayMinExtendedMm = range.RMinMm;
        rDisplaySemicircleMm = range.RSemicircleMm;
        rDisplayMaxMm = range.RMaxMm;
    }

    private void Update()
    {
        ClampCurrentRadius();
        HandleVisualWidthKeys();
        HandleStepSelectionKeys();
        HandleAdjustmentKey(increaseCurvatureKey, true, ref _nextIncreaseRepeatRealtime);
        HandleAdjustmentKey(decreaseCurvatureKey, false, ref _nextDecreaseRepeatRealtime);
        HandleRepresentativeJumpKeys();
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
        DrawScaleMarkers(mapping, baselineCenter, pxPerMm);
        DrawPanels(mapping);
    }

    private void HandleAdjustmentKey(KeyCode keyCode, bool increaseCurvature, ref float nextRepeatRealtime)
    {
        var now = Time.realtimeSinceStartup;

        if (Input.GetKeyDown(keyCode))
        {
            AdjustByX(increaseCurvature, false);
            nextRepeatRealtime = now + keyRepeatDelaySec;
            return;
        }

        if (Input.GetKey(keyCode) && now >= nextRepeatRealtime)
        {
            AdjustByX(increaseCurvature, true);
            nextRepeatRealtime = now + keyRepeatIntervalSec;
        }

        if (Input.GetKeyUp(keyCode))
        {
            nextRepeatRealtime = 0.0f;
        }
    }

    private void AdjustByX(bool increaseCurvature, bool isHoldStep)
    {
        var mapping = GetCurrentMapping();
        var range = ResolveCurrentWidthRange();
        var step = currentStepX;
        var nextX = mapping.X + (increaseCurvature ? -step : step);
        currentRDisplayMm = Experiment1ExtendedReferenceCurveMapper.RDisplayMmFromX(
            nextX,
            range.RMinMm,
            range.RMaxMm);
        _lastAction = (increaseCurvature ? "increase curvature" : "decrease curvature")
            + (isHoldStep ? " hold" : " single")
            + " stepX="
            + Format(step, 4);
    }

    private void HandleVisualWidthKeys()
    {
        if (Input.GetKeyDown(width10Key))
        {
            SetVisualReferenceWidth(10.0f, "Q");
        }
        else if (Input.GetKeyDown(width30Key))
        {
            SetVisualReferenceWidth(30.0f, "W");
        }
        else if (Input.GetKeyDown(width50Key))
        {
            SetVisualReferenceWidth(50.0f, "E");
        }
    }

    private void SetVisualReferenceWidth(float widthMm, string keyLabel)
    {
        var currentX = GetCurrentMapping().X;
        var range = ResolveWidthRange(widthMm);
        ApplyRangeCache(range);
        currentRDisplayMm = Experiment1ExtendedReferenceCurveMapper.RDisplayMmFromX(
            currentX,
            range.RMinMm,
            range.RMaxMm);
        _lastAction = "width key " + keyLabel
            + ": W=" + Format(range.VisualReferenceWidthMm)
            + " mm, kept x=" + Format(currentX, 6)
            + ", recalculated R=" + Format(currentRDisplayMm);
    }

    private void HandleStepSelectionKeys()
    {
        if (Input.GetKeyDown(step020Key))
        {
            SetStepX(stepZValueX, "Z");
        }
        else if (Input.GetKeyDown(step005Key))
        {
            SetStepX(stepXValueX, "X");
        }
        else if (Input.GetKeyDown(step0015Key))
        {
            SetStepX(stepCValueX, "C");
        }
    }

    private void SetStepX(float stepX, string keyLabel)
    {
        currentStepX = Mathf.Clamp(stepX, 0.0001f, 1.0f);
        _lastAction = "step key " + keyLabel + ": stepX=" + Format(currentStepX, 4);
    }

    private void HandleRepresentativeJumpKeys()
    {
        var range = ResolveCurrentWidthRange();
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
        {
            SetRepresentativeRadius(range.RMinMm, "1");
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
        {
            SetRepresentativeRadius(range.RSemicircleMm, "2");
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
        {
            SetRepresentativeRadius(2.0f * range.RSemicircleMm, "3");
        }
        else if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4))
        {
            SetRepresentativeRadius(5.0f * range.RSemicircleMm, "4");
        }
        else if (Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.Keypad5))
        {
            SetRepresentativeRadius(10.0f * range.RSemicircleMm, "5");
        }
        else if (Input.GetKeyDown(KeyCode.Alpha6) || Input.GetKeyDown(KeyCode.Keypad6))
        {
            SetRepresentativeRadius(50.0f, "6");
        }
        else if (Input.GetKeyDown(KeyCode.Alpha7) || Input.GetKeyDown(KeyCode.Keypad7))
        {
            SetRepresentativeRadius(1000.0f, "7");
        }
        else if (Input.GetKeyDown(KeyCode.Alpha8) || Input.GetKeyDown(KeyCode.Keypad8))
        {
            SetRepresentativeRadius(range.RMaxMm, "8");
        }
    }

    private void SetRepresentativeRadius(float rDisplayMm, string keyLabel)
    {
        var range = ResolveCurrentWidthRange();
        currentRDisplayMm = Mathf.Clamp(rDisplayMm, range.RMinMm, range.RMaxMm);
        var clampedText = Mathf.Abs(currentRDisplayMm - rDisplayMm) > 0.0001f
            ? " (clamped from " + Format(rDisplayMm) + ")"
            : string.Empty;
        _lastAction = "jump key " + keyLabel + ": R=" + Format(currentRDisplayMm) + " mm" + clampedText;
    }

    private void DrawReferenceArc(
        Experiment1ExtendedReferenceCurveMapping mapping,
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
        Experiment1ExtendedReferenceCurveMapping mapping,
        Vector2 baselineCenter,
        float pxPerMm)
    {
        _arcPoints.Clear();

        var samples = Mathf.Max(64, sampleCount);
        var rMm = Mathf.Max(0.001f, mapping.RDisplayMm);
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

    private void DrawScaleMarkers(
        Experiment1ExtendedReferenceCurveMapping mapping,
        Vector2 baselineCenter,
        float pxPerMm)
    {
        DrawMmLine(
            baselineCenter.x,
            baselineCenter.y + 34.0f,
            mapping.DisplayWidthMm,
            "display width",
            pxPerMm,
            widthMarkerColor);
        DrawMmLine(
            baselineCenter.x,
            baselineCenter.y + 72.0f,
            mapping.VisualReferenceWidthMm,
            "visualReferenceWidthMm",
            pxPerMm,
            widthMarkerColor);
        DrawMmLineFromCenter(
            baselineCenter.x,
            baselineCenter.y + 110.0f,
            mapping.RSemicircleMm,
            "R_semicircle",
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

    private void DrawPanels(Experiment1ExtendedReferenceCurveMapping mapping)
    {
        var debugRect = new Rect(16.0f, 16.0f, debugPanelWidthPx, 650.0f);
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

    private string BuildDebugText(Experiment1ExtendedReferenceCurveMapping mapping)
    {
        var builder = new StringBuilder(1536);
        var range = ResolveCurrentWidthRange();
        var xAfterDecreaseX = Mathf.Clamp01(mapping.X - currentStepX);
        var xAfterIncreaseX = Mathf.Clamp01(mapping.X + currentStepX);
        var rAfterDecreaseX = Experiment1ExtendedReferenceCurveMapper.RDisplayMmFromX(
            xAfterDecreaseX,
            range.RMinMm,
            range.RMaxMm);
        var rAfterIncreaseX = Experiment1ExtendedReferenceCurveMapper.RDisplayMmFromX(
            xAfterIncreaseX,
            range.RMinMm,
            range.RMaxMm);
        var deltaRDecreaseX = rAfterDecreaseX - mapping.RDisplayMm;
        var deltaRIncreaseX = rAfterIncreaseX - mapping.RDisplayMm;
        var ratioDecreaseX = mapping.RDisplayMm > 0.000001f ? rAfterDecreaseX / mapping.RDisplayMm : 0.0f;
        var ratioIncreaseX = mapping.RDisplayMm > 0.000001f ? rAfterIncreaseX / mapping.RDisplayMm : 0.0f;

        builder.AppendLine("Reference Curve Extended Tuning");
        builder.AppendLine();
        builder.AppendLine("Current W");
        builder.AppendLine("  visualReferenceWidthMm: " + Format(range.VisualReferenceWidthMm));
        builder.AppendLine("R range for current W");
        builder.AppendLine("  R_min(W): " + Format(range.RMinMm));
        builder.AppendLine("  R_semicircle(W): " + Format(range.RSemicircleMm));
        builder.AppendLine("  R_max(W): " + Format(range.RMaxMm));
        builder.AppendLine("  R_max / R_min: " + Format(range.Ratio, 6));
        builder.AppendLine("Mapping");
        builder.AppendLine("  x = log(R/R_min(W)) / log(R_max(W)/R_min(W))");
        builder.AppendLine("  W switch behavior: keep current x, recalculate R");
        builder.AppendLine();
        builder.AppendLine("Current");
        builder.AppendLine("  x: " + Format(mapping.X, 6));
        builder.AppendLine("  R_display: " + Format(mapping.RDisplayMm));
        builder.AppendLine("  displayMode: " + mapping.DisplayMode);
        builder.AppendLine("  displayWidthMm: " + Format(mapping.DisplayWidthMm));
        builder.AppendLine("  matchedVisualCurvature = 1/R: " + Format(mapping.MatchedVisualCurvature, 6));
        builder.AppendLine();
        builder.AppendLine("Step schedule");
        builder.AppendLine("  Z = " + Format(stepZValueX, 4));
        builder.AppendLine("  X = " + Format(stepXValueX, 4));
        builder.AppendLine("  C = " + Format(stepCValueX, 4));
        builder.AppendLine("  currentStepX: " + Format(currentStepX, 4));
        builder.AppendLine("After one Up / more curved");
        builder.AppendLine("  x - step: " + Format(xAfterDecreaseX, 6));
        builder.AppendLine("  R: " + Format(rAfterDecreaseX));
        builder.AppendLine("  deltaR: " + Format(deltaRDecreaseX));
        builder.AppendLine("  ratio: " + Format(ratioDecreaseX, 6));
        builder.AppendLine("After one Down / flatter");
        builder.AppendLine("  x + step: " + Format(xAfterIncreaseX, 6));
        builder.AppendLine("  R: " + Format(rAfterIncreaseX));
        builder.AppendLine("  deltaR: " + Format(deltaRIncreaseX));
        builder.AppendLine("  ratio: " + Format(ratioIncreaseX, 6));
        builder.AppendLine();
        builder.AppendLine("R ratio by W for currentStepX");
        AppendWidthStepRatio(builder, 10.0f);
        AppendWidthStepRatio(builder, 30.0f);
        AppendWidthStepRatio(builder, 50.0f);
        builder.AppendLine("Representative keys for current W");
        builder.AppendLine("  1=R_min, 2=R_semicircle, 3=2*R_semicircle");
        builder.AppendLine("  4=5*R_semicircle, 5=10*R_semicircle");
        builder.AppendLine("  6=50mm, 7=1000mm clamped, 8=R_max");
        builder.AppendLine();
        builder.AppendLine("calibrationBarPx: " + Format(displayCalibration.CalibrationBarPx));
        builder.AppendLine("calibrationBarMeasuredMm: " + Format(displayCalibration.CalibrationBarMeasuredMm));
        builder.AppendLine("screenMmPerPx: " + Format(displayCalibration.ScreenMmPerPx, 6));
        builder.AppendLine("pxPerMm: " + Format(displayCalibration.PxPerMm, 6));
        builder.AppendLine();
        builder.AppendLine("lastAction: " + _lastAction);

        return builder.ToString();
    }

    private void AppendWidthStepRatio(StringBuilder builder, float widthMm)
    {
        var range = ResolveWidthRange(widthMm);
        var downRatio = Mathf.Pow(range.Ratio, currentStepX);
        var upRatio = downRatio > 0.000001f ? 1.0f / downRatio : 0.0f;
        builder.AppendLine("  W=" + Format(range.VisualReferenceWidthMm)
            + ": Rmax/Rmin=" + Format(range.Ratio, 6)
            + ", Up ratio=" + Format(upRatio, 6)
            + ", Down ratio=" + Format(downRatio, 6));
    }

    private string BuildInstructionText()
    {
        return "Width keys: Q=10mm, W=30mm, E=50mm\n"
            + "Step keys: Z=" + Format(stepZValueX, 4) + ", X=" + Format(stepXValueX, 4) + ", C=" + Format(stepCValueX, 4) + "\n"
            + "Up: increase curvature / x -= currentStepX\n"
            + "Down: decrease curvature / x += currentStepX\n"
            + "Jump keys: 1=Rmin, 2=Rsemi, 3=2*Rsemi, 4=5*Rsemi, 5=10*Rsemi, 6=50mm, 7=1000mm clamped, 8=Rmax\n"
            + "Inspector: edit stepZValueX / stepXValueX / stepCValueX.";
    }

    private Experiment1ExtendedReferenceCurveMapping GetCurrentMapping()
    {
        ClampCurrentRadius();
        var range = ResolveCurrentWidthRange();
        return Experiment1ExtendedReferenceCurveMapper.Map(
            currentRDisplayMm,
            range.RMinMm,
            range.VisualReferenceWidthMm,
            range.RMaxMm);
    }

    private void ClampCurrentRadius()
    {
        var range = ResolveCurrentWidthRange();
        ApplyRangeCache(range);
        stepZValueX = Mathf.Clamp(stepZValueX, 0.0001f, 1.0f);
        stepXValueX = Mathf.Clamp(stepXValueX, 0.0001f, 1.0f);
        stepCValueX = Mathf.Clamp(stepCValueX, 0.0001f, 1.0f);
        currentStepX = Mathf.Clamp(currentStepX, 0.0001f, 1.0f);
        currentRDisplayMm = Mathf.Clamp(currentRDisplayMm, range.RMinMm, range.RMaxMm);
    }

    private void DrawTick(float x, float y, float heightPx, Color color, float thicknessPx)
    {
        Experiment1TuningGuiDraw.Line(
            new Vector2(x, y - heightPx * 0.5f),
            new Vector2(x, y + heightPx * 0.5f),
            color,
            thicknessPx);
    }

    private void DrawMmLine(float centerX, float y, float widthMm, string label, float pxPerMm, Color color)
    {
        var widthPx = widthMm * pxPerMm;
        var leftX = centerX - widthPx * 0.5f;
        var rightX = centerX + widthPx * 0.5f;
        Experiment1TuningGuiDraw.Line(new Vector2(leftX, y), new Vector2(rightX, y), color, 3.0f);
        DrawTick(leftX, y, 18.0f, color, 2.0f);
        DrawTick(rightX, y, 18.0f, color, 2.0f);
        DrawSmallLabel(new Vector2(rightX + 10.0f, y - 11.0f), label + " (" + Format(widthMm) + " mm)");
    }

    private void DrawMmLineFromCenter(float centerX, float y, float widthMm, string label, float pxPerMm, Color color)
    {
        var widthPx = widthMm * pxPerMm;
        var rightX = centerX + widthPx;
        Experiment1TuningGuiDraw.Line(new Vector2(centerX, y), new Vector2(rightX, y), color, 3.0f);
        DrawTick(centerX, y, 18.0f, color, 2.0f);
        DrawTick(rightX, y, 18.0f, color, 2.0f);
        DrawSmallLabel(new Vector2(rightX + 10.0f, y - 11.0f), label + " (" + Format(widthMm) + " mm)");
    }

    private void DrawSmallLabel(Vector2 position, string text)
    {
        var style = Experiment1TuningGuiDraw.MakeLabelStyle(Mathf.Max(10, debugFontSize - 2), textColor);
        GUI.Label(new Rect(position.x, position.y, 280.0f, 24.0f), text, style);
    }

    private static string Format(float value, int digits = 3)
    {
        return value.ToString("F" + digits, CultureInfo.InvariantCulture);
    }
}
