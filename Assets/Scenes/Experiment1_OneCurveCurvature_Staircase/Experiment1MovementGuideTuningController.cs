using System.Globalization;
using System.Text;
using UnityEngine;

public class Experiment1MovementGuideTuningController : MonoBehaviour
{
    private enum MotionState
    {
        Waiting,
        Countdown,
        Moving,
        Stopped
    }

    private enum GuideMotionState
    {
        Idle,
        MovingRight,
        PauseAtRight,
        MovingLeft,
        PauseAtLeft,
        Complete
    }

    private struct FingerSample
    {
        public Vector3 MousePosition;
        public float RawNormalizedX;
        public float RawFingerXM;
        public float CalibratedFingerXM;
        public float FingerScreenX;
    }

    [Header("Display Calibration")]
    [SerializeField] private Experiment1DisplayMmCalibrationHelper displayCalibration = new Experiment1DisplayMmCalibrationHelper();

    [Header("Movement Guide")]
    [SerializeField] private float guideHalfRangeMm = 35.0f;
    [SerializeField] private float guideSpeedMmPerSec = 50.0f;
    [SerializeField] private float guideCircleRadiusMm = 4.0f;
    [SerializeField] private float countdownSec = 3.0f;
    [SerializeField] private float endpointPauseSec = 0.1f;
    [SerializeField] private bool showDebugInfo = true;
    [SerializeField] private bool showRangeMarkers = true;
    [SerializeField] private bool showCenterMarker = true;
    [SerializeField] private bool loopGuideMotion = true;
    [SerializeField] private int previewCycles = 3;
    [SerializeField] private bool showCountdownRing = true;

    [Header("Input Mapping")]
    [SerializeField] private float touchFrameWidthM = 0.3465f;
    [SerializeField] private float gapM = -0.006f;
    [SerializeField] private float fingerRadiusM = 0.0075f;
    [SerializeField] private bool showVirtualFinger = true;

    [Header("Keys")]
    [SerializeField] private KeyCode startKey = KeyCode.S;
    [SerializeField] private KeyCode keypadStartKey = KeyCode.Keypad0;

    [Header("Layout")]
    [SerializeField] private Rect drawAreaNormalized = new Rect(0.0f, 0.0f, 1.0f, 1.0f);
    [SerializeField] private bool drawBackground = true;
    [SerializeField] private bool drawAreaFrame = false;
    [SerializeField] private bool showInstructionPanel = true;
    [SerializeField, Range(0.1f, 0.9f)] private float guideCenterYNormalized = 0.52f;
    [SerializeField, Range(0.1f, 0.95f)] private float scaleBarYNormalized = 0.75f;
    [SerializeField] private float debugPanelWidthPx = 540.0f;
    [SerializeField] private float instructionPanelWidthPx = 620.0f;
    [SerializeField] private int debugFontSize = 18;
    [SerializeField] private int countdownFontSize = 96;

    [Header("Colors")]
    [SerializeField] private Color backgroundColor = Color.white;
    [SerializeField] private Color guideColor = new Color(1.0f, 0.05f, 0.05f, 1.0f);
    [SerializeField] private Color virtualFingerColor = new Color(233.0f / 255.0f, 203.0f / 255.0f, 135.0f / 255.0f, 1.0f);
    [SerializeField] private Color markerColor = new Color(0.15f, 0.15f, 0.15f, 1.0f);
    [SerializeField] private Color rangeColor = new Color(0.1f, 0.1f, 0.1f, 0.6f);
    [SerializeField] private Color calibrationColor = new Color(0.25f, 0.25f, 0.25f, 1.0f);
    [SerializeField] private Color panelBackgroundColor = new Color(1.0f, 1.0f, 1.0f, 0.9f);
    [SerializeField] private Color textColor = new Color(0.04f, 0.04f, 0.04f, 1.0f);

    private MotionState _motionState = MotionState.Waiting;
    private GuideMotionState _guideMotionState = GuideMotionState.Idle;
    private float _countdownRemainingSec;
    private float _movingElapsedSec;
    private float _guideTargetOffsetMm;
    private float _endpointPauseTimer;
    private int _completedPreviewCycles;
    private bool _visitedLeftEndpoint;

