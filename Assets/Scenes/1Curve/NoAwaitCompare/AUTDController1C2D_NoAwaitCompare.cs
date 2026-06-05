using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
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

public enum SendMode1C2DNoAwaitCompare
{
    AwaitOrSyncBaseline,
    NoAwaitFireAndForget
}

public enum ComparePreset1C2D
{
    AwaitLike90Hz,
    NoAwait500Hz,
    Manual
}

public enum NoAwaitCompareThetaMode1C2D
{
    WallClock,
    SampleIndex
}

public enum NoAwaitComparePointSpacingMode1C2D
{
    AngularUniform,
    SpatialUniform
}

public class AUTDController1C2D_NoAwaitCompare : MonoBehaviour
{
    [Serializable]
    private struct LogSample
    {
        public double ElapsedSec;
        public string Preset;
        public string SendMode;
        public int FrequencyHz;
        public int PointsPerCycle;
        public float LmRadius;
        public double RequestedPointRate;
        public float ActualLoopRate;
        public float ActualEnqueueRate;
        public float EffectiveLmFrequencyHz;
        public string ThetaMode;
        public string PointSpacingMode;
        public bool ResendStaticEveryLoop;
        public bool UseFixedFingerX;
        public float FixedFingerX;
        public float CurrentFingerX;
        public bool UsesPositionComponent;
        public bool UsesStrengthComponent;
        public float LocalPositionFocusX;
        public Vector3 PositionCenterPos;
        public Vector3 StrengthCenterPos;
        public Vector3 CenterPos;
        public Vector3 FinalPos;
        public float Amp;
    }

    [Header("References")]
    [SerializeField] private Manager1C2D _manager;
    [SerializeField] private TextMeshProUGUI textMethod;
    [SerializeField] private GameObject focusVisualizer;

    [Header("Preset")]
    [SerializeField] private ComparePreset1C2D preset = ComparePreset1C2D.NoAwait500Hz;
    [SerializeField] private bool applyPresetOnStart = true;

    [Header("Input Settings")]
    [SerializeField] private float touchFrameWidth = 0.3465f;
    [SerializeField] private bool useFixedFingerX = false;
    [SerializeField] private float fixedFingerX = 0.0f;

    [Header("Send Compare")]
    [SerializeField] private SendMode1C2DNoAwaitCompare sendMode = SendMode1C2DNoAwaitCompare.NoAwaitFireAndForget;

    [Header("Haptic Settings (STM)")]
    [Range(1, 100)] public int Frequency = 5;
    [Range(4, 200)] public int PointsPerCycle = 100;
    [Range(0.001f, 0.01f)] public float LMRadius = 0.003f;
    [SerializeField] private NoAwaitCompareThetaMode1C2D thetaMode = NoAwaitCompareThetaMode1C2D.SampleIndex;
    [SerializeField] private NoAwaitComparePointSpacingMode1C2D pointSpacingMode = NoAwaitComparePointSpacingMode1C2D.SpatialUniform;
    [SerializeField] private bool resendStaticEveryLoop = false;

    [Header("Runtime Info")]
    [SerializeField] private bool showRuntimeInfo = true;
    [SerializeField] private bool enableCsvLogging = true;
    [SerializeField] private float logIntervalSec = 0.5f;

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
    private volatile float _currentLocalPositionFocusX;
    private volatile float _currentAmp;
    private volatile float _currentTheta;
    private volatile float _actualLoopRate;
    private volatile float _actualEnqueueRate;
    private volatile float _effectiveLmFrequencyHz;
    private volatile float _actualLoopDtMs;
    private volatile int _currentUsesPositionComponent;
    private volatile int _currentUsesStrengthComponent;
    private volatile float _currentPositionCenterX;
    private volatile float _currentPositionCenterY;
    private volatile float _currentPositionCenterZ;
    private volatile float _currentStrengthCenterX;
    private volatile float _currentStrengthCenterY;
    private volatile float _currentStrengthCenterZ;

    private Controller<AUTD3Sharp.Link.TwinCAT> _autd;
    private CancellationTokenSource _cts;
    private Task _hapticTask;
    private bool _isStaticEnabled;
    private bool _shutdownRequested;
    private bool _logFlushed;

