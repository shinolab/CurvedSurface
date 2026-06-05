using System;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

using AUTD3Sharp;
using AUTD3Sharp.Gain;
using AUTD3Sharp.Modulation;

using Debug = UnityEngine.Debug;

public enum LegacySyncBaselineThetaMode1C2D
{
    WallClock,
    SampleIndex
}

public enum LegacySyncBaselinePointSpacingMode1C2D
{
    AngularUniform,
    SpatialUniform
}

public class AUTDController1C2D_LegacySyncBaseline : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Manager1C2D _manager;
    [SerializeField] private TextMeshProUGUI textMethod;
    [SerializeField] private GameObject focusVisualizer;

    [Header("Input Settings")]
    [SerializeField] private float touchFrameWidth = 0.3465f;
    [SerializeField] private bool useFixedFingerX = false;
    [SerializeField] private float fixedFingerX = 0.0f;

    [Header("Haptic Settings (STM)")]
    [Tooltip("Vibration frequency (Hz)")]
    [Range(1, 100)] public int Frequency = 4;

    [Tooltip("Points per cycle")]
    [Range(4, 100)] public int PointsPerCycle = 16;

    [Tooltip("Linear LM radius (meters)")]
    [Range(0.001f, 0.01f)] public float LMRadius = 0.003f;

    [SerializeField] private LegacySyncBaselineThetaMode1C2D thetaMode = LegacySyncBaselineThetaMode1C2D.SampleIndex;
    [SerializeField] private LegacySyncBaselinePointSpacingMode1C2D pointSpacingMode = LegacySyncBaselinePointSpacingMode1C2D.SpatialUniform;
    [SerializeField] private bool resendStaticEveryLoop = false;

    [Header("Runtime Info")]
    [SerializeField] private bool showRuntimeInfo = false;

    private volatile float _currentFingerX;
    private volatile float _delay;
    private volatile float _halfCurveLength;
    private volatile float _curveRadius;
    private volatile float _curveHeightDepth;
    private volatile float _fingerRadius;
    private volatile float _gap;
    private volatile int _flagLM;
    private volatile float _planeX;
    private volatile float _planeY;
    private volatile float _planeZ;

    private volatile float _displayStrength;
    private volatile float _currentCenterX;
    private volatile float _currentCenterY;
    private volatile float _currentCenterZ;
    private volatile float _currentFinalX;
    private volatile float _currentFinalY;
    private volatile float _currentFinalZ;
    private volatile float _currentAmp;
    private volatile float _currentTheta;
    private volatile float _actualLoopRate;
    private volatile float _interLoopDtMs;
    private volatile float _effectiveLmFrequencyHz;

    private Controller<AUTD3Sharp.Link.TwinCAT> _autd;
    private CancellationTokenSource _cts;
    private Task _hapticTask;
    private bool _isStaticEnabled;
    private bool _shutdownRequested;

    private int _timingResetRequested;
    private int _lastFrequency;
    private int _lastPointsPerCycle;
    private LegacySyncBaselineThetaMode1C2D _lastThetaMode;

    private GUIStyle _runtimeInfoStyle;

    public Vector3 CurrentTargetPosition => CurrentCenterPosition;
    public Vector3 CurrentCenterPosition => new Vector3(_currentCenterX, _currentCenterY, _currentCenterZ);
    public Vector3 CurrentFinalPosition => new Vector3(_currentFinalX, _currentFinalY, _currentFinalZ);
    public float CurrentFingerX => _currentFingerX;

    public double RequestedPointRate => (double)Mathf.Max(Frequency, 1) * Mathf.Max(PointsPerCycle, 1);

    private void Awake()
    {
        try
        {
            var devices = FindObjectsByType<AUTD3Device>(FindObjectsSortMode.InstanceID)
                .OrderBy(obj => obj.ID)
                .Select(obj => new AUTD3(pos: obj.transform.position, rot: obj.transform.rotation));

            _autd = Controller.Open(devices, new AUTD3Sharp.Link.TwinCAT());
            _autd.Send(new Static(255));
            _isStaticEnabled = true;
            Debug.Log($"1Curve LegacySyncBaseline initialized. Freq={Frequency}Hz, Points={PointsPerCycle}, LMRadius={LMRadius:F4}m, Theta={thetaMode}, Spacing={pointSpacingMode}, resendStaticEveryLoop={resendStaticEveryLoop}");
        }
        catch (Exception e)
        {
            Debug.LogError($"AUTD Init Failed: {e.Message}");
        }
    }

    private void Start()
    {
        if (_manager == null)
        {
            var managerObj = GameObject.Find("Manager");
            if (managerObj != null) _manager = managerObj.GetComponent<Manager1C2D>();
        }

        _lastFrequency = Frequency;
        _lastPointsPerCycle = PointsPerCycle;
        _lastThetaMode = thetaMode;

        _cts = new CancellationTokenSource();
        _hapticTask = Task.Run(() => HapticLoop(_cts.Token));
    }

    private void Update()
    {
        if (_manager == null) return;

        SyncManagerParameters();
        UpdateFingerInput();
        HandleTimingConfigurationChanges();
        UpdateDisplayText();
        UpdateFocusVisualizer();
    }

    private void OnDisable()
    {
        Shutdown();
    }

    private void OnApplicationQuit()
    {
        Shutdown();
    }

    private void Shutdown()
    {
        if (_shutdownRequested) return;
        _shutdownRequested = true;

        try
        {
            _cts?.Cancel();
            if (_hapticTask != null)
            {
                try
                {
                    _hapticTask.Wait(200);
                }
                catch (AggregateException)
                {
                    // Expected when cancellation interrupts the loop.
                }
            }

            if (_autd != null)
            {
                if (_isStaticEnabled)
                {
                    _autd.Send(new Static(0));
                    _isStaticEnabled = false;
                }

                _autd.Dispose();
                _autd = null;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"1Curve LegacySyncBaseline shutdown encountered an error: {e.Message}");
        }
    }

    private void SyncManagerParameters()
    {
        _delay = _manager.Delay;
        _halfCurveLength = _manager.HalfCurveLength;
        _curveRadius = _manager.CurveRadius;
        _fingerRadius = _manager.FingerRadius;
        var planeYZ = _manager.PlaneYZ;
        _planeX = planeYZ.x;
        _planeY = planeYZ.y;
        _planeZ = planeYZ.z;
        _flagLM = _manager.FlagLM;
        _gap = _manager.Gap;
        _curveHeightDepth = _manager.CurveHeightDepth;
    }

    private void UpdateFingerInput()
    {
        if (useFixedFingerX)
        {
            _currentFingerX = fixedFingerX;
            return;
        }

        var screenWidth = Mathf.Max(1, Screen.width);
        var ratioX = Input.mousePosition.x / screenWidth;
        var centeredRatio = ratioX - 0.5f;
        var rawFingerX = centeredRatio * touchFrameWidth;
        _currentFingerX = rawFingerX + _gap;
    }

    private void HandleTimingConfigurationChanges()
    {
        if (_lastFrequency != Frequency || _lastPointsPerCycle != PointsPerCycle || _lastThetaMode != thetaMode)
        {
            Interlocked.Exchange(ref _timingResetRequested, 1);
            _lastFrequency = Frequency;
            _lastPointsPerCycle = PointsPerCycle;
            _lastThetaMode = thetaMode;
        }
    }

    private void HapticLoop(CancellationToken token)
    {
        var stopwatch = new Stopwatch();
        stopwatch.Start();

        double nextUpdateTimeMs = 0.0;
        double previousLoopStartMs = -1.0;
        long sampleIndex = 0;

        try
        {
            while (!token.IsCancellationRequested && _autd != null)
            {
                if (Interlocked.Exchange(ref _timingResetRequested, 0) == 1)
                {
                    nextUpdateTimeMs = stopwatch.Elapsed.TotalMilliseconds;
                    previousLoopStartMs = -1.0;
                    sampleIndex = 0;
                }

                var freq = Mathf.Max(Frequency, 1);
                var points = Mathf.Max(PointsPerCycle, 1);
                var updateIntervalMs = 1000.0 / (freq * points);

                if (stopwatch.Elapsed.TotalMilliseconds < nextUpdateTimeMs)
                {
                    while (!token.IsCancellationRequested && stopwatch.Elapsed.TotalMilliseconds < nextUpdateTimeMs)
                    {
                        Thread.SpinWait(100);
                    }
                }

                var loopStartMs = stopwatch.Elapsed.TotalMilliseconds;
                var interLoopDtMs = previousLoopStartMs < 0.0 ? 0.0f : (float)(loopStartMs - previousLoopStartMs);
                previousLoopStartMs = loopStartMs;
                var actualLoopRate = interLoopDtMs > 0.0f ? 1000.0f / interLoopDtMs : 0.0f;

                nextUpdateTimeMs += updateIntervalMs;
                if (loopStartMs > nextUpdateTimeMs + 20.0)
                {
                    nextUpdateTimeMs = loopStartMs + updateIntervalMs;
                }

                var fX = _currentFingerX;
                var theta = ComputeThetaForLoop(freq, points, loopStartMs, ref sampleIndex);
                var lmOffsetZ = ComputeLmOffsetZ(theta, LMRadius, pointSpacingMode);

                var delay = _delay;
                var halfLen = _halfCurveLength;
                var fRad = _fingerRadius;
                var cRad = _curveRadius;
                var planeYZ = new Vector3(_planeX, _planeY, _planeZ);
                var mode = _flagLM;

                Vector3 centerPos;
                float amp;

                if (Mathf.Abs(fX * delay) <= halfLen)
                {
                    var focusX = delay * fX;
                    var term = Mathf.Pow(fX * Mathf.Abs(delay - 1.0f), 2);
                    var root = Mathf.Sqrt(Mathf.Max(0.0f, Mathf.Pow(fRad, 2) - term));
                    var focusY = fRad - root;

                    centerPos = new Vector3(focusX, focusY, 0.0f) + planeYZ;

                    if (mode == 1 || mode == 2 || mode == 4 || mode == 5)
                    {
                        var strengthVal = Mathf.Clamp01(CalculateStrength(mode, fX, delay, cRad, halfLen, focusX));
                        amp = strengthVal;
                        _displayStrength = strengthVal;
                    }
                    else
                    {
                        amp = 1.0f;
                        _displayStrength = 0.0f;
                    }
                }
                else
                {
                    centerPos = new Vector3(fX, planeYZ.y + fRad, planeYZ.z);
                    amp = 0.0f;
                    _displayStrength = 0.0f;
                }

                var finalPos = centerPos + new Vector3(0.0f, 0.0f, lmOffsetZ);

                if (amp > 0.0f)
                {
                    if (resendStaticEveryLoop)
                    {
                        _autd.Send(new Static(255));
                        _isStaticEnabled = true;
                    }
                    else if (!_isStaticEnabled)
                    {
                        _autd.Send(new Static(255));
                        _isStaticEnabled = true;
                    }

                    var intensityByte = (byte)Mathf.Clamp(Mathf.RoundToInt(amp * 255.0f), 0, 255);
                    var option = new FocusOption { Intensity = new EmitIntensity(intensityByte) };
                    _autd.Send(new Focus(finalPos, option));
                }
                else if (_isStaticEnabled)
                {
                    _autd.Send(new Static(0));
                    _isStaticEnabled = false;
                }

                _currentCenterX = centerPos.x;
                _currentCenterY = centerPos.y;
                _currentCenterZ = centerPos.z;
                _currentFinalX = finalPos.x;
                _currentFinalY = finalPos.y;
                _currentFinalZ = finalPos.z;
                _currentAmp = amp;
                _currentTheta = theta;
                _interLoopDtMs = interLoopDtMs;
                _actualLoopRate = actualLoopRate;
                _effectiveLmFrequencyHz = thetaMode == LegacySyncBaselineThetaMode1C2D.SampleIndex
                    ? (points > 0 ? actualLoopRate / points : 0.0f)
                    : freq;
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"1Curve revised loop failed: {e.Message}");
        }
    }

    private float ComputeThetaForLoop(int freq, int points, double currentTimeMs, ref long sampleIndex)
    {
        switch (thetaMode)
        {
            case LegacySyncBaselineThetaMode1C2D.SampleIndex:
                var indexInCycle = sampleIndex % points;
                sampleIndex++;
                return (float)(2.0 * Math.PI * indexInCycle / points);
            case LegacySyncBaselineThetaMode1C2D.WallClock:
            default:
                var t = currentTimeMs / 1000.0;
                return (float)(2.0 * Math.PI * freq * t);
        }
    }

    private static float ComputeLmOffsetZ(float theta, float lmRadius, LegacySyncBaselinePointSpacingMode1C2D spacingMode)
    {
        switch (spacingMode)
        {
            case LegacySyncBaselinePointSpacingMode1C2D.SpatialUniform:
                return ComputeSpatialUniformLmOffsetZ(theta, lmRadius);
            case LegacySyncBaselinePointSpacingMode1C2D.AngularUniform:
            default:
                return lmRadius * Mathf.Sin(theta);
        }
    }

    private static float ComputeSpatialUniformLmOffsetZ(float theta, float lmRadius)
    {
        if (lmRadius <= 0.0f) return 0.0f;

        var phase01 = Mathf.Repeat(theta / (2.0f * Mathf.PI), 1.0f);
        var path01 = phase01 * 4.0f;

        if (path01 < 1.0f)
        {
            return lmRadius * path01;
        }

        if (path01 < 2.0f)
        {
            return lmRadius * (2.0f - path01);
        }

        if (path01 < 3.0f)
        {
            return -lmRadius * (path01 - 2.0f);
        }

        return -lmRadius * (4.0f - path01);
    }

    private float CalculateStrength(int mode, float fingerX, float delay, float curveRad, float halfLen, float focusX)
    {
        var isConvex = mode == 1 || mode == 2;
        var sqVal = Mathf.Pow(curveRad, 2) - Mathf.Pow(focusX, 2);
        if (sqVal < 0.0f) sqVal = 0.0f;
        var phiRad = Mathf.Atan2(Mathf.Sqrt(sqVal), focusX);

        var phiPlane = 0.0f;
        if (Mathf.Pow(curveRad, 2) > Mathf.Pow(halfLen, 2))
        {
            phiPlane = Mathf.Atan2(Mathf.Sqrt(Mathf.Pow(curveRad, 2) - Mathf.Pow(halfLen, 2)), halfLen);
        }

        var denominator = (Mathf.PI / 2.0f) - phiPlane;
        if (Mathf.Approximately(denominator, 0.0f)) denominator = 0.0001f;
        var phiNew = (phiRad - phiPlane) * (Mathf.PI / 2.0f) / denominator;

        float phiNewNormalized;
        if (isConvex)
        {
            phiNewNormalized = phiNew <= (Mathf.PI / 2.0f)
                ? 2.0f * phiNew / Mathf.PI
                : -(2.0f * phiNew / Mathf.PI) + 2.0f;
        }
        else
        {
            phiNewNormalized = phiNew <= (Mathf.PI / 2.0f)
                ? -(2.0f * phiNew / Mathf.PI) + 1.0f
                : 2.0f * phiNew / Mathf.PI - 1.0f;
        }

        return Mathf.Pow(Mathf.Abs(phiNewNormalized), 0.5f);
    }

    private void UpdateDisplayText()
    {
        if (textMethod == null) return;

        var strVal = (_displayStrength * 100.0f).ToString("F0");
        switch (_flagLM)
        {
            case 0: textMethod.text = "Position (Convex)"; break;
            case 1: textMethod.text = $"Strength (Convex): {strVal}%"; break;
            case 2: textMethod.text = $"Pos + Str (Convex): {strVal}%"; break;
            case 3: textMethod.text = "Position (Concave)"; break;
            case 4: textMethod.text = $"Strength (Concave): {strVal}%"; break;
            case 5: textMethod.text = $"Pos + Str (Concave): {strVal}%"; break;
        }
    }

    private void UpdateFocusVisualizer()
    {
        if (focusVisualizer != null)
        {
            focusVisualizer.transform.position = CurrentFinalPosition;
        }
    }

    private void OnGUI()
    {
        if (!showRuntimeInfo) return;

        _runtimeInfoStyle ??= new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            richText = true,
            wordWrap = true
        };

        GUI.Box(new Rect(12, 12, 520, 150), GUIContent.none);
        GUI.Label(new Rect(24, 22, 496, 126), BuildRuntimeInfoText(), _runtimeInfoStyle);
    }

    private string BuildRuntimeInfoText()
    {
        var builder = new StringBuilder(256);
        builder.AppendLine($"1Curve LegacySyncBaseline  thetaMode={thetaMode}  pointSpacingMode={pointSpacingMode}");
        builder.AppendLine($"Frequency={Frequency}Hz  PointsPerCycle={PointsPerCycle}  LMRadius={LMRadius:F4}m  resendStaticEveryLoop={resendStaticEveryLoop}");
        builder.AppendLine($"useFixedFingerX={useFixedFingerX}  fixedFingerX={fixedFingerX:F4}m  currentFingerX={_currentFingerX:F4}m");
        builder.AppendLine($"requestedPointRate={RequestedPointRate:F1}Hz  actualLoopRate={_actualLoopRate:F1}Hz  effectiveLmFrequencyHz={_effectiveLmFrequencyHz:F3}");
        builder.AppendLine($"centerPos={FormatVector(CurrentCenterPosition)}  finalPos={FormatVector(CurrentFinalPosition)}");
        return builder.ToString();
    }

    private static string FormatVector(Vector3 value)
    {
        return $"({value.x:F4}, {value.y:F4}, {value.z:F4})";
    }
}