    private void OnValidate()
    {
        if (displayCalibration == null)
        {
            displayCalibration = new Experiment1DisplayMmCalibrationHelper();
        }

        displayCalibration.Validate();
        guideHalfRangeMm = Mathf.Max(0.0f, guideHalfRangeMm);
        guideSpeedMmPerSec = Mathf.Max(0.0f, guideSpeedMmPerSec);
        guideCircleRadiusMm = Mathf.Max(0.5f, guideCircleRadiusMm);
        countdownSec = Mathf.Max(0.0f, countdownSec);
        endpointPauseSec = Mathf.Max(0.0f, endpointPauseSec);
        previewCycles = Mathf.Max(1, previewCycles);
        touchFrameWidthM = Mathf.Max(0.001f, touchFrameWidthM);
        fingerRadiusM = Mathf.Max(0.001f, fingerRadiusM);
        debugPanelWidthPx = Mathf.Max(240.0f, debugPanelWidthPx);
        instructionPanelWidthPx = Mathf.Max(360.0f, instructionPanelWidthPx);
        debugFontSize = Mathf.Max(10, debugFontSize);
        countdownFontSize = Mathf.Max(24, countdownFontSize);
        drawAreaNormalized.x = Mathf.Clamp01(drawAreaNormalized.x);
        drawAreaNormalized.y = Mathf.Clamp01(drawAreaNormalized.y);
        drawAreaNormalized.width = Mathf.Clamp(drawAreaNormalized.width, 0.05f, 1.0f - drawAreaNormalized.x);
        drawAreaNormalized.height = Mathf.Clamp(drawAreaNormalized.height, 0.05f, 1.0f - drawAreaNormalized.y);
    }

    private void Update()
    {
        if (Input.GetKeyDown(startKey) || Input.GetKeyDown(keypadStartKey))
        {
            BeginCountdownOrMotion();
        }

        if (_motionState == MotionState.Countdown)
        {
            _countdownRemainingSec -= Time.deltaTime;
            if (_countdownRemainingSec <= 0.0f)
            {
                StartMotion();
            }
        }
        else if (_motionState == MotionState.Moving)
        {
            UpdateGuideMotion(Time.deltaTime);
        }
    }

    private void OnGUI()
    {
        var drawArea = GetDrawAreaPx();
        DrawBackground(drawArea);

        var pxPerMm = displayCalibration.PxPerMm;
        var origin = new Vector2(
            drawArea.x + drawArea.width * 0.5f,
            drawArea.y + drawArea.height * guideCenterYNormalized);
        var guideOffsetMm = GetGuideTargetOffsetMm();
        var guideX = origin.x + guideOffsetMm * pxPerMm;
        var fingerSample = SampleFinger(origin.x);

        DrawGuideScale(origin, pxPerMm, guideOffsetMm, guideX);
        DrawGuideAndFinger(origin, pxPerMm, guideX, fingerSample);
        DrawCalibrationBars(drawArea, origin, pxPerMm);
        DrawCountdown(drawArea);
        DrawPanels(drawArea, fingerSample, guideOffsetMm, guideX);
    }

    private void BeginCountdownOrMotion()
    {
        ResetGuideMotion();

        if (countdownSec <= 0.0001f)
        {
            StartMotion();
            return;
        }

        _motionState = MotionState.Countdown;
        _countdownRemainingSec = countdownSec;
    }

    private void StartMotion()
    {
        _motionState = MotionState.Moving;
        ResetGuideMotion();
        _guideMotionState = GuideMotionState.MovingRight;
        _countdownRemainingSec = 0.0f;
    }

    private void ResetGuideMotion()
    {
        _movingElapsedSec = 0.0f;
        _guideTargetOffsetMm = guideHalfRangeMm > 0.0001f ? -guideHalfRangeMm : 0.0f;
        _endpointPauseTimer = 0.0f;
        _completedPreviewCycles = 0;
        _visitedLeftEndpoint = false;
        _guideMotionState = GuideMotionState.Idle;
    }

    private void UpdateGuideMotion(float deltaTime)
    {
        _movingElapsedSec += Mathf.Max(0.0f, deltaTime);

        if (guideSpeedMmPerSec <= 0.0001f || guideHalfRangeMm <= 0.0001f)
        {
            _guideTargetOffsetMm = 0.0f;
            _guideMotionState = GuideMotionState.Complete;
            return;
        }

        switch (_guideMotionState)
        {
            case GuideMotionState.MovingRight:
                MoveGuideRight(deltaTime);
                break;
            case GuideMotionState.PauseAtRight:
                UpdateEndpointPause(deltaTime, GuideMotionState.MovingLeft);
                break;
            case GuideMotionState.MovingLeft:
                MoveGuideLeft(deltaTime);
                break;
            case GuideMotionState.PauseAtLeft:
                UpdateEndpointPause(deltaTime, GuideMotionState.MovingRight);
                break;
            case GuideMotionState.Idle:
                _guideMotionState = GuideMotionState.MovingRight;
                break;
        }
    }