    private int _timingResetRequested;
    private int _lastFrequency;
    private int _lastPointsPerCycle;
    private NoAwaitCompareThetaMode1C2D _lastThetaMode;
    private ComparePreset1C2D _lastAppliedPreset = ComparePreset1C2D.Manual;

    private readonly object _logLock = new();
    private readonly List<LogSample> _logSamples = new();
    private DateTimeOffset _loopStartUtc;
    private double _lastLogSampleElapsedMs;
    private string _lastLogPath = string.Empty;

    private GUIStyle _runtimeInfoStyle;

    public Vector3 CurrentTargetPosition => CurrentCenterPosition;
    public Vector3 CurrentCenterPosition => new Vector3(_currentCenterX, _currentCenterY, _currentCenterZ);
    public Vector3 CurrentFinalPosition => new Vector3(_currentFinalX, _currentFinalY, _currentFinalZ);
    public float CurrentFingerX => _currentFingerX;
    public double RequestedPointRate => (double)Mathf.Max(Frequency, 1) * Mathf.Max(PointsPerCycle, 1);
    private Vector3 CurrentPositionCenterPosition => new Vector3(_currentPositionCenterX, _currentPositionCenterY, _currentPositionCenterZ);
    private Vector3 CurrentStrengthCenterPosition => new Vector3(_currentStrengthCenterX, _currentStrengthCenterY, _currentStrengthCenterZ);
    private string SendModeRuntimeLabel => sendMode == SendMode1C2DNoAwaitCompare.NoAwaitFireAndForget
        ? "NoAwaitFireAndForget (Task.Run fallback)"
        : "AwaitOrSyncBaseline (sync Send)";

    private void Awake()
    {
        if (applyPresetOnStart && preset != ComparePreset1C2D.Manual)
        {
            ApplyPreset(preset);
        }
        else
        {
            _lastAppliedPreset = preset;
        }

        try
        {
            var devices = FindObjectsByType<AUTD3Device>(FindObjectsSortMode.InstanceID)
                .OrderBy(obj => obj.ID)
                .Select(obj => new AUTD3(pos: obj.transform.position, rot: obj.transform.rotation));

            _autd = Controller.Open(devices, new AUTD3Sharp.Link.TwinCAT());
            _autd.Send(new Static(255));
            _isStaticEnabled = true;
            Debug.Log($"1Curve no-await compare initialized. preset={preset}, sendMode={SendModeRuntimeLabel}, requestedPointRate={RequestedPointRate:F1}Hz");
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
        if (preset != _lastAppliedPreset && preset != ComparePreset1C2D.Manual)
        {
            ApplyPreset(preset);
        }
        else if (preset == ComparePreset1C2D.Manual)
        {
            _lastAppliedPreset = preset;
        }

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
                    _hapticTask.Wait(300);
                }
                catch (AggregateException)
                {
                    // Cancellation is expected during shutdown.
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
            Debug.LogWarning($"1Curve no-await compare shutdown encountered an error: {e.Message}");
        }

        FlushLogToCsvIfNeeded();
    }

