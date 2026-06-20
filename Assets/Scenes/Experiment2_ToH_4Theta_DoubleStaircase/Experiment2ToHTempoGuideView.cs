using System.Globalization;
using UnityEngine;

[DefaultExecutionOrder(110)]
public sealed class Experiment2ToHTempoGuideView : MonoBehaviour
{
    private enum MotionState
    {
        MovingRight,
        PauseRight,
        MovingLeft,
        PauseLeft,
    }

    [Header("Display Calibration")]
    [SerializeField] private Experiment1DisplayMmCalibrationHelper displayCalibration = new Experiment1DisplayMmCalibrationHelper();

    [Header("Guide")]
    [SerializeField] private bool visible;
    [SerializeField] private bool drawFromOwnOnGUI;
    [SerializeField] private float halfRangeMm = Experiment2ToHDoubleStaircaseDefaults.TempoGuideHalfRangeMm;
    [SerializeField] private float speedMmPerSec = Experiment2ToHDoubleStaircaseDefaults.TempoGuideSpeedMmPerSec;
    [SerializeField] private float endpointPauseSec = Experiment2ToHDoubleStaircaseDefaults.TempoGuideEndpointPauseSec;
    [SerializeField] private float circleRadiusMm = 3.2f;
    [SerializeField] private Color guideColor = new Color(233.0f / 255.0f, 203.0f / 255.0f, 135.0f / 255.0f, 1.0f);

    private MotionState _state = MotionState.MovingRight;
    private float _offsetMm;
    private float _pauseTimerSec;

    public bool Visible => visible;
    public float HalfRangeMm => halfRangeMm;
    public float RangeMm => halfRangeMm * 2.0f;
    public float SpeedMmPerSec => speedMmPerSec;
    public float EndpointPauseSec => endpointPauseSec;
    public string DebugSummary => string.Format(
        CultureInfo.InvariantCulture,
        "tempoGuide: {0:0.#}mm/s range={1:0.#}mm pause={2:0.#}s",
        speedMmPerSec,
        RangeMm,
        endpointPauseSec);

    private void OnValidate()
    {
        if (displayCalibration == null)
        {
            displayCalibration = new Experiment1DisplayMmCalibrationHelper();
        }

        displayCalibration.Validate();
        halfRangeMm = Experiment2ToHDoubleStaircaseDefaults.TempoGuideHalfRangeMm;
        speedMmPerSec = Experiment2ToHDoubleStaircaseDefaults.TempoGuideSpeedMmPerSec;
        endpointPauseSec = Experiment2ToHDoubleStaircaseDefaults.TempoGuideEndpointPauseSec;
        circleRadiusMm = Mathf.Max(0.5f, circleRadiusMm);
    }

    private void Update()
    {
        if (!visible)
        {
            return;
        }

        UpdateMotion(Time.deltaTime);
    }

    public void Show()
    {
        halfRangeMm = Experiment2ToHDoubleStaircaseDefaults.TempoGuideHalfRangeMm;
        speedMmPerSec = Experiment2ToHDoubleStaircaseDefaults.TempoGuideSpeedMmPerSec;
        endpointPauseSec = Experiment2ToHDoubleStaircaseDefaults.TempoGuideEndpointPauseSec;
        ResetMotion();
        visible = true;
    }

    public void Hide()
    {
        visible = false;
    }

    private void ResetMotion()
    {
        _offsetMm = -halfRangeMm;
        _pauseTimerSec = 0.0f;
        _state = MotionState.MovingRight;
    }

    private void UpdateMotion(float deltaTime)
    {
        if (halfRangeMm <= 0.0001f || speedMmPerSec <= 0.0001f)
        {
            _offsetMm = 0.0f;
            return;
        }

        switch (_state)
        {
            case MotionState.MovingRight:
                _offsetMm += speedMmPerSec * deltaTime;
                if (_offsetMm >= halfRangeMm)
                {
                    _offsetMm = halfRangeMm;
                    BeginPause(MotionState.PauseRight);
                }
                break;
            case MotionState.PauseRight:
                UpdatePause(deltaTime, MotionState.MovingLeft);
                break;
            case MotionState.MovingLeft:
                _offsetMm -= speedMmPerSec * deltaTime;
                if (_offsetMm <= -halfRangeMm)
                {
                    _offsetMm = -halfRangeMm;
                    BeginPause(MotionState.PauseLeft);
                }
                break;
            case MotionState.PauseLeft:
                UpdatePause(deltaTime, MotionState.MovingRight);
                break;
        }
    }

    private void BeginPause(MotionState pauseState)
    {
        _pauseTimerSec = Mathf.Max(0.0f, endpointPauseSec);
        _state = pauseState;
        if (_pauseTimerSec <= 0.0001f)
        {
            _state = pauseState == MotionState.PauseRight ? MotionState.MovingLeft : MotionState.MovingRight;
        }
    }

    private void UpdatePause(float deltaTime, MotionState nextState)
    {
        _pauseTimerSec -= Mathf.Max(0.0f, deltaTime);
        if (_pauseTimerSec <= 0.0f)
        {
            _state = nextState;
        }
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
        var widthPx = Mathf.Max(8.0f, RangeMm * pxPerMm);
        var panelWidth = Mathf.Max(180.0f, widthPx + 88.0f);
        var panelHeight = 76.0f;
        var panel = new Rect(Screen.width - panelWidth - 32.0f, 34.0f, panelWidth, panelHeight);
        var center = new Vector2(panel.x + panel.width * 0.5f, panel.y + 38.0f);
        var circle = new Vector2(center.x + _offsetMm * pxPerMm, center.y);

        Experiment1TuningGuiDraw.Rect(panel, new Color(1.0f, 1.0f, 1.0f, 0.72f));
        Experiment1TuningGuiDraw.FilledCircle(circle, Mathf.Max(3.0f, circleRadiusMm * pxPerMm), guideColor);
    }
}