    private void MoveGuideRight(float deltaTime)
    {
        _guideTargetOffsetMm += guideSpeedMmPerSec * Mathf.Max(0.0f, deltaTime);

        if (_guideTargetOffsetMm < guideHalfRangeMm)
        {
            return;
        }

        _guideTargetOffsetMm = guideHalfRangeMm;

        if (_visitedLeftEndpoint)
        {
            _completedPreviewCycles++;
            if (!loopGuideMotion && _completedPreviewCycles >= previewCycles)
            {
                _guideMotionState = GuideMotionState.Complete;
                _motionState = MotionState.Stopped;
                return;
            }
        }

        BeginEndpointPause(GuideMotionState.PauseAtRight);
    }

    private void MoveGuideLeft(float deltaTime)
    {
        _guideTargetOffsetMm -= guideSpeedMmPerSec * Mathf.Max(0.0f, deltaTime);

        if (_guideTargetOffsetMm > -guideHalfRangeMm)
        {
            return;
        }

        _guideTargetOffsetMm = -guideHalfRangeMm;
        _visitedLeftEndpoint = true;
        BeginEndpointPause(GuideMotionState.PauseAtLeft);
    }

    private void BeginEndpointPause(GuideMotionState pauseState)
    {
        _endpointPauseTimer = Mathf.Max(0.0f, endpointPauseSec);
        _guideMotionState = pauseState;

        if (_endpointPauseTimer <= 0.0001f)
        {
            _guideMotionState = pauseState == GuideMotionState.PauseAtRight
                ? GuideMotionState.MovingLeft
                : GuideMotionState.MovingRight;
        }
    }

    private void UpdateEndpointPause(float deltaTime, GuideMotionState nextState)
    {
        _endpointPauseTimer -= Mathf.Max(0.0f, deltaTime);

        if (_endpointPauseTimer <= 0.0f)
        {
            _endpointPauseTimer = 0.0f;
            _guideMotionState = nextState;
        }
    }

    private float GetGuideTargetOffsetMm()
    {
        if (_motionState != MotionState.Countdown && _motionState != MotionState.Moving && _motionState != MotionState.Stopped)
        {
            return 0.0f;
        }

        if (guideHalfRangeMm <= 0.0001f || guideSpeedMmPerSec <= 0.0001f)
        {
            return 0.0f;
        }

        return _guideTargetOffsetMm;
    }

    private FingerSample SampleFinger(float originX)
    {
        var screenWidth = Mathf.Max(1.0f, Screen.width);
        var mousePosition = Input.mousePosition;
        var rawNormalizedX = mousePosition.x / screenWidth;
        var rawFingerXM = (rawNormalizedX - 0.5f) * touchFrameWidthM;
        var calibratedFingerXM = rawFingerXM + gapM;

        return new FingerSample
        {
            MousePosition = mousePosition,
            RawNormalizedX = rawNormalizedX,
            RawFingerXM = rawFingerXM,
            CalibratedFingerXM = calibratedFingerXM,
            FingerScreenX = originX + displayCalibration.MToPx(calibratedFingerXM)
        };
    }

    private Rect GetDrawAreaPx()
    {
        var normalized = drawAreaNormalized;
        var x = Mathf.Clamp01(normalized.x) * Screen.width;
        var y = Mathf.Clamp01(normalized.y) * Screen.height;
        var width = Mathf.Clamp(normalized.width, 0.05f, 1.0f) * Screen.width;
        var height = Mathf.Clamp(normalized.height, 0.05f, 1.0f) * Screen.height;

        if (x + width > Screen.width)
        {
            width = Mathf.Max(1.0f, Screen.width - x);
        }

        if (y + height > Screen.height)
        {
            height = Mathf.Max(1.0f, Screen.height - y);
        }

        return new Rect(x, y, width, height);
    }

    private void DrawBackground(Rect drawArea)
    {
        if (drawBackground)
        {
            Experiment1TuningGuiDraw.Rect(drawArea, backgroundColor);
        }

        if (!drawAreaFrame)
        {
            return;
        }

        Experiment1TuningGuiDraw.Line(new Vector2(drawArea.xMin, drawArea.yMin), new Vector2(drawArea.xMax, drawArea.yMin), markerColor, 2.0f);
        Experiment1TuningGuiDraw.Line(new Vector2(drawArea.xMax, drawArea.yMin), new Vector2(drawArea.xMax, drawArea.yMax), markerColor, 2.0f);
        Experiment1TuningGuiDraw.Line(new Vector2(drawArea.xMax, drawArea.yMax), new Vector2(drawArea.xMin, drawArea.yMax), markerColor, 2.0f);
        Experiment1TuningGuiDraw.Line(new Vector2(drawArea.xMin, drawArea.yMax), new Vector2(drawArea.xMin, drawArea.yMin), markerColor, 2.0f);
    }