    private void ApplyPreset(ComparePreset1C2D targetPreset)
    {
        switch (targetPreset)
        {
            case ComparePreset1C2D.AwaitLike90Hz:
                Frequency = 5;
                PointsPerCycle = 18;
                LMRadius = 0.003f;
                sendMode = SendMode1C2DNoAwaitCompare.AwaitOrSyncBaseline;
                thetaMode = NoAwaitCompareThetaMode1C2D.SampleIndex;
                pointSpacingMode = NoAwaitComparePointSpacingMode1C2D.SpatialUniform;
                resendStaticEveryLoop = false;
                break;
            case ComparePreset1C2D.NoAwait500Hz:
                Frequency = 5;
                PointsPerCycle = 100;
                LMRadius = 0.003f;
                sendMode = SendMode1C2DNoAwaitCompare.NoAwaitFireAndForget;
                thetaMode = NoAwaitCompareThetaMode1C2D.SampleIndex;
                pointSpacingMode = NoAwaitComparePointSpacingMode1C2D.SpatialUniform;
                resendStaticEveryLoop = false;
                break;
            case ComparePreset1C2D.Manual:
            default:
                break;
        }

        _lastAppliedPreset = targetPreset;
        Interlocked.Exchange(ref _timingResetRequested, 1);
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
        _loopStartUtc = DateTimeOffset.UtcNow;

        double nextUpdateTimeMs = 0.0;
        long sampleIndex = 0;
        double previousLoopStartMs = -1.0;

        double rateWindowStartMs = 0.0;
        int rateWindowLoopCount = 0;
        int rateWindowEnqueueCount = 0;

        try
        {
            while (!token.IsCancellationRequested && _autd != null)
            {
                if (Interlocked.Exchange(ref _timingResetRequested, 0) == 1)
                {
                    nextUpdateTimeMs = stopwatch.Elapsed.TotalMilliseconds;
                    previousLoopStartMs = -1.0;
                    sampleIndex = 0;
                    rateWindowStartMs = 0.0;
                    rateWindowLoopCount = 0;
                    rateWindowEnqueueCount = 0;
                    _lastLogSampleElapsedMs = 0.0;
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
                var positionCenterPos = new Vector3(fX, planeYZ.y + fRad, planeYZ.z);
                var strengthCenterPos = new Vector3(fX, 0.0f, 0.0f) + planeYZ;
                var localPositionFocusX = 0.0f;
                var usesPositionComponent = false;
                var usesStrengthComponent = false;
                float amp;

                if (Mathf.Abs(fX * delay) <= halfLen)
                {
                    var focusX = delay * fX;
                    localPositionFocusX = focusX;
                    var term = Mathf.Pow(fX * Mathf.Abs(delay - 1.0f), 2);
                    var root = Mathf.Sqrt(Mathf.Max(0.0f, Mathf.Pow(fRad, 2) - term));
                    var focusY = fRad - root;

                    positionCenterPos = new Vector3(focusX, focusY, 0.0f) + planeYZ;
                    strengthCenterPos = new Vector3(fX, 0.0f, 0.0f) + planeYZ;

                    var isConvex = mode <= 2;
                    var strengthVal = Mathf.Clamp01(CalculateStrengthForCurve(isConvex, localPositionFocusX, cRad, halfLen));

                    switch (mode)
                    {
                        case 0:
                        case 3:
                            centerPos = positionCenterPos;
                            amp = 1.0f;
                            usesPositionComponent = true;
                            usesStrengthComponent = false;
                            _displayStrength = 0.0f;
                            break;
                        case 1:
                        case 4:
                            centerPos = strengthCenterPos;
                            amp = strengthVal;
                            usesPositionComponent = false;
                            usesStrengthComponent = true;
                            _displayStrength = strengthVal;
                            break;
                        case 2:
                        case 5:
                            centerPos = positionCenterPos;
                            amp = strengthVal;
                            usesPositionComponent = true;
                            usesStrengthComponent = true;
                            _displayStrength = strengthVal;
                            break;
                        default:
                            centerPos = positionCenterPos;
                            amp = 1.0f;
                            usesPositionComponent = true;
                            usesStrengthComponent = false;
                            _displayStrength = 0.0f;
                            break;
                    }
                }
                else
                {
                    centerPos = new Vector3(fX, planeYZ.y + fRad, planeYZ.z);
                    amp = 0.0f;
                    _displayStrength = 0.0f;
                }

                var finalPos = centerPos + new Vector3(0.0f, 0.0f, lmOffsetZ);
                var enqueuedThisLoop = 0;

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
                    EnqueueFocusSend(finalPos, option);
                    enqueuedThisLoop = 1;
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
                _currentLocalPositionFocusX = localPositionFocusX;
                _currentAmp = amp;
                _currentTheta = theta;
                _actualLoopDtMs = interLoopDtMs;
                _currentUsesPositionComponent = usesPositionComponent ? 1 : 0;
                _currentUsesStrengthComponent = usesStrengthComponent ? 1 : 0;
                _currentPositionCenterX = positionCenterPos.x;
                _currentPositionCenterY = positionCenterPos.y;
                _currentPositionCenterZ = positionCenterPos.z;
                _currentStrengthCenterX = strengthCenterPos.x;
                _currentStrengthCenterY = strengthCenterPos.y;
                _currentStrengthCenterZ = strengthCenterPos.z;

                if (rateWindowStartMs <= 0.0)
                {
                    rateWindowStartMs = loopStartMs;
                }

                rateWindowLoopCount++;
                rateWindowEnqueueCount += enqueuedThisLoop;

                var rateWindowElapsedMs = loopStartMs - rateWindowStartMs;
                if (rateWindowElapsedMs >= 250.0)
                {
                    _actualLoopRate = (float)(rateWindowLoopCount * 1000.0 / rateWindowElapsedMs);
                    _actualEnqueueRate = (float)(rateWindowEnqueueCount * 1000.0 / rateWindowElapsedMs);
                    _effectiveLmFrequencyHz = points > 0 ? _actualLoopRate / points : 0.0f;

                    rateWindowStartMs = loopStartMs;
                    rateWindowLoopCount = 0;
                    rateWindowEnqueueCount = 0;
                }

                var elapsedMs = stopwatch.Elapsed.TotalMilliseconds;
                if (enableCsvLogging && elapsedMs - _lastLogSampleElapsedMs >= Mathf.Max(0.1f, logIntervalSec) * 1000.0f)
                {
                    AppendLogSample(new LogSample
                    {
                        ElapsedSec = elapsedMs / 1000.0,
                        Preset = preset.ToString(),
                        SendMode = SendModeRuntimeLabel,
                        FrequencyHz = freq,
                        PointsPerCycle = points,
                        LmRadius = LMRadius,
                        RequestedPointRate = RequestedPointRate,
                        ActualLoopRate = _actualLoopRate,
                        ActualEnqueueRate = _actualEnqueueRate,
                        EffectiveLmFrequencyHz = _effectiveLmFrequencyHz,
                        ThetaMode = thetaMode.ToString(),
                        PointSpacingMode = pointSpacingMode.ToString(),
                        ResendStaticEveryLoop = resendStaticEveryLoop,
                        UseFixedFingerX = useFixedFingerX,
                        FixedFingerX = fixedFingerX,
                        CurrentFingerX = _currentFingerX,
                        UsesPositionComponent = _currentUsesPositionComponent == 1,
                        UsesStrengthComponent = _currentUsesStrengthComponent == 1,
                        LocalPositionFocusX = _currentLocalPositionFocusX,
                        PositionCenterPos = CurrentPositionCenterPosition,
                        StrengthCenterPos = CurrentStrengthCenterPosition,
                        CenterPos = CurrentCenterPosition,
                        FinalPos = CurrentFinalPosition,
                        Amp = _currentAmp
                    });
                    _lastLogSampleElapsedMs = elapsedMs;
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"1Curve no-await compare loop failed: {e.Message}");
        }
    }

    private void EnqueueFocusSend(Vector3 finalPos, FocusOption option)
    {
        var focus = new Focus(finalPos, option);
        switch (sendMode)
        {
            case SendMode1C2DNoAwaitCompare.NoAwaitFireAndForget:
                _ = Task.Run(() =>
                {
                    try
                    {
                        _autd?.Send(focus);
                    }
                    catch
                    {
                        // Fire-and-forget compare mode intentionally does not await or track each send completion.
                    }
                });
                break;
            case SendMode1C2DNoAwaitCompare.AwaitOrSyncBaseline:
            default:
                _autd.Send(focus);
                break;
        }
    }

    private float ComputeThetaForLoop(int freq, int points, double currentTimeMs, ref long sampleIndex)
    {
        switch (thetaMode)
        {
            case NoAwaitCompareThetaMode1C2D.SampleIndex:
                var indexInCycle = sampleIndex % points;
                sampleIndex++;
                return (float)(2.0 * Math.PI * indexInCycle / points);
            case NoAwaitCompareThetaMode1C2D.WallClock:
            default:
                var t = currentTimeMs / 1000.0;
                return (float)(2.0 * Math.PI * freq * t);
        }
    }

    private static float ComputeLmOffsetZ(float theta, float lmRadius, NoAwaitComparePointSpacingMode1C2D spacingMode)
    {
        switch (spacingMode)
        {
            case NoAwaitComparePointSpacingMode1C2D.SpatialUniform:
                return ComputeSpatialUniformLmOffsetZ(theta, lmRadius);
            case NoAwaitComparePointSpacingMode1C2D.AngularUniform:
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

    private static float CalculateStrengthForCurve(bool isConvex, float localSurfaceFocusX, float curveRadius, float halfCurveLength)
    {
        var sqVal = curveRadius * curveRadius - localSurfaceFocusX * localSurfaceFocusX;
        if (sqVal < 0.0f) sqVal = 0.0f;
        var phiRad = Mathf.Atan2(Mathf.Sqrt(sqVal), localSurfaceFocusX);

        var phiPlane = 0.0f;
        if (curveRadius * curveRadius > halfCurveLength * halfCurveLength)
        {
            phiPlane = Mathf.Atan2(Mathf.Sqrt(curveRadius * curveRadius - halfCurveLength * halfCurveLength), halfCurveLength);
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

        return Mathf.Sqrt(Mathf.Clamp01(phiNewNormalized));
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

    private void AppendLogSample(LogSample sample)
    {
        lock (_logLock)
        {
            _logSamples.Add(sample);
        }
    }

    private void FlushLogToCsvIfNeeded()
    {
        if (_logFlushed) return;
        _logFlushed = true;

        if (!enableCsvLogging) return;

        try
        {
            var outputDir = Path.Combine(GetProjectRootPath(), "_outputs", "1curve-noawait-compare");
            Directory.CreateDirectory(outputDir);

            var timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
            var fullPath = Path.Combine(outputDir, $"{timestamp}_1curve_noawait_compare.csv");

            LogSample[] samples;
            lock (_logLock)
            {
                samples = _logSamples.ToArray();
            }

            using var writer = new StreamWriter(fullPath, false, new UTF8Encoding(false));
            writer.WriteLine("elapsedSec,preset,sendMode,frequencyHz,pointsPerCycle,lmRadius,requestedPointRate,actualLoopRate,actualEnqueueRate,effectiveLmFrequencyHz,thetaMode,pointSpacingMode,resendStaticEveryLoop,useFixedFingerX,fixedFingerX,currentFingerX,usesPositionComponent,usesStrengthComponent,localPositionFocusX,positionCenterX,positionCenterY,positionCenterZ,strengthCenterX,strengthCenterY,strengthCenterZ,centerX,centerY,centerZ,finalX,finalY,finalZ,amp");

            foreach (var sample in samples)
            {
                writer.WriteLine(string.Join(",",
                    sample.ElapsedSec.ToString("F3", CultureInfo.InvariantCulture),
                    QuoteCsv(sample.Preset),
                    QuoteCsv(sample.SendMode),
                    sample.FrequencyHz.ToString(CultureInfo.InvariantCulture),
                    sample.PointsPerCycle.ToString(CultureInfo.InvariantCulture),
                    sample.LmRadius.ToString("F6", CultureInfo.InvariantCulture),
                    sample.RequestedPointRate.ToString("F3", CultureInfo.InvariantCulture),
                    sample.ActualLoopRate.ToString("F3", CultureInfo.InvariantCulture),
                    sample.ActualEnqueueRate.ToString("F3", CultureInfo.InvariantCulture),
                    sample.EffectiveLmFrequencyHz.ToString("F3", CultureInfo.InvariantCulture),
                    QuoteCsv(sample.ThetaMode),
                    QuoteCsv(sample.PointSpacingMode),
                    sample.ResendStaticEveryLoop ? "true" : "false",
                    sample.UseFixedFingerX ? "true" : "false",
                    sample.FixedFingerX.ToString("F6", CultureInfo.InvariantCulture),
                    sample.CurrentFingerX.ToString("F6", CultureInfo.InvariantCulture),
                    sample.UsesPositionComponent ? "true" : "false",
                    sample.UsesStrengthComponent ? "true" : "false",
                    sample.LocalPositionFocusX.ToString("F6", CultureInfo.InvariantCulture),
                    sample.PositionCenterPos.x.ToString("F6", CultureInfo.InvariantCulture),
                    sample.PositionCenterPos.y.ToString("F6", CultureInfo.InvariantCulture),
                    sample.PositionCenterPos.z.ToString("F6", CultureInfo.InvariantCulture),
                    sample.StrengthCenterPos.x.ToString("F6", CultureInfo.InvariantCulture),
                    sample.StrengthCenterPos.y.ToString("F6", CultureInfo.InvariantCulture),
                    sample.StrengthCenterPos.z.ToString("F6", CultureInfo.InvariantCulture),
                    sample.CenterPos.x.ToString("F6", CultureInfo.InvariantCulture),
                    sample.CenterPos.y.ToString("F6", CultureInfo.InvariantCulture),
                    sample.CenterPos.z.ToString("F6", CultureInfo.InvariantCulture),
                    sample.FinalPos.x.ToString("F6", CultureInfo.InvariantCulture),
                    sample.FinalPos.y.ToString("F6", CultureInfo.InvariantCulture),
                    sample.FinalPos.z.ToString("F6", CultureInfo.InvariantCulture),
                    sample.Amp.ToString("F4", CultureInfo.InvariantCulture)
                ));
            }

            _lastLogPath = fullPath;
            Debug.Log($"1Curve no-await compare CSV saved: {fullPath}");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Failed to save 1Curve no-await compare CSV: {e.Message}");
        }
    }

    private static string QuoteCsv(string value)
    {
        var safe = value ?? string.Empty;
        return $"\"{safe.Replace("\"", "\"\"")}\"";
    }

    private static string GetProjectRootPath()
    {
        var parent = Directory.GetParent(Application.dataPath);
        return parent != null ? parent.FullName : Application.dataPath;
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

        GUI.Box(new Rect(12, 12, 660, 260), GUIContent.none);
        GUI.Label(new Rect(24, 22, 636, 236), BuildRuntimeInfoText(), _runtimeInfoStyle);
    }

    private string BuildRuntimeInfoText()
    {
        var builder = new StringBuilder(512);
        builder.AppendLine("Scene: 1Curve_NoAwaitCompare");
        builder.AppendLine($"Preset={preset}  SendMode={SendModeRuntimeLabel}");
        builder.AppendLine($"Frequency={Frequency}Hz  PointsPerCycle={PointsPerCycle}  LMRadius={LMRadius:F4}m");
        builder.AppendLine($"requestedPointRate={RequestedPointRate:F1}Hz  actualLoopRate={_actualLoopRate:F1}Hz  actualEnqueueRate={_actualEnqueueRate:F1}Hz");
        builder.AppendLine($"effectiveLmFrequencyHz={_effectiveLmFrequencyHz:F3}  thetaMode={thetaMode}  pointSpacingMode={pointSpacingMode}");
        builder.AppendLine($"resendStaticEveryLoop={resendStaticEveryLoop}  useFixedFingerX={useFixedFingerX}  fixedFingerX={fixedFingerX:F4}m");
        builder.AppendLine($"usesPositionComponent={(_currentUsesPositionComponent == 1)}  usesStrengthComponent={(_currentUsesStrengthComponent == 1)}  localPositionFocusX={_currentLocalPositionFocusX:F4}m");
        builder.AppendLine($"currentFingerX={_currentFingerX:F4}m  loopDt={_actualLoopDtMs:F3}ms");
        builder.AppendLine($"positionCenterPos={FormatVector(CurrentPositionCenterPosition)}");
        builder.AppendLine($"strengthCenterPos={FormatVector(CurrentStrengthCenterPosition)}");
        builder.AppendLine($"centerPos={FormatVector(CurrentCenterPosition)}");
        builder.AppendLine($"finalPos={FormatVector(CurrentFinalPosition)}  amp={_currentAmp:F3}");
        builder.AppendLine($"csvLog={(string.IsNullOrEmpty(_lastLogPath) ? "(pending flush)" : _lastLogPath)}");
        return builder.ToString();
    }

    private static string FormatVector(Vector3 value)
    {
        return $"({value.x:F4}, {value.y:F4}, {value.z:F4})";
    }
}
