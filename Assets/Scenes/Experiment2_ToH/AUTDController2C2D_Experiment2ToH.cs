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

public enum SendMode2C2DExperiment2ToH
{
    AwaitOrSyncBaseline,
    NoAwaitFireAndForget
}

public enum NoAwaitBackend2C2DExperiment2ToH
{
    TaskRunPerPoint,
    LatestOnlySingleSender
}

public enum Experiment2ToHThetaMode2C2D
{
    WallClock,
    SampleIndex
}

public enum Experiment2ToHPointSpacingMode2C2D
{
    AngularUniform,
    SpatialUniform
}

public class AUTDController2C2D_Experiment2ToH : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Experiment2ToHManager2C2D _manager;
    [SerializeField] private TextMeshProUGUI textMethod;
    [SerializeField] private TextMeshProUGUI textDebug;
    [SerializeField] private GameObject focusVisualizer;

    [Header("Input Settings")]
    [SerializeField] private float touchFrameWidth = 0.3465f;
    [SerializeField] private bool useFixedFingerX = false;
    [SerializeField] private float fixedFingerX = 0.0f;

    [Header("Send Mode")]
    [SerializeField] private SendMode2C2DExperiment2ToH sendMode = SendMode2C2DExperiment2ToH.NoAwaitFireAndForget;
    [SerializeField] private bool openAutdOnStart = true;
    [SerializeField] private bool enableManualDebugControls = false;
    [SerializeField] private bool allowKeyboardAutdOpen = true;
    [SerializeField] private KeyCode openAutdKey = KeyCode.O;
    [SerializeField] private NoAwaitBackend2C2DExperiment2ToH noAwaitBackend = NoAwaitBackend2C2DExperiment2ToH.LatestOnlySingleSender;
    [SerializeField] private bool dropFocusSendsWhenInactive = true;

    [Header("Haptic Settings (STM)")]
    [Range(1, 100)] public int Frequency = 5;
    [Range(4, 200)] public int PointsPerCycle = 100;
    [Range(0.001f, 0.01f)] public float LMRadius = 0.003f;

    [SerializeField] private Experiment2ToHThetaMode2C2D thetaMode = Experiment2ToHThetaMode2C2D.SampleIndex;
    [SerializeField] private Experiment2ToHPointSpacingMode2C2D pointSpacingMode = Experiment2ToHPointSpacingMode2C2D.SpatialUniform;
    [SerializeField] private bool resendStaticEveryLoop = false;

    [Header("Runtime Info")]
    [SerializeField] private bool showRuntimeInfo = false;
    [SerializeField] private bool enableSendDiagnostics = false;

    private volatile float _currentFingerX;
    private volatile float _curveDistance;
    private volatile float _currentCurveCenterX;
    private volatile float _currentLocalFingerX;
    private volatile float _currentLocalSurfaceX;
    private volatile float _currentSurfaceX;
    private volatile float _delay;
    private volatile float _halfStimulusWidth;
    private volatile float _curveRadius;
    private volatile float _curveHeightDepth;
    private volatile float _fingerRadius;
    private volatile float _thetaMax;
    private volatile float _dArc;
    private volatile float _dLat;
    private volatile float _actualFingerTravelWidth;
    private volatile float _gap;
    private volatile float _kappa;
    private volatile int _flagLM;
    private volatile int _geometryValid;
    private volatile float _planeX;
    private volatile float _planeY;
    private volatile float _planeZ;

    private volatile float _currentCenterX;
    private volatile float _currentCenterY;
    private volatile float _currentCenterZ;
    private volatile float _currentFinalX;
    private volatile float _currentFinalY;
    private volatile float _currentFinalZ;
    private volatile float _currentAmp;
    private volatile float _currentPhi;
    private volatile float _currentPressureNorm;
    private volatile float _currentTheta;
    private volatile float _interLoopDtMs;
    private volatile float _actualLoopRate;
    private volatile float _actualEnqueueRate;
    private volatile float _effectiveLmFrequencyHz;
    private volatile bool _isStaticEnabled;
    private volatile bool _stimulusActive;

    private Controller<AUTD3Sharp.Link.TwinCAT> _autd;
    private CancellationTokenSource _cts;
    private Task _hapticTask;
    private bool _autdOpenAttempted;
    private bool _shutdownRequested;
    private string _lastAutdOpenError = string.Empty;
    private readonly object _autdSendLock = new();
    private readonly object _latestFocusLock = new();
    private readonly object _focusFaultLock = new();
    private readonly AutoResetEvent _latestFocusReady = new(false);
    private Focus _latestFocus;
    private int _latestFocusGeneration;
    private long _latestFocusSeq;
    private bool _latestFocusPending;
    private CancellationTokenSource _senderCts;
    private Task _senderTask;

    private volatile int _timingResetRequested;
    private volatile int _sendGeneration;
    private int _lastFrequency;
    private int _lastPointsPerCycle;
    private Experiment2ToHThetaMode2C2D _lastThetaMode;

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

    private GUIStyle _runtimeInfoStyle;

    public Vector3 CurrentTargetPosition => CurrentCenterPosition;
    public Vector3 CurrentCenterPosition => new Vector3(_currentCenterX, _currentCenterY, _currentCenterZ);
    public Vector3 CurrentFinalPosition => new Vector3(_currentFinalX, _currentFinalY, _currentFinalZ);
    public float CurrentFingerX => _currentFingerX;
    public float CurrentCurveDistance => _curveDistance;
    public float CurrentCurveCenterX => _currentCurveCenterX;
    public float CurrentLocalFingerX => _currentLocalFingerX;
    public float CurrentLocalSurfaceX => _currentLocalSurfaceX;
    public float CurrentSurfaceX => _currentSurfaceX;
    public float CurrentVirtualContactX => _currentSurfaceX;
    public float CurrentLeftCenterX => -_curveDistance * 0.5f;
    public float CurrentRightCenterX => _curveDistance * 0.5f;
    public string SelectedBumpSide => _currentFingerX < 0.0f ? "Left" : "Right";
    public float CurrentFocusX => _currentFinalX;
    public float CurrentFocusY => _currentFinalY;
    public float CurrentFocusZ => _currentFinalZ;
    public float CurrentCenterFocusX => _currentCenterX;
    public float CurrentCenterFocusY => _currentCenterY;
    public float CurrentCenterFocusZ => _currentCenterZ;
    public float CurrentAlpha => _delay;
    public float CurrentIntensity => _currentAmp;
    public float CurrentPhi => _currentPhi;
    public float CurrentPressureNorm => _currentPressureNorm;
    public float ActualLoopRate => _actualLoopRate;
    public float ActualEnqueueRate => _actualEnqueueRate;
    public float EffectiveLmFrequencyHz => _effectiveLmFrequencyHz;
    public bool IsStimulusActive => _stimulusActive;
    public bool IsFocusOutputActive => _currentAmp > 0.0f;
    public bool IsAutdReady => _autd != null;
    public bool IsStaticEnabled => _isStaticEnabled;
    public int QueuedFocusSends => Volatile.Read(ref _queuedFocusSends);
    public int CompletedFocusSends => Volatile.Read(ref _completedFocusSends);
    public int DroppedFocusSends => Volatile.Read(ref _droppedFocusSends);
    public int FaultedFocusSends => Volatile.Read(ref _faultedFocusSends);
    public int MaxQueuedFocusSends => Volatile.Read(ref _maxQueuedFocusSends);
    public NoAwaitBackend2C2DExperiment2ToH NoAwaitBackend => noAwaitBackend;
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
    public string ThetaModeName => thetaMode.ToString();
    public string PointSpacingModeName => pointSpacingMode.ToString();
    public bool DropFocusSendsWhenInactive => dropFocusSendsWhenInactive;
    public bool ResendStaticEveryLoop => resendStaticEveryLoop;
    public bool OpenAutdOnStart => openAutdOnStart;
    public bool KeyboardAutdOpenEnabled => enableManualDebugControls && allowKeyboardAutdOpen;
    public string LastAutdOpenError => _lastAutdOpenError;
    public bool MatchBaseNoAwaitSendBehavior => true;
    public bool SendLockUsedInNoAwait => noAwaitBackend == NoAwaitBackend2C2DExperiment2ToH.LatestOnlySingleSender;
    public double RequestedPointRate => (double)Mathf.Max(Frequency, 1) * Mathf.Max(PointsPerCycle, 1);
    public string SendModeRuntimeDescription => SendModeRuntimeLabel;
    private bool SendDiagnosticsActive => enableSendDiagnostics || showRuntimeInfo;
    private string SendModeRuntimeLabel => sendMode == SendMode2C2DExperiment2ToH.NoAwaitFireAndForget
        ? $"NoAwaitFireAndForget ({noAwaitBackend})"
        : "AwaitOrSyncBaseline (sync Send)";

    public void SetStimulusActive(bool active)
    {
        var changed = _stimulusActive != active;
        _stimulusActive = active;
        Interlocked.Exchange(ref _timingResetRequested, 1);

        if (changed)
        {
            Interlocked.Increment(ref _sendGeneration);
        }

        if (active && _autd == null)
        {
            Debug.LogWarning("Experiment2_ToH stimulus activated but AUTD is not open. Check openAutdOnStart or AUTD/TwinCAT connection.");
        }

        if (!active)
        {
            ClearLatestFocusPending();
            _currentAmp = 0.0f;
            _currentPressureNorm = 0.0f;
            SendStaticSafely(0);
        }
    }

    public void OpenAutd()
    {
        TryOpenAutd(true);
        StartSenderLoopIfNeeded();
        StartHapticLoopIfReady();
    }

    private void Awake()
    {
        if (openAutdOnStart)
        {
            TryOpenAutd(false);
        }
    }

    private void Start()
    {
        if (_manager == null)
        {
            _manager = FindObjectOfType<Experiment2ToHManager2C2D>();
        }

        SyncManagerParameters();
        _lastFrequency = Frequency;
        _lastPointsPerCycle = PointsPerCycle;
        _lastThetaMode = thetaMode;
        StartSenderLoopIfNeeded();
        StartHapticLoopIfReady();
        SetStimulusActive(false);
    }

    private void Update()
    {
        if (openAutdOnStart && !_autdOpenAttempted && _autd == null && !_shutdownRequested)
        {
            TryOpenAutd(false);
            StartHapticLoopIfReady();
        }

        if (_manager == null) return;

        if (KeyboardAutdOpenEnabled && openAutdKey != KeyCode.None && Input.GetKeyDown(openAutdKey))
        {
            OpenAutd();
        }

        SyncManagerParameters();
        UpdateFingerInput();
        UpdateSelectedCurveStateForCurrentFinger();
        if (_autd == null || _hapticTask == null || _hapticTask.IsCompleted)
        {
            ComputePreviewOutputForMainThread();
        }

        HandleTimingConfigurationChanges();
        if (SendDiagnosticsActive)
        {
            UpdateActualSendSuccessRate();
        }
        UpdateDisplayText();
        UpdateDebugText();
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

    private void TryOpenAutd(bool explicitRequest)
    {
        if (_autd != null) return;
        if (_autdOpenAttempted && !explicitRequest) return;
        _autdOpenAttempted = true;

        try
        {
            var deviceObjects = FindObjectsByType<AUTD3Device>(FindObjectsSortMode.InstanceID)
                .OrderBy(obj => obj.ID)
                .ToArray();

            if (deviceObjects.Length == 0)
            {
                _lastAutdOpenError = "No AUTD3Device objects were found.";
                Debug.LogWarning($"Experiment2_ToH AUTD open skipped: {_lastAutdOpenError}");
                return;
            }

            var devices = deviceObjects
                .Select(obj => new AUTD3(pos: obj.transform.position, rot: obj.transform.rotation));

            _autd = Controller.Open(devices, new AUTD3Sharp.Link.TwinCAT());
            SendStaticSafely(0);
            _lastAutdOpenError = string.Empty;
            Debug.Log($"Experiment2_ToH AUTD opened. sendMode={SendModeRuntimeLabel}, requestedPointRate={RequestedPointRate:F1}Hz, devices={deviceObjects.Length}");
        }
        catch (Exception e)
        {
            _lastAutdOpenError = e.Message;
            Debug.LogWarning($"Experiment2_ToH AUTD open skipped/failed: {_lastAutdOpenError}");
            _autd = null;
            _isStaticEnabled = false;
        }
    }

    private void StartHapticLoopIfReady()
    {
        if (_autd == null || _shutdownRequested) return;
        if (_hapticTask != null && !_hapticTask.IsCompleted) return;

        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        _hapticTask = Task.Run(() => HapticLoop(_cts.Token));
    }

    private void StartSenderLoopIfNeeded()
    {
        if (_shutdownRequested) return;
        if (_senderTask != null && !_senderTask.IsCompleted) return;

        _senderCts?.Dispose();
        _senderCts = new CancellationTokenSource();
        _senderTask = Task.Run(() => SenderLoop(_senderCts.Token));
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

            SendStaticSafely(0);
            lock (_autdSendLock)
            {
                _autd?.Dispose();
                _autd = null;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Experiment2_ToH shutdown encountered an error: {e.Message}");
        }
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
        _currentFingerX = rawFingerX + _manager.Gap;
    }

    private void SyncManagerParameters()
    {
        if (_manager == null) return;

        _delay = _manager.Delay;
        _halfStimulusWidth = _manager.HalfStimulusWidth;
        _curveRadius = _manager.CurveRadius;
        _curveHeightDepth = _manager.CurveHeightDepth;
        _fingerRadius = _manager.FingerRadius;
        _thetaMax = _manager.ThetaMax;
        _dArc = _manager.DArc;
        _dLat = _manager.DLat;
        _actualFingerTravelWidth = _manager.ActualFingerTravelWidth;
        _flagLM = _manager.FlagLM;
        _gap = _manager.Gap;
        _curveDistance = _manager.CurveDistance;
        _kappa = _manager.Kappa;
        _geometryValid = _manager.IsGeometryValid ? 1 : 0;

        var planeYZ = _manager.PlaneYZ;
        _planeX = planeYZ.x;
        _planeY = planeYZ.y;
        _planeZ = planeYZ.z;
    }

    private void UpdateSelectedCurveStateForCurrentFinger()
    {
        var curveCenterX = _currentFingerX < 0.0f
            ? -_curveDistance * 0.5f
            : _curveDistance * 0.5f;
        var localFingerX = _currentFingerX - curveCenterX;
        var localSurfaceX = _delay * localFingerX;
        var surfaceX = curveCenterX + localSurfaceX;

        _currentCurveCenterX = curveCenterX;
        _currentLocalFingerX = localFingerX;
        _currentLocalSurfaceX = localSurfaceX;
        _currentSurfaceX = surfaceX;
    }

    private void ComputePreviewOutputForMainThread()
    {
        var centerPos = new Vector3(_currentFingerX, 0.0f, 0.0f) + new Vector3(_planeX, _planeY, _planeZ);
        var phi = 0.0f;
        var pressureNorm = 0.0f;
        var amp = 0.0f;
        var active = _stimulusActive &&
                     _geometryValid == 1 &&
                     _delay > 0.0f &&
                     _delay < 1.0f &&
                     _halfStimulusWidth > 0.0f &&
                     _curveRadius > 0.0f &&
                     _thetaMax > 0.0f &&
                     Mathf.Abs(_currentLocalSurfaceX) <= _halfStimulusWidth;

        if (active)
        {
            var relX = _currentFingerX - _currentSurfaceX;
            var root = Mathf.Sqrt(Mathf.Max(0.0f, _fingerRadius * _fingerRadius - relX * relX));
            var focusY = _fingerRadius - root;
            var planeYZ = new Vector3(_planeX, _planeY, _planeZ);
            var positionCenterPos = new Vector3(_currentSurfaceX, focusY, 0.0f) + planeYZ;
            var strengthCenterPos = new Vector3(_currentFingerX, 0.0f, 0.0f) + planeYZ;

            if (_flagLM == 1)
            {
                centerPos = strengthCenterPos;
                phi = Mathf.Asin(Mathf.Clamp(_currentLocalSurfaceX / _curveRadius, -1.0f, 1.0f));
                pressureNorm = Mathf.Clamp01(1.0f - Mathf.Abs(phi) / Mathf.Max(_thetaMax, 0.000001f));
                amp = Mathf.Sqrt(pressureNorm);
            }
            else
            {
                centerPos = positionCenterPos;
                pressureNorm = 1.0f;
                amp = 1.0f;
            }
        }

        var theta = 2.0f * Mathf.PI * Mathf.Repeat(Time.realtimeSinceStartup * Mathf.Max(Frequency, 1), 1.0f);
        var finalPos = centerPos + new Vector3(0.0f, 0.0f, ComputeLmOffsetZ(theta, LMRadius, pointSpacingMode));

        _currentCenterX = centerPos.x;
        _currentCenterY = centerPos.y;
        _currentCenterZ = centerPos.z;
        _currentFinalX = finalPos.x;
        _currentFinalY = finalPos.y;
        _currentFinalZ = finalPos.z;
        _currentAmp = amp;
        _currentPhi = phi;
        _currentPressureNorm = pressureNorm;
        _currentTheta = theta;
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
                }

                var freq = Mathf.Max(Frequency, 1);
                var points = Mathf.Max(PointsPerCycle, 1);
                var updateIntervalMs = 1000.0 / (freq * points);

                while (!token.IsCancellationRequested && stopwatch.Elapsed.TotalMilliseconds < nextUpdateTimeMs)
                {
                    Thread.SpinWait(100);
                }

                var loopStartMs = stopwatch.Elapsed.TotalMilliseconds;
                var interLoopDtMs = previousLoopStartMs < 0.0 ? 0.0f : (float)(loopStartMs - previousLoopStartMs);
                previousLoopStartMs = loopStartMs;

                nextUpdateTimeMs += updateIntervalMs;
                if (loopStartMs > nextUpdateTimeMs + 20.0)
                {
                    nextUpdateTimeMs = loopStartMs + updateIntervalMs;
                }

                var lmTheta = ComputeThetaForLoop(freq, points, loopStartMs, ref sampleIndex);
                var lmOffsetZ = ComputeLmOffsetZ(lmTheta, LMRadius, pointSpacingMode);

                var fingerX = _currentFingerX;
                var alpha = _delay;
                var curveDistance = _curveDistance;
                var halfWidth = _halfStimulusWidth;
                var fingerRadius = _fingerRadius;
                var curveRadius = _curveRadius;
                var thetaMax = _thetaMax;
                var curveCenterX = fingerX < 0.0f
                    ? -curveDistance * 0.5f
                    : curveDistance * 0.5f;
                var localFingerX = fingerX - curveCenterX;
                var localSurfaceX = alpha * localFingerX;
                var surfaceX = curveCenterX + localSurfaceX;
                var planeYZ = new Vector3(_planeX, _planeY, _planeZ);
                var mode = _flagLM;

                var centerPos = new Vector3(fingerX, 0.0f, 0.0f) + planeYZ;
                var phi = 0.0f;
                var pressureNorm = 0.0f;
                var amp = 0.0f;
                var active = _stimulusActive &&
                             _geometryValid == 1 &&
                             alpha > 0.0f &&
                             alpha < 1.0f &&
                             halfWidth > 0.0f &&
                             curveRadius > 0.0f &&
                             thetaMax > 0.0f &&
                             Mathf.Abs(localSurfaceX) <= halfWidth;

                if (active)
                {
                    var relX = fingerX - surfaceX;
                    var root = Mathf.Sqrt(Mathf.Max(0.0f, fingerRadius * fingerRadius - relX * relX));
                    var focusY = fingerRadius - root;
                    var positionCenterPos = new Vector3(surfaceX, focusY, 0.0f) + planeYZ;
                    var strengthCenterPos = new Vector3(fingerX, 0.0f, 0.0f) + planeYZ;

                    if (mode == 1)
                    {
                        centerPos = strengthCenterPos;
                        phi = Mathf.Asin(Mathf.Clamp(localSurfaceX / curveRadius, -1.0f, 1.0f));
                        pressureNorm = Mathf.Clamp01(1.0f - Mathf.Abs(phi) / Mathf.Max(thetaMax, 0.000001f));
                        amp = Mathf.Sqrt(pressureNorm);
                    }
                    else
                    {
                        centerPos = positionCenterPos;
                        pressureNorm = 1.0f;
                        amp = 1.0f;
                    }
                }

                var finalPos = centerPos + new Vector3(0.0f, 0.0f, lmOffsetZ);
                var enqueuedThisLoop = 0;

                if (amp > 0.0f)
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
                    SendFocusSafely(finalPos, option);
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
                _currentAmp = amp;
                _currentPhi = phi;
                _currentPressureNorm = pressureNorm;
                _currentTheta = lmTheta;
                _currentCurveCenterX = curveCenterX;
                _currentLocalFingerX = localFingerX;
                _currentLocalSurfaceX = localSurfaceX;
                _currentSurfaceX = surfaceX;
                _interLoopDtMs = interLoopDtMs;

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
                    _effectiveLmFrequencyHz = thetaMode == Experiment2ToHThetaMode2C2D.SampleIndex
                        ? (points > 0 ? _actualLoopRate / points : 0.0f)
                        : freq;

                    rateWindowStartMs = loopStartMs;
                    rateWindowLoopCount = 0;
                    rateWindowEnqueueCount = 0;
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Experiment2_ToH WTheta loop failed: {e.Message}");
        }
    }

    private void SendFocusSafely(Vector3 finalPos, FocusOption option)
    {
        var focus = new Focus(finalPos, option);
        switch (sendMode)
        {
            case SendMode2C2DExperiment2ToH.NoAwaitFireAndForget:
                if (noAwaitBackend == NoAwaitBackend2C2DExperiment2ToH.LatestOnlySingleSender)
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
            case SendMode2C2DExperiment2ToH.AwaitOrSyncBaseline:
            default:
                if (dropFocusSendsWhenInactive && !_stimulusActive)
                {
                    Interlocked.Increment(ref _droppedFocusSends);
                    return;
                }

                lock (_autdSendLock)
                {
                    _autd?.Send(focus);
                }
                break;
        }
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

    private void SendStaticSafely(int intensity)
    {
        try
        {
            var intensityByte = (byte)Mathf.Clamp(intensity, 0, 255);

            if (_autd == null)
            {
                _isStaticEnabled = false;
                return;
            }

            if (noAwaitBackend == NoAwaitBackend2C2DExperiment2ToH.LatestOnlySingleSender && intensityByte == 0)
            {
                ClearLatestFocusPending();
            }

            lock (_autdSendLock)
            {
                _autd.Send(new Static(intensityByte));
            }

            _isStaticEnabled = intensityByte > 0;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Experiment2_ToH Static({intensity}) send failed: {e.Message}");
        }
    }

    private float ComputeThetaForLoop(int freq, int points, double currentTimeMs, ref long sampleIndex)
    {
        switch (thetaMode)
        {
            case Experiment2ToHThetaMode2C2D.SampleIndex:
                var indexInCycle = sampleIndex % points;
                sampleIndex++;
                return (float)(2.0 * Math.PI * indexInCycle / points);
            case Experiment2ToHThetaMode2C2D.WallClock:
            default:
                var t = currentTimeMs / 1000.0;
                return (float)(2.0 * Math.PI * freq * t);
        }
    }

    private static float ComputeLmOffsetZ(float theta, float lmRadius, Experiment2ToHPointSpacingMode2C2D spacingMode)
    {
        switch (spacingMode)
        {
            case Experiment2ToHPointSpacingMode2C2D.SpatialUniform:
                return ComputeSpatialUniformLmOffsetZ(theta, lmRadius);
            case Experiment2ToHPointSpacingMode2C2D.AngularUniform:
            default:
                return lmRadius * Mathf.Sin(theta);
        }
    }

    private static float ComputeSpatialUniformLmOffsetZ(float theta, float lmRadius)
    {
        if (lmRadius <= 0.0f) return 0.0f;

        var phase01 = Mathf.Repeat(theta / (2.0f * Mathf.PI), 1.0f);
        var path01 = phase01 * 4.0f;

        if (path01 < 1.0f) return lmRadius * path01;
        if (path01 < 2.0f) return lmRadius * (2.0f - path01);
        if (path01 < 3.0f) return -lmRadius * (path01 - 2.0f);
        return -lmRadius * (4.0f - path01);
    }

    private void UpdateDisplayText()
    {
        if (textMethod == null) return;

        if (_flagLM == 1)
        {
            textMethod.text = $"Strength WTheta ToH: {_currentAmp * 100.0f:F0}%";
            return;
        }

        textMethod.text = "Position WTheta ToH";
    }

    private void UpdateDebugText()
    {
        if (textDebug == null) return;
        textDebug.text = BuildRuntimeInfoText();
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
        if (!showRuntimeInfo || textDebug != null) return;

        _runtimeInfoStyle ??= new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            richText = true,
            wordWrap = true
        };

        GUI.Box(new Rect(12, 12, 820, 430), GUIContent.none);
        GUI.Label(new Rect(24, 22, 796, 406), BuildRuntimeInfoText(), _runtimeInfoStyle);
    }

    private string BuildRuntimeInfoText()
    {
        var builder = new StringBuilder(1024);
        builder.AppendLine("Scene: Experiment2_ToH WTheta");
        builder.AppendLine($"StimulusGate={_stimulusActive}  FocusOutput={IsFocusOutputActive}  AUTDReady={(_autd != null)}  StaticOn={_isStaticEnabled}");
        builder.AppendLine($"Method={(_manager != null ? _manager.MethodLabel : "-")}  sendMode={SendModeRuntimeLabel}");
        builder.AppendLine($"noAwaitBackend={noAwaitBackend}  matchBaseNoAwaitSendBehavior={MatchBaseNoAwaitSendBehavior}  sendLockUsedInNoAwait={SendLockUsedInNoAwait}");
        builder.AppendLine($"dropFocusSendsWhenInactive={dropFocusSendsWhenInactive}  enableSendDiagnostics={enableSendDiagnostics}  sendGeneration={_sendGeneration}");
        builder.AppendLine($"latestOnlyPending={LatestOnlyPending}  overwrittenFocusSends={OverwrittenFocusSends}");
        builder.AppendLine($"queuedFocusSends={QueuedFocusSends}  completedFocusSends={CompletedFocusSends}  droppedFocusSends={DroppedFocusSends}  faultedFocusSends={FaultedFocusSends}");
        builder.AppendLine($"latestEnqueuedSeq={LatestEnqueuedSeq}  latestCompletedSeq={LatestCompletedSeq}  maxQueuedFocusSends={MaxQueuedFocusSends}");
        builder.AppendLine($"Frequency={Frequency}Hz  PointsPerCycle={PointsPerCycle}  requestedPointRate={RequestedPointRate:F1}Hz  LMRadius={LMRadius:F4}m");
        builder.AppendLine($"thetaMode={thetaMode}  pointSpacingMode={pointSpacingMode}  resendStaticEveryLoop={resendStaticEveryLoop}");
        builder.AppendLine($"actualLoopRate={_actualLoopRate:F1}Hz  actualEnqueueRate={_actualEnqueueRate:F1}Hz  effectiveLmFrequencyHz={_effectiveLmFrequencyHz:F3}  loopDt={_interLoopDtMs:F3}ms");
        builder.AppendLine($"actualSendSuccessRate={_actualSendSuccessRate:F1}Hz");
        if (enableSendDiagnostics)
        {
            builder.AppendLine($"firstFocusSendFaultMessage={FirstFocusSendFaultMessage}");
            builder.AppendLine($"lastFocusSendFaultType={LastFocusSendFaultType}  lastFocusSendFaultMessage={LastFocusSendFaultMessage}");
        }
        builder.AppendLine($"W={_halfStimulusWidth * 2000.0f:F1}mm  thetaMax={_thetaMax * Mathf.Rad2Deg:F1}deg  d={_curveDistance * 1000.0f:F1}mm");
        builder.AppendLine($"r_c={_curveRadius * 1000.0f:F3}mm  h={_curveHeightDepth * 1000.0f:F3}mm  kappa={_kappa * 0.001f:F5} 1/mm");
        builder.AppendLine($"D_arc={_dArc * 1000.0f:F3}mm  D_lat={_dLat * 1000.0f:F3}mm  alpha={_delay:F4}  actualFingerTravelWidth={_actualFingerTravelWidth * 1000.0f:F3}mm");
        builder.AppendLine($"leftCenterX={CurrentLeftCenterX * 1000.0f:F2}mm  rightCenterX={CurrentRightCenterX * 1000.0f:F2}mm  selectedBumpSide={SelectedBumpSide}");
        builder.AppendLine($"fingerX={_currentFingerX * 1000.0f:F2}mm  curveCenterX={_currentCurveCenterX * 1000.0f:F2}mm");
        builder.AppendLine($"localFingerX={_currentLocalFingerX * 1000.0f:F2}mm  localSurfaceX={_currentLocalSurfaceX * 1000.0f:F2}mm  virtualContactX={_currentSurfaceX * 1000.0f:F2}mm");
        builder.AppendLine($"phi={_currentPhi * Mathf.Rad2Deg:F2}deg  amp={_currentAmp:F3}  pressureNorm={_currentPressureNorm:F3}  lmTheta={_currentTheta:F3}rad");
        builder.AppendLine($"centerFocus={FormatVector(CurrentCenterPosition)}");
        builder.AppendLine($"focus={FormatVector(CurrentFinalPosition)}");
        builder.AppendLine($"openAutdOnStart={openAutdOnStart}  keyboardAutdOpenEnabled={KeyboardAutdOpenEnabled}  openAutdKey={openAutdKey}");
        builder.AppendLine($"lastAutdOpenError={_lastAutdOpenError}");

        if (_manager != null && !string.IsNullOrEmpty(_manager.ValidationWarning))
        {
            builder.AppendLine($"WARNING: {_manager.ValidationWarning}");
        }

        return builder.ToString();
    }

    private static string FormatVector(Vector3 value)
    {
        return $"({value.x:F4}, {value.y:F4}, {value.z:F4})";
    }
}