    private void DrawGuideScale(Vector2 origin, float pxPerMm, float guideOffsetMm, float guideX)
    {
        var halfRangePx = guideHalfRangeMm * pxPerMm;
        var guideRadiusPx = guideCircleRadiusMm * pxPerMm;

        if (showRangeMarkers)
        {
            var left = new Vector2(origin.x - halfRangePx, origin.y);
            var right = new Vector2(origin.x + halfRangePx, origin.y);
            Experiment1TuningGuiDraw.Line(left, right, rangeColor, 3.0f);
            DrawTick(left.x, origin.y, 40.0f, rangeColor, 3.0f);
            DrawTick(right.x, origin.y, 40.0f, rangeColor, 3.0f);
        }

        if (showCenterMarker)
        {
            DrawTick(origin.x, origin.y, 70.0f, markerColor, 2.0f);
        }

        if (showRangeMarkers)
        {
            var markerText = string.Format(
                CultureInfo.InvariantCulture,
                "guide target: {0:F1} mm",
                guideOffsetMm);
            DrawSmallLabel(new Vector2(guideX + 10.0f, origin.y - guideRadiusPx - 42.0f), markerText);
        }
    }

    private void DrawGuideAndFinger(Vector2 origin, float pxPerMm, float guideX, FingerSample fingerSample)
    {
        var guideRadiusPx = guideCircleRadiusMm * pxPerMm;
        if (showVirtualFinger)
        {
            var fingerRadiusPx = Mathf.Max(4.0f, fingerRadiusM * 1000.0f * pxPerMm);
            var fingerCenter = new Vector2(fingerSample.FingerScreenX, origin.y);
            Experiment1TuningGuiDraw.FilledCircle(fingerCenter, fingerRadiusPx, virtualFingerColor);
        }

        Experiment1TuningGuiDraw.FilledCircle(new Vector2(guideX, origin.y), guideRadiusPx, guideColor);
    }

    private void DrawCalibrationBars(Rect drawArea, Vector2 origin, float pxPerMm)
    {
        var y = drawArea.y + drawArea.height * scaleBarYNormalized;
        DrawMmLine(origin.x, y, 50.0f, "50 mm reference line", pxPerMm, calibrationColor);
        DrawMmLine(origin.x, y + 34.0f, guideHalfRangeMm * 2.0f, "guide range width", pxPerMm, rangeColor);
        DrawMmLine(origin.x, y + 68.0f, guideHalfRangeMm, "guideHalfRange", pxPerMm, rangeColor);
    }

