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

public enum SendMode1C2DExperiment1
{
    AwaitOrSyncBaseline,
    NoAwaitFireAndForget
}

public enum NoAwaitBackend1C2DExperiment1
{
    TaskRunPerPoint,
    LatestOnlySingleSender
}

public enum ComparePreset1C2DExperiment1
{
    AwaitLike90Hz,
    NoAwait500Hz,
    Manual
}

public enum Experiment1ThetaMode1C2D
{
    WallClock,
    SampleIndex
}

public enum Experiment1PointSpacingMode1C2D
{
    AngularUniform,
    SpatialUniform
}

public class AUTDController1C2D_Experiment1 : MonoBehaviour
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
    [SerializeField] private Experiment1Manager1C2D _manager;
    [SerializeField] private TextMeshProUGUI textMethod;
    [SerializeField] private GameObject focusVisualizer;

    [Header("Preset")]
    [SerializeField] private ComparePreset1C2DExperiment1 preset = ComparePreset1C2DExperiment1.NoAwait500Hz;
    [SerializeField] private bool applyPresetOnStart = true;

    [Header("Input Settings")]
    [SerializeField] private float touchFrameWidth = 0.3465f;
    [SerializeField] private bool useFixedFingerX = false;
    [SerializeField] private float fixedFingerX = 0.0f;

    [Header("Send Compare")]
    [SerializeField] private SendMode1C2DExperiment1 sendMode = SendMode1C2DExperiment1.NoAwaitFireAndForget;
    [SerializeField] private NoAwaitBackend1C2DExperiment1 noAwaitBackend = NoAwaitBackend1C2DExperiment1.LatestOnlySingleSender;
    [SerializeField] private bool dropFocusSendsWhenInactive = true;

    [Header("Haptic Settings (STM)")]
    [Range(1, 100)] public int Frequency = 5;
    [Range(4, 200)] public int PointsPerCycle = 100;
    [Range(0.001f, 0.01f)] public float LMRadius = 0.003f;
    [SerializeField] private Experiment1ThetaMode1C2D thetaMode = Experiment1ThetaMode1C2D.SampleIndex;
    [SerializeField] private Experiment1PointSpacingMode1C2D pointSpacingMode = Experiment1PointSpacingMode1C2D.SpatialUniform;
    [SerializeField] private bool resendStaticEveryLoop = false;

    [Header("Runtime Info")]
    [SerializeField] private bool showRuntimeInfo = false;
    [SerializeField] private bool enableSendDiagnostics = false;
    [SerializeField] private bool enableCsvLogging = false;
    [SerializeField] private float logIntervalSec = 0.5f;

    private volatile float _currentFingerX;
    private volatile float _delay;
    private volatile float _halfCurveLength;
    private volatile float _curveRadius;
    private volatile float _curveHeightDepth;
    private volatile float _fingerRadius;
    private volatile float _thetaMax;
    private volatile float _gap;
    private volatile int _flagLM;
    private volatile int _geometryValid;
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
    private volatile float _currentVirtualContactX;
    private volatile float _currentAlpha;
    private volatile float _currentPhi;
    private volatile float _currentPressureNorm;

    private Controller<AUTD3Sharp.Link.TwinCAT> _autd;
    private CancellationTokenSource _cts;
    private Task _hapticTask;
    private volatile bool _isStaticEnabled;
    private volatile bool _stimulusActive;
    private bool _shutdownRequested;
    private bool _logFlushed;
    private readonly object _autdSendLock = new();
    private readonly object _latestFocusLock = new();
    private readonly object _focusFaultLock = new();
    private readonly AutoResetEvent _latestFocusReady = new(false);
    private volatile int _sendGeneration;
    private Focus _latestFocus;
    private int _latestFocusGeneration;
    private long _latestFocusSeq;
    private bool _latestFocusPending;
    private CancellationTokenSource _senderCts;
    private Task _senderTask;
    private int _queuedFocusSends;
    private int _completedFocusSends;
    private int _droppedFocusSends;
    private int _faultedFocusSends;
    private int _maxQueuedFocusSends;
    private long _overwrittenFocusSends;
    private long _latestEnqueuedSeq;
    private long _latestCompletedSeq;
    private string _firstFocusSendFaultMessage = string.Empty;
    private string _lastFocusSendFaultMessage = string.Empty;
    private string _lastFocusSendFaultType = string.Empty;
    private int _lastSendSuccessRateCompleted;
    private float _lastSendSuccessRateRealtime;
    private volatile float _actualSendSuccessRate;

    private int _timingResetRequested;
    private int _lastFrequency;
    private int _lastPointsPerCycle;
    private Experiment1ThetaMode1C2D _lastThetaMode;
    private ComparePreset1C2DExperiment1 _lastAppliedPreset = ComparePreset1C2DExperiment1.Manual;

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
    public float CurrentIntensity => _currentAmp;
    public float ActualLoopRate => _actualLoopRate;
    public float ActualEnqueueRate => _actualEnqueueRate;
    public float EffectiveLmFrequencyHz => _effectiveLmFrequencyHz;
    public bool IsStimulusActive => _stimulusActive;
    public bool IsAutdReady => _autd != null;
    public bool DropFocusSendsWhenInactive => dropFocusSendsWhenInactive;
    public int QueuedFocusSends => Volatile.Read(ref _queuedFocusSends);
    public int CompletedFocusSends => Volatile.Read(ref _completedFocusSends);
    public int DroppedFocusSends => Volatile.Read(ref _droppedFocusSends);
    public int FaultedFocusSends => Volatile.Read(ref _faultedFocusSends);
    public int MaxQueuedFocusSends => Volatile.Read(ref _maxQueuedFocusSends);
    public NoAwaitBackend1C2DExperiment1 NoAwaitBackend => noAwaitBackend;
    public bool LatestOnlyPending => Volatile.Read(ref _latestFocusPending);
    public bool EnableSendDiagnostics => enableSendDiagnostics;
    public long OverwrittenFocusSends => Interlocked.Read(ref _overwrittenFocusSends);
    public float ActualSendSuccessRate => SendDiagnosticsActive ? _actualSendSuccessRate : 0.0f;
    public string FirstFocusSendFaultMessage
    {
        get
        {
            lock (_focusFaultLock)
            {
                return _firstFocusSendFaultMessage;
            }
        }
    }
    public string LastFocusSendFaultMessage
    {
        get
        {
            lock (_focusFaultLock)
            {
                return _lastFocusSendFaultMessage;
            }
        }
    }
    public string LastFocusSendFaultType
    {
        get
        {
            lock (_focusFaultLock)
            {
                return _lastFocusSendFaultType;
            }
        }
    }
    public int SendGeneration => _sendGeneration;
    public long LatestEnqueuedSeq => Interlocked.Read(ref _latestEnqueuedSeq);
    public long LatestCompletedSeq => Interlocked.Read(ref _latestCompletedSeq);
    public string SendModeName => sendMode.ToString();
    public string PresetName => preset.ToString();
    public string ThetaModeName => thetaMode.ToString();
    public string PointSpacingModeName => pointSpacingMode.ToString();
    public bool ResendStaticEveryLoop => resendStaticEveryLoop;
    public double RequestedPointRate => (double)Mathf.Max(Frequency, 1) * Mathf.Max(PointsPerCycle, 1);
    public float CurrentVirtualContactX => _currentVirtualContactX;
    public float CurrentAlpha => _currentAlpha;
    public float CurrentPhi => _currentPhi;
    public float CurrentPressureNorm => _currentPressureNorm;
    private Vector3 CurrentPositionCenterPosition => new Vector3(_currentPositionCenterX, _currentPositionCenterY, _currentPositionCenterZ);
    private Vector3 CurrentStrengthCenterPosition => new Vector3(_currentStrengthCenterX, _currentStrengthCenterY, _currentStrengthCenterZ);
    private bool SendDiagnosticsActive => enableSendDiagnostics || showRuntimeInfo;
    private string SendModeRuntimeLabel => sendMode == SendMode1C2DExperiment1.NoAwaitFireAndForget
        ? $"NoAwaitFireAndForget ({noAwaitBackend})"
        : "AwaitOrSyncBaseline (sync Send)";

    public void SetStimulusActive(bool active)
    {
        var wasActive = _stimulusActive;
        if (wasActive != active)
        {
            Interlocked.Increment(ref _sendGeneration);
        }

        _stimulusActive = active;
        Interlocked.Exchange(ref _timingResetRequested, 1);

        if (!active)
        {
            ClearLatestFocusPending();
            SendStaticSafely(0);
            _currentAmp = 0.0f;
            _displayStrength = 0.0f;
        }
    }

    private void Awake()
    {
        if (applyPresetOnStart && preset != ComparePreset1C2DExperiment1.Manual)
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
            SendStaticSafely(0);
            Debug.Log($"Experiment1 one-curve curvature initialized. preset={preset}, sendMode={SendModeRuntimeLabel}, requestedPointRate={RequestedPointRate:F1}Hz");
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
            if (managerObj != null) _manager = managerObj.GetComponent<Experiment1Manager1C2D>();
        }

        _lastFrequency = Frequency;
        _lastPointsPerCycle = PointsPerCycle;
        _lastThetaMode = thetaMode;

        _senderCts = new CancellationTokenSource();
        _senderTask = Task.Run(() => SenderLoop(_senderCts.Token));

        _cts = new CancellationTokenSource();
        _hapticTask = Task.Run(() => HapticLoop(_cts.Token));
    }

    private void Update()
    {
        if (preset != _lastAppliedPreset && preset != ComparePreset1C2DExperiment1.Manual)
        {
            ApplyPreset(preset);
        }
        else if (preset == ComparePreset1C2DExperiment1.Manual)
        {
            _lastAppliedPreset = preset;
        }

        if (_manager == null) return;

        SyncManagerParameters();
        UpdateFingerInput();
        HandleTimingConfigurationChanges();
        if (SendDiagnosticsActive)
        {
            UpdateActualSendSuccessRate();
        }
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
        Interlocked.Increment(ref _sendGeneration);
        _stimulusActive = false;
        ClearLatestFocusPending();

        try
        {
            _cts?.Cancel();
            _senderCts?.Cancel();
            _latestFocusReady.Set();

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

            if (_senderTask != null)
            {
                try
                {
                    _senderTask.Wait(300);
                }
                catch (AggregateException)
                {
                    // Cancellation is expected during shutdown.
                }
            }

            if (_autd != null)
            {
                SendStaticSafely(0);
                lock (_autdSendLock)
                {
                    _autd.Dispose();
                    _autd = null;
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Experiment1 one-curve curvature shutdown encountered an error: {e.Message}");
        }

        FlushLogToCsvIfNeeded();
    }

    private void ApplyPreset(ComparePreset1C2DExperiment1 targetPreset)
    {
        switch (targetPreset)
        {
            case ComparePreset1C2DExperiment1.AwaitLike90Hz:
                Frequency = 4;
                PointsPerCycle = 16;
                LMRadius = 0.003f;
                sendMode = SendMode1C2DExperiment1.AwaitOrSyncBaseline;
                thetaMode = Experiment1ThetaMode1C2D.SampleIndex;
                pointSpacingMode = Experiment1PointSpacingMode1C2D.SpatialUniform;
                resendStaticEveryLoop = false;
                break;
            case ComparePreset1C2DExperiment1.NoAwait500Hz:
                Frequency = 5;
                PointsPerCycle = 100;
                LMRadius = 0.003f;
                sendMode = SendMode1C2DExperiment1.NoAwaitFireAndForget;
                thetaMode = Experiment1ThetaMode1C2D.SampleIndex;
                pointSpacingMode = Experiment1PointSpacingMode1C2D.SpatialUniform;
                resendStaticEveryLoop = false;
                break;
            case ComparePreset1C2DExperiment1.Manual:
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
        _thetaMax = _manager.ThetaMax;
        var planeYZ = _manager.PlaneYZ;
        _planeX = planeYZ.x;
        _planeY = planeYZ.y;
        _planeZ = planeYZ.z;
        _flagLM = _manager.FlagLM;
        _gap = _manager.Gap;
        _curveHeightDepth = _manager.CurveHeightDepth;
        _geometryValid = _manager.IsGeometryValid ? 1 : 0;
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
                    _actualEnqueueRate = 0.0f;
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

                var alpha = _delay;
                var halfWidth = _halfCurveLength;
                var fRad = _fingerRadius;
                var cRad = _curveRadius;
                var thetaMax = _thetaMax;
                var planeYZ = new Vector3(_planeX, _planeY, _planeZ);
                var mode = _flagLM;

                var virtualContactX = alpha * fX;
                var phi = 0.0f;
                var pressureNorm = 0.0f;
                var active = _stimulusActive &&
                             _geometryValid == 1 &&
                             alpha > 0.0f &&
                             alpha < 1.0f &&
                             halfWidth > 0.0f &&
                             cRad > 0.0f &&
                             thetaMax > 0.0f &&
                             Mathf.Abs(virtualContactX) <= halfWidth;

                var centerPos = new Vector3(fX, 0.0f, 0.0f) + planeYZ;
                var positionCenterPos = centerPos;
                var strengthCenterPos = new Vector3(fX, 0.0f, 0.0f) + planeYZ;
                var usesPositionComponent = false;
                var usesStrengthComponent = false;
                var amp = 0.0f;

                if (active)
                {
                    var relX = fX - virtualContactX;
                    var root = Mathf.Sqrt(Mathf.Max(0.0f, fRad * fRad - relX * relX));
                    var focusY = fRad - root;

                    positionCenterPos = new Vector3(virtualContactX, focusY, 0.0f) + planeYZ;
                    strengthCenterPos = new Vector3(fX, 0.0f, 0.0f) + planeYZ;
                    phi = Mathf.Asin(Mathf.Clamp(virtualContactX / cRad, -1.0f, 1.0f));
                    pressureNorm = Mathf.Clamp01(1.0f - Mathf.Abs(phi) / Mathf.Max(thetaMax, 0.000001f));

                    switch (mode)
                    {
                        case 1:
                            centerPos = strengthCenterPos;
                            amp = Mathf.Sqrt(pressureNorm);
                            usesPositionComponent = false;
                            usesStrengthComponent = true;
                            _displayStrength = amp;
                            break;
                        case 0:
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
                    _displayStrength = 0.0f;
                }

                var finalPos = centerPos + new Vector3(0.0f, 0.0f, lmOffsetZ);
                var enqueuedThisLoop = 0;

                if (_stimulusActive && amp > 0.0f)
                {
                    if (resendStaticEveryLoop)
                    {
                        SendStaticSafely(255);
                    }
                    else if (!_isStaticEnabled)
                    {
                        SendStaticSafely(255);
                    }

                    var intensityByte = (byte)Mathf.Clamp(Mathf.RoundToInt(amp * 255.0f), 0, 255);
                    var option = new FocusOption { Intensity = new EmitIntensity(intensityByte) };
                    EnqueueFocusSend(finalPos, option);
                    enqueuedThisLoop = 1;
                }
                else if (_isStaticEnabled)
                {
                    SendStaticSafely(0);
                }

                _currentCenterX = centerPos.x;
                _currentCenterY = centerPos.y;
                _currentCenterZ = centerPos.z;
                _currentFinalX = finalPos.x;
                _currentFinalY = finalPos.y;
                _currentFinalZ = finalPos.z;
                _currentLocalPositionFocusX = virtualContactX;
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
                _currentVirtualContactX = virtualContactX;
                _currentAlpha = alpha;
                _currentPhi = phi;
                _currentPressureNorm = pressureNorm;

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
            Debug.LogError($"Experiment1 one-curve curvature loop failed: {e.Message}");
        }
    }

    private void EnqueueFocusSend(Vector3 finalPos, FocusOption option)
    {
        var focus = new Focus(finalPos, option);
        switch (sendMode)
        {
            case SendMode1C2DExperiment1.NoAwaitFireAndForget:
                if (noAwaitBackend == NoAwaitBackend1C2DExperiment1.LatestOnlySingleSender)
                {
                    EnqueueLatestOnlyFocus(focus);
                    break;
                }

                if (dropFocusSendsWhenInactive && !_stimulusActive)
                {
                    Interlocked.Increment(ref _droppedFocusSends);
                    return;
                }

                var sendGeneration = _sendGeneration;
                var seq = Interlocked.Increment(ref _latestEnqueuedSeq);
                var queued = Interlocked.Increment(ref _queuedFocusSends);
                UpdateMaxQueuedFocusSends(queued);

                _ = Task.Run(() =>
                {
                    try
                    {
                        if (dropFocusSendsWhenInactive &&
                            (!_stimulusActive || sendGeneration != _sendGeneration))
                        {
                            Interlocked.Increment(ref _droppedFocusSends);
                            return;
                        }

                        _autd?.Send(focus);
                        Interlocked.Increment(ref _completedFocusSends);
                        Interlocked.Exchange(ref _latestCompletedSeq, seq);
                    }
                    catch (Exception e)
                    {
                        // Fire-and-forget mode intentionally does not await each send completion.
                        Interlocked.Increment(ref _faultedFocusSends);
                        if (enableSendDiagnostics)
                        {
                            RecordFocusSendFault(e);
                        }
                    }
                    finally
                    {
                        Interlocked.Decrement(ref _queuedFocusSends);
                    }
                });
                break;
            case SendMode1C2DExperiment1.AwaitOrSyncBaseline:
            default:
                lock (_autdSendLock)
                {
                    _autd?.Send(focus);
                }
                break;
        }
    }

    private void EnqueueLatestOnlyFocus(Focus focus)
    {
        if (dropFocusSendsWhenInactive && !_stimulusActive)
        {
            Interlocked.Increment(ref _droppedFocusSends);
            return;
        }

        var sendGeneration = _sendGeneration;
        var seq = Interlocked.Increment(ref _latestEnqueuedSeq);

        lock (_latestFocusLock)
        {
            if (_latestFocusPending)
            {
                if (SendDiagnosticsActive)
                {
                    Interlocked.Increment(ref _overwrittenFocusSends);
                }
            }
            else
            {
                var queued = Interlocked.Increment(ref _queuedFocusSends);
                UpdateMaxQueuedFocusSends(queued);
            }

            _latestFocus = focus;
            _latestFocusGeneration = sendGeneration;
            _latestFocusSeq = seq;
            _latestFocusPending = true;
        }

        _latestFocusReady.Set();
    }

    private void SenderLoop(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            Focus focusToSend = default;
            var generation = 0;
            long seq = 0;
            var hasWork = false;

            lock (_latestFocusLock)
            {
                if (_latestFocusPending)
                {
                    focusToSend = _latestFocus;
                    generation = _latestFocusGeneration;
                    seq = _latestFocusSeq;
                    _latestFocusPending = false;
                    Interlocked.Decrement(ref _queuedFocusSends);
                    hasWork = true;
                }
            }

            if (!hasWork)
            {
                _latestFocusReady.WaitOne(1);
                continue;
            }

            try
            {
                if (dropFocusSendsWhenInactive &&
                    (!_stimulusActive || generation != _sendGeneration))
                {
                    Interlocked.Increment(ref _droppedFocusSends);
                    continue;
                }

                lock (_autdSendLock)
                {
                    if (dropFocusSendsWhenInactive &&
                        (!_stimulusActive || generation != _sendGeneration))
                    {
                        Interlocked.Increment(ref _droppedFocusSends);
                        continue;
                    }

                    _autd?.Send(focusToSend);
                }

                Interlocked.Increment(ref _completedFocusSends);
                Interlocked.Exchange(ref _latestCompletedSeq, seq);
            }
            catch (Exception e)
            {
                Interlocked.Increment(ref _faultedFocusSends);
                if (enableSendDiagnostics)
                {
                    RecordFocusSendFault(e);
                }
            }
        }
    }

    private void ClearLatestFocusPending()
    {
        lock (_latestFocusLock)
        {
            if (!_latestFocusPending)
            {
                return;
            }

            _latestFocusPending = false;
            Interlocked.Decrement(ref _queuedFocusSends);
        }
    }

    private void RecordFocusSendFault(Exception exception)
    {
        var message = exception != null ? exception.Message : string.Empty;
        var type = exception != null ? exception.GetType().Name : string.Empty;

        lock (_focusFaultLock)
        {
            if (string.IsNullOrEmpty(_firstFocusSendFaultMessage))
            {
                _firstFocusSendFaultMessage = message;
            }

            _lastFocusSendFaultMessage = message;
            _lastFocusSendFaultType = type;
        }
    }

    private void UpdateActualSendSuccessRate()
    {
        var now = Time.realtimeSinceStartup;
        if (_lastSendSuccessRateRealtime <= 0.0f)
        {
            _lastSendSuccessRateRealtime = now;
            _lastSendSuccessRateCompleted = CompletedFocusSends;
            _actualSendSuccessRate = 0.0f;
            return;
        }

        var elapsed = now - _lastSendSuccessRateRealtime;
        if (elapsed < 0.25f)
        {
            return;
        }

        var completed = CompletedFocusSends;
        _actualSendSuccessRate = Mathf.Max(0.0f, (completed - _lastSendSuccessRateCompleted) / Mathf.Max(0.0001f, elapsed));
        _lastSendSuccessRateCompleted = completed;
        _lastSendSuccessRateRealtime = now;
    }

    private void UpdateMaxQueuedFocusSends(int observed)
    {
        int current;
        while (observed > (current = Volatile.Read(ref _maxQueuedFocusSends)))
        {
            if (Interlocked.CompareExchange(ref _maxQueuedFocusSends, observed, current) == current)
            {
                break;
            }
        }
    }

    private void SendStaticSafely(int intensity)
    {
        try
        {
            var intensityByte = (byte)Mathf.Clamp(intensity, 0, 255);

            if (noAwaitBackend == NoAwaitBackend1C2DExperiment1.LatestOnlySingleSender && intensityByte == 0)
            {
                ClearLatestFocusPending();
            }

            lock (_autdSendLock)
            {
                _autd?.Send(new Static(intensityByte));
            }

            _isStaticEnabled = intensityByte > 0;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Experiment1 Static({intensity}) send failed: {e.Message}");
        }
    }

    private float ComputeThetaForLoop(int freq, int points, double currentTimeMs, ref long sampleIndex)
    {
        switch (thetaMode)
        {
            case Experiment1ThetaMode1C2D.SampleIndex:
                var indexInCycle = sampleIndex % points;
                sampleIndex++;
                return (float)(2.0 * Math.PI * indexInCycle / points);
            case Experiment1ThetaMode1C2D.WallClock:
            default:
                var t = currentTimeMs / 1000.0;
                return (float)(2.0 * Math.PI * freq * t);
        }
    }

    private static float ComputeLmOffsetZ(float theta, float lmRadius, Experiment1PointSpacingMode1C2D spacingMode)
    {
        switch (spacingMode)
        {
            case Experiment1PointSpacingMode1C2D.SpatialUniform:
                return ComputeSpatialUniformLmOffsetZ(theta, lmRadius);
            case Experiment1PointSpacingMode1C2D.AngularUniform:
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
            case 1: textMethod.text = $"Strength WTheta: {strVal}%"; break;
            case 0:
            default:
                textMethod.text = "Position WTheta";
                break;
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
            var outputDir = Path.Combine(GetProjectRootPath(), "_outputs", "experiment1-onecurve-curvature-runtime");
            Directory.CreateDirectory(outputDir);

            var timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
            var fullPath = Path.Combine(outputDir, $"{timestamp}_experiment1_onecurve_curvature_runtime.csv");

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
            Debug.Log($"Experiment1 one-curve curvature CSV saved: {fullPath}");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Failed to save Experiment1 one-curve curvature CSV: {e.Message}");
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

        GUI.Box(new Rect(12, 12, 900, 430), GUIContent.none);
        GUI.Label(new Rect(24, 22, 876, 406), BuildRuntimeInfoText(), _runtimeInfoStyle);
    }

    private string BuildRuntimeInfoText()
    {
        var builder = new StringBuilder(512);
        builder.AppendLine("Scene: Experiment1_OneCurveCurvature");
        builder.AppendLine($"StimulusActive={_stimulusActive}  AUTDReady={(_autd != null)}");
        builder.AppendLine($"Preset={preset}  SendMode={SendModeRuntimeLabel}");
        builder.AppendLine($"noAwaitBackend={noAwaitBackend}  dropFocusSendsWhenInactive={dropFocusSendsWhenInactive}  enableSendDiagnostics={enableSendDiagnostics}  sendGeneration={_sendGeneration}");
        builder.AppendLine($"latestOnlyPending={LatestOnlyPending}  overwrittenFocusSends={OverwrittenFocusSends}");
        builder.AppendLine($"queuedFocusSends={QueuedFocusSends}  completedFocusSends={CompletedFocusSends}  droppedFocusSends={DroppedFocusSends}");
        builder.AppendLine($"faultedFocusSends={FaultedFocusSends}  maxQueuedFocusSends={MaxQueuedFocusSends}");
        builder.AppendLine($"latestEnqueuedSeq={LatestEnqueuedSeq}  latestCompletedSeq={LatestCompletedSeq}");
        builder.AppendLine($"Frequency={Frequency}Hz  PointsPerCycle={PointsPerCycle}  LMRadius={LMRadius:F4}m");
        builder.AppendLine($"requestedPointRate={RequestedPointRate:F1}Hz  actualLoopRate={_actualLoopRate:F1}Hz  actualEnqueueRate={_actualEnqueueRate:F1}Hz");
        builder.AppendLine($"actualSendSuccessRate={_actualSendSuccessRate:F1}Hz");
        if (enableSendDiagnostics)
        {
            builder.AppendLine($"firstFocusSendFaultMessage={FirstFocusSendFaultMessage}");
            builder.AppendLine($"lastFocusSendFaultType={LastFocusSendFaultType}  lastFocusSendFaultMessage={LastFocusSendFaultMessage}");
        }
        builder.AppendLine($"effectiveLmFrequencyHz={_effectiveLmFrequencyHz:F3}  thetaMode={thetaMode}  pointSpacingMode={pointSpacingMode}");
        builder.AppendLine($"resendStaticEveryLoop={resendStaticEveryLoop}  useFixedFingerX={useFixedFingerX}  fixedFingerX={fixedFingerX:F4}m");
        builder.AppendLine($"W={_halfCurveLength * 2000.0f:F1}mm  thetaMax={_thetaMax * Mathf.Rad2Deg:F1}deg  r_c={_curveRadius * 1000.0f:F2}mm  h={_curveHeightDepth * 1000.0f:F2}mm");
        builder.AppendLine($"usesPositionComponent={(_currentUsesPositionComponent == 1)}  usesStrengthComponent={(_currentUsesStrengthComponent == 1)}");
        builder.AppendLine($"fingerX={_currentFingerX:F4}m  virtualContactX={_currentVirtualContactX:F4}m  alpha={_currentAlpha:F4}  loopDt={_actualLoopDtMs:F3}ms");
        builder.AppendLine($"phi={_currentPhi * Mathf.Rad2Deg:F2}deg  pressureNorm={_currentPressureNorm:F3}");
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