    private void DrawCountdown(Rect drawArea)
    {
        if (_motionState != MotionState.Countdown)
        {
            return;
        }

        var center = new Vector2(drawArea.x + drawArea.width * 0.5f, drawArea.y + drawArea.height * 0.34f);
        var ringRadius = Mathf.Max(42.0f, countdownFontSize * 0.8f);
        var progress = countdownSec <= 0.0001f
            ? 1.0f
            : Mathf.Clamp01(1.0f - (_countdownRemainingSec / countdownSec));

        if (showCountdownRing)
        {
            Experiment1TuningGuiDraw.Circle(center, ringRadius, new Color(0.15f, 0.15f, 0.15f, 0.22f), 6.0f, 128);
            Experiment1TuningGuiDraw.Arc(center, ringRadius, -90.0f, -90.0f + 360.0f * progress, guideColor, 6.0f, 128);
        }

        var number = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(0.001f, _countdownRemainingSec)), 1, Mathf.CeilToInt(countdownSec));
        var style = Experiment1TuningGuiDraw.MakeLabelStyle(countdownFontSize, textColor, FontStyle.Bold);
        style.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(center.x - 120.0f, center.y - 70.0f, 240.0f, 140.0f), number.ToString(CultureInfo.InvariantCulture), style);
    }

    private void DrawPanels(Rect drawArea, FingerSample fingerSample, float guideOffsetMm, float guideX)
    {
        if (showInstructionPanel)
        {
            var instructionWidth = Mathf.Min(instructionPanelWidthPx, Mathf.Max(180.0f, drawArea.width - 24.0f));
            var instructionRect = new Rect(
                Mathf.Max(drawArea.x + 12.0f, drawArea.xMax - instructionWidth - 16.0f),
                drawArea.y + 16.0f,
                instructionWidth,
                120.0f);

            Experiment1TuningGuiDraw.TextPanel(
                instructionRect,
                BuildInstructionText(),
                debugFontSize,
                textColor,
                panelBackgroundColor);
        }

        if (!showDebugInfo)
        {
            return;
        }

        var debugWidth = Mathf.Min(debugPanelWidthPx, Mathf.Max(180.0f, drawArea.width - 24.0f));
        var debugHeight = Mathf.Min(410.0f, Mathf.Max(180.0f, drawArea.height - 32.0f));
        var debugRect = new Rect(drawArea.x + 16.0f, drawArea.y + 16.0f, debugWidth, debugHeight);
        Experiment1TuningGuiDraw.TextPanel(
            debugRect,
            BuildDebugText(fingerSample, guideOffsetMm, guideX),
            debugFontSize,
            textColor,
            panelBackgroundColor);
    }

    private string BuildInstructionText()
    {
        return "MovementGuideTuning\n"
            + "Press S or Keypad0 to start countdown.\n"
            + "After countdown, the red guide moves left-right with the calibrated mm scale.\n"
            + "Inspector: guideHalfRangeMm, guideSpeedMmPerSec, guideCircleRadiusMm, countdownSec, gapM.";
    }

    private string BuildDebugText(FingerSample fingerSample, float guideOffsetMm, float guideX)
    {
        var builder = new StringBuilder(1024);
        var fingerMm = fingerSample.CalibratedFingerXM * 1000.0f;
        var differenceMm = fingerMm - guideOffsetMm;

        builder.AppendLine("Movement Guide Tuning Debug");
        builder.AppendLine();
        builder.AppendLine("state: " + _motionState);
        builder.AppendLine("guideMotionState: " + _guideMotionState);
        builder.AppendLine("endpointPauseSec: " + Format(endpointPauseSec));
        builder.AppendLine("pauseTimer: " + Format(_endpointPauseTimer));
        builder.AppendLine("guideHalfRangeMm: " + Format(guideHalfRangeMm));
        builder.AppendLine("guideSpeedMmPerSec: " + Format(guideSpeedMmPerSec));
        builder.AppendLine("guideCircleRadiusMm: " + Format(guideCircleRadiusMm));
        builder.AppendLine("loopGuideMotion: " + loopGuideMotion);
        builder.AppendLine("previewCycles: " + previewCycles.ToString(CultureInfo.InvariantCulture));
        builder.AppendLine();
        builder.AppendLine("mousePosition: " + FormatVector(fingerSample.MousePosition));
        builder.AppendLine("rawNormalizedX: " + Format(fingerSample.RawNormalizedX, 6));
        builder.AppendLine("rawFingerX_M: " + Format(fingerSample.RawFingerXM, 6));
        builder.AppendLine("gapM: " + Format(gapM, 6));
        builder.AppendLine("calibratedFingerX_M: " + Format(fingerSample.CalibratedFingerXM, 6));
        builder.AppendLine("fingerScreenX: " + Format(fingerSample.FingerScreenX));
        builder.AppendLine("guideTargetX_Mm: " + Format(guideOffsetMm));
        builder.AppendLine("guideTargetScreenX: " + Format(guideX));
        builder.AppendLine("differenceMm = fingerX - guideTargetX: " + Format(differenceMm));
        builder.AppendLine();
        builder.AppendLine("calibrationBarPx: " + Format(displayCalibration.CalibrationBarPx));
        builder.AppendLine("calibrationBarMeasuredMm: " + Format(displayCalibration.CalibrationBarMeasuredMm));
        builder.AppendLine("screenMmPerPx: " + Format(displayCalibration.ScreenMmPerPx, 6));
        builder.AppendLine("pxPerMm: " + Format(displayCalibration.PxPerMm, 6));

        return builder.ToString();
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

    private void DrawSmallLabel(Vector2 position, string text)
    {
        var style = Experiment1TuningGuiDraw.MakeLabelStyle(Mathf.Max(10, debugFontSize - 2), textColor);
        GUI.Label(new Rect(position.x, position.y, 260.0f, 24.0f), text, style);
    }

    private static string Format(float value, int digits = 3)
    {
        return value.ToString("F" + digits, CultureInfo.InvariantCulture);
    }

    private static string FormatVector(Vector3 value)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            "({0:F1}, {1:F1}, {2:F1})",
            value.x,
            value.y,
            value.z);
    }
}
