using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

using AUTD3Sharp;
using AUTD3Sharp.Gain;
using AUTD3Sharp.Modulation;

using Debug = UnityEngine.Debug;

public enum DiagnosticPreset1C2D
{
    A,
    B,
    C,
    D,
    Custom
}

public enum ThetaMode1C2D
{
    WallClock,
    SampleIndex
}

public enum DiagnosticSilencerMode1C2D
{
    Default,
    Disabled,
    FixedCompletionTime,
    FixedUpdateRate
}

public enum TimingDiagnosticMode1C2D
{
    Normal,
    NoSend_KeepWait,
    Send_NoWait,
    NoSend_NoWait
}

public enum SendProfilingMode1C2D
{
    FullSend,
    BuildOnly_NoSend,
    FocusOnly_Send,
    StaticOnly_Send,
    CachedFocus_Send,
    CachedStaticAndFocus_Send
}

public enum PointSpacingMode1C2D
{
    AngularUniform,
    SpatialUniform
}

public enum ExplorationPreset1C2D
{
    None,
    Explore_20Points,
    Explore_16Points,
    Explore_12Points,
    Explore_10Points
}

public class AUTDController1C2D_Diagnostic : MonoBehaviour
{
    [Serializable]
    private struct DiagnosticLogEntry
    {
        public double ElapsedMs;
        public float Theta;
        public Vector3 CenterPos;
        public Vector3 FinalPos;
        public float Amp;
        public float InterLoopDtMs;
        public float ActualLoopRate;
        public double RequestedPointRate;
        public double RequestedSendCallRate;
        public int SendCallsThisLoop;
        public float FingerX;
        public float TotalLoopMs;
        public float ComputeMs;
        public float SendMs;
        public float StaticSendMs;
        public float FocusSendMs;
        public float RequestedWaitMs;
        public float ActualWaitMs;
        public float LoopOverrunMs;
        public float TargetIntervalMs;
        public float EffectiveLmFrequencyHz;
        public float PreSendComputeMs;
        public float StaticDatagramBuildMs;
        public float FocusDatagramBuildMs;
        public float SilencerDatagramBuildMs;
        public float SendCallMs;
        public float PostSendBookkeepingMs;
        public float TotalSendPathMs;
        public string ThetaMode;
        public string TimingDiagnosticMode;
        public string BottleneckHint;
        public string SendProfilingMode;
        public string SendCostHint;
        public string SilencerSetting;
        public bool FreezeLmAtCurrentTheta;
        public bool UseFixedFinalPos;
        public bool BuildSilencerDatagramInLoop;
        public bool EnableOverlay;
        public bool EnableRuntimeMarkers;
        public bool EnableCsvLogging;
        public bool EnableRingBufferLogging;
        public string PointSpacingMode;
        public float StepDistanceCurrentMm;
        public float StepDistanceMeanMm;
        public float StepDistanceMaxMm;
        public float StepDistanceMinMm;
        public float RequestedLmFrequencyHz;
        public float LmFrequencyDeltaHz;
        public float LmRadiusMm;
        public int PointsPerCycle;
        public int FrequencyHz;
        public string ExplorationPreset;
        public bool ExploratoryBaselineActive;
    }

    [Header("References")]
    [SerializeField] private Manager1C2D _manager;
    [SerializeField] private TextMeshProUGUI textMethod;
    [SerializeField] private GameObject focusVisualizer;

    [Header("Input Settings")]
    [SerializeField] private float touchFrameWidth = 0.3465f;
    [SerializeField] private bool useFixedFingerX = true;
    [SerializeField] private float fixedFingerX = 0.0f;

    [Header("Diagnostic Preset")]
    [SerializeField] private DiagnosticPreset1C2D preset = DiagnosticPreset1C2D.A;
    [SerializeField] private bool applyPresetOnStart = true;

    [Header("Exploration Preset")]
    [SerializeField] private ExplorationPreset1C2D explorationPreset = ExplorationPreset1C2D.None;

    [Header("Haptic Settings (STM)")]
    [Tooltip("Vibration frequency (Hz)")]
    [Range(1, 100)] public int Frequency = 15;

    [Tooltip("Points per cycle")]
    [Range(10, 100)] public int PointsPerCycle = 50;

    [Tooltip("Linear LM radius (meters)")]
    [Range(0.001f, 0.01f)] public float LMRadius = 0.004f;

    [SerializeField] private ThetaMode1C2D thetaMode = ThetaMode1C2D.WallClock;
    [SerializeField] private bool resendStaticEveryLoop = true;

    [Header("Silencer Diagnostic")]
    [SerializeField] private bool enableSilencer = true;
    [SerializeField] private DiagnosticSilencerMode1C2D silencerMode = DiagnosticSilencerMode1C2D.Default;
    [SerializeField] private int phaseUs = 1000;
    [SerializeField] private int intensityUs = 250;
    [SerializeField] private bool buildSilencerDatagramInLoop = false;

    [Header("Send Profiling")]
    [SerializeField] private SendProfilingMode1C2D sendProfilingMode = SendProfilingMode1C2D.FullSend;
    [SerializeField] private bool freezeLmAtCurrentTheta = false;
    [SerializeField] private bool useFixedFinalPos = false;
    [SerializeField] private Vector3 fixedFinalPos = Vector3.zero;
    [SerializeField] private PointSpacingMode1C2D pointSpacingMode = PointSpacingMode1C2D.AngularUniform;

    [Header("Runtime Diagnostics")]
    [SerializeField] private float taskCeilingHz = 500.0f;
    [FormerlySerializedAs("showOnScreenDiagnostics")]
    [SerializeField] private bool enableOverlay = true;
    [SerializeField] private bool enableRuntimeMarkers = true;
    [SerializeField] private bool enableCsvLogging = true;
    [SerializeField] private bool enableRingBufferLogging = true;
    [SerializeField] private bool showCenterVisualizer = true;
    [SerializeField] private int logCapacity = 8192;
    [SerializeField] private TimingDiagnosticMode1C2D timingDiagnosticMode = TimingDiagnosticMode1C2D.Normal;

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
    private volatile float _interLoopDtMs;
    private volatile float _actualLoopRate;
    private volatile float _totalLoopMs;
    private volatile float _computeMs;
    private volatile float _sendMs;
    private volatile float _staticSendMs;
    private volatile float _focusSendMs;
    private volatile float _requestedWaitMs;
    private volatile float _actualWaitMs;
    private volatile float _loopOverrunMs;
    private volatile float _targetIntervalMs;
    private volatile float _effectiveLmFrequencyHz;
    private volatile float _preSendComputeMs;
    private volatile float _staticDatagramBuildMs;
    private volatile float _focusDatagramBuildMs;
    private volatile float _silencerDatagramBuildMs;
    private volatile float _sendCallMs;
    private volatile float _postSendBookkeepingMs;
    private volatile float _totalSendPathMs;
    private volatile float _stepDistanceCurrentMm;
    private volatile float _stepDistanceMeanMm;
    private volatile float _stepDistanceMaxMm;
    private volatile float _stepDistanceMinMm;
    private volatile float _requestedLmFrequencyHz;
    private volatile float _lmFrequencyDeltaHz;
    private int _lateLoopCount;
    private volatile int _lastSendCallsThisLoop;

    private Controller<AUTD3Sharp.Link.TwinCAT> _autd;
    private CancellationTokenSource _cts;
    private Task _hapticTask;
    private bool _isStaticEnabled;
    private bool _shutdownRequested;
    private bool _logFlushed;

    private readonly object _logLock = new();
    private DiagnosticLogEntry[] _logBuffer = Array.Empty<DiagnosticLogEntry>();
    private int _logNextIndex;
    private int _logCount;

    private DateTimeOffset _loopStartUtc;
    private string _lastLogPath = string.Empty;
    private string _lastLoopException = string.Empty;
    private string _lastSilencerSignature = string.Empty;
    private string _currentSilencerSummary = "Not configured yet";
    private string _lastCeilingWarningKey = string.Empty;
    private DiagnosticPreset1C2D _lastAppliedPreset = DiagnosticPreset1C2D.Custom;
    private int _timingResetRequested;
    private float _lastFrequency;
    private int _lastPointsPerCycle;
    private ThetaMode1C2D _lastThetaMode;
    private TimingDiagnosticMode1C2D _lastTimingDiagnosticMode;
    private SendProfilingMode1C2D _lastSendProfilingMode;
    private PointSpacingMode1C2D _lastPointSpacingMode;
    private bool _lastFreezeLmAtCurrentTheta;
    private bool _lastUseFixedFinalPos;
    private bool _buildOnlyNoSendCleared;
    private ExplorationPreset1C2D _lastAppliedExplorationPreset = ExplorationPreset1C2D.None;
    private GameObject _centerVisualizerRuntime;
    private GUIStyle _diagnosticGuiStyle;
    private string _currentBottleneckHint = "Unclear";
    private string _currentSendCostHint = "Unclear";
    private volatile float _frozenTheta;
    private volatile bool _hasFrozenTheta;
    private Focus _cachedFocusDatagram;
    private Vector3 _cachedFocusPosition;
    private byte _cachedFocusIntensity;
    private Static _cachedStaticOnDatagram;
    private Static _cachedStaticOffDatagram;

    public Vector3 CurrentTargetPosition => new Vector3(_currentCenterX, _currentCenterY, _currentCenterZ);
    public Vector3 CurrentCenterPosition => CurrentTargetPosition;
    public Vector3 CurrentFinalPosition => new Vector3(_currentFinalX, _currentFinalY, _currentFinalZ);
    public float CurrentFingerX => _currentFingerX;

    private void Awake()
    {
        PrepareLogBuffer();
        _cachedStaticOnDatagram = new Static(255);
        _cachedStaticOffDatagram = new Static(0);

        if (applyPresetOnStart && preset != DiagnosticPreset1C2D.Custom)
        {
            ApplyPreset(preset);
        }
        else
        {
            _lastAppliedPreset = preset;
        }

        if (explorationPreset != ExplorationPreset1C2D.None)
        {
            ApplyExplorationPreset(explorationPreset);
        }
        else
        {
            _lastAppliedExplorationPreset = explorationPreset;
        }

        try
        {
            var devices = FindObjectsByType<AUTD3Device>(FindObjectsSortMode.InstanceID)
                .OrderBy(obj => obj.ID)
                .Select(obj => new AUTD3(pos: obj.transform.position, rot: obj.transform.rotation));

            _autd = Controller.Open(devices, new AUTD3Sharp.Link.TwinCAT());
            ApplySilencer(force: true);
            _autd.Send(new Static(255));
            _isStaticEnabled = true;
            Debug.Log($"AUTD TwinCAT Initialized for 1Curve diagnostic. Silencer: {_currentSilencerSummary}");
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

        EnsureDiagnosticVisualizers();
        UpdateFingerInput();
        UpdateDisplayText();
        ReportRequestedRateWarning(force: true);

        _cts = new CancellationTokenSource();
        _hapticTask = Task.Run(() => HapticLoop(_cts.Token));

        _lastFrequency = Frequency;
        _lastPointsPerCycle = PointsPerCycle;
        _lastThetaMode = thetaMode;
        _lastTimingDiagnosticMode = timingDiagnosticMode;
        _lastSendProfilingMode = sendProfilingMode;
        _lastPointSpacingMode = pointSpacingMode;
        _lastFreezeLmAtCurrentTheta = freezeLmAtCurrentTheta;
        _lastUseFixedFinalPos = useFixedFinalPos;

        if (sendProfilingMode == SendProfilingMode1C2D.BuildOnly_NoSend)
        {
            EnsureBuildOnlyNoSendState(force: true);
        }
    }

    private void Update()
    {
        if (preset != _lastAppliedPreset && preset != DiagnosticPreset1C2D.Custom)
        {
            ApplyPreset(preset);
        }
        else if (preset == DiagnosticPreset1C2D.Custom)
        {
            _lastAppliedPreset = preset;
        }

        if (explorationPreset != _lastAppliedExplorationPreset && explorationPreset != ExplorationPreset1C2D.None)
        {
            ApplyExplorationPreset(explorationPreset);
        }
        else if (explorationPreset == ExplorationPreset1C2D.None)
        {
            _lastAppliedExplorationPreset = explorationPreset;
        }

        if (_manager == null) return;

        SyncManagerParameters();
        UpdateFingerInput();
        HandleSendProfilingModeChanges();
        HandleTimingConfigurationChanges();
        if (sendProfilingMode == SendProfilingMode1C2D.BuildOnly_NoSend)
        {
            EnsureBuildOnlyNoSendState(force: false);
        }
        else
        {
            _buildOnlyNoSendCleared = false;
            ApplySilencer(force: false);
        }
        HandleTimingDiagnosticModeChanges();
        EnsureDiagnosticVisualizers();
        UpdateDisplayText();
        UpdateVisualizers();
        ReportRequestedRateWarning(force: false);
    }

    private void OnDisable()
    {
        ShutdownAndFlush();
    }

    private void OnApplicationQuit()
    {
        ShutdownAndFlush();
    }

    private void ShutdownAndFlush()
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
            Debug.LogWarning($"Diagnostic shutdown encountered an error: {e.Message}");
        }

        FlushLogToCsvIfNeeded();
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
        if (!Mathf.Approximately(_lastFrequency, Frequency) ||
            _lastPointsPerCycle != PointsPerCycle ||
            _lastThetaMode != thetaMode ||
            _lastPointSpacingMode != pointSpacingMode ||
            _lastFreezeLmAtCurrentTheta != freezeLmAtCurrentTheta ||
            _lastUseFixedFinalPos != useFixedFinalPos)
        {
            if (!_lastFreezeLmAtCurrentTheta && freezeLmAtCurrentTheta)
            {
                _frozenTheta = _currentTheta;
                _hasFrozenTheta = true;
            }
            else if (_lastFreezeLmAtCurrentTheta && !freezeLmAtCurrentTheta)
            {
                _hasFrozenTheta = false;
            }

            Interlocked.Exchange(ref _timingResetRequested, 1);
            _lastFrequency = Frequency;
            _lastPointsPerCycle = PointsPerCycle;
            _lastThetaMode = thetaMode;
            _lastPointSpacingMode = pointSpacingMode;
            _lastFreezeLmAtCurrentTheta = freezeLmAtCurrentTheta;
            _lastUseFixedFinalPos = useFixedFinalPos;
        }
    }

    private void HandleTimingDiagnosticModeChanges()
    {
        if (_lastTimingDiagnosticMode == timingDiagnosticMode) return;

        if (IsNoSendMode(timingDiagnosticMode) && _autd != null && _isStaticEnabled)
        {
            try
            {
                // Clear the previously latched output once when entering a no-send timing mode.
                _autd.Send(new Static(0));
                _isStaticEnabled = false;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Failed to clear output on timing mode change: {e.Message}");
            }
        }

        Interlocked.Exchange(ref _timingResetRequested, 1);
        _lastTimingDiagnosticMode = timingDiagnosticMode;
    }

    private void HandleSendProfilingModeChanges()
    {
        if (_lastSendProfilingMode == sendProfilingMode) return;

        if (sendProfilingMode == SendProfilingMode1C2D.BuildOnly_NoSend)
        {
            EnsureBuildOnlyNoSendState(force: true);
        }
        else if (sendProfilingMode == SendProfilingMode1C2D.FocusOnly_Send && _autd != null && !_isStaticEnabled)
        {
            try
            {
                _autd.Send(_cachedStaticOnDatagram);
                _isStaticEnabled = true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Failed to prime static modulation for focus-only mode: {e.Message}");
            }
        }

        _lastSendProfilingMode = sendProfilingMode;
        Interlocked.Exchange(ref _timingResetRequested, 1);
    }

    private void EnsureBuildOnlyNoSendState(bool force)
    {
        if (sendProfilingMode != SendProfilingMode1C2D.BuildOnly_NoSend)
        {
            _buildOnlyNoSendCleared = false;
            return;
        }

        if (force || !_buildOnlyNoSendCleared)
        {
            if (_autd != null)
            {
                try
                {
                    // Clear any previously latched modulation/focus once when entering BuildOnly_NoSend
                    // so the mode becomes true build-only rather than "no new send, old state still active".
                    _autd.Send(_cachedStaticOffDatagram);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"Failed to clear output for BuildOnly_NoSend: {e.Message}");
                }
            }

            _isStaticEnabled = false;
            _buildOnlyNoSendCleared = true;
        }

        _lastSendCallsThisLoop = 0;
        _sendMs = 0.0f;
        _sendCallMs = 0.0f;
        _staticSendMs = 0.0f;
        _focusSendMs = 0.0f;
    }

    private void ApplyPreset(DiagnosticPreset1C2D targetPreset)
    {
        switch (targetPreset)
        {
            case DiagnosticPreset1C2D.A:
                useFixedFingerX = true;
                fixedFingerX = 0.0f;
                resendStaticEveryLoop = true;
                thetaMode = ThetaMode1C2D.WallClock;
                enableSilencer = true;
                silencerMode = DiagnosticSilencerMode1C2D.Default;
                break;
            case DiagnosticPreset1C2D.B:
                useFixedFingerX = true;
                fixedFingerX = 0.0f;
                resendStaticEveryLoop = false;
                thetaMode = ThetaMode1C2D.WallClock;
                enableSilencer = true;
                silencerMode = DiagnosticSilencerMode1C2D.Default;
                break;
            case DiagnosticPreset1C2D.C:
                useFixedFingerX = true;
                fixedFingerX = 0.0f;
                resendStaticEveryLoop = false;
                thetaMode = ThetaMode1C2D.SampleIndex;
                enableSilencer = true;
                silencerMode = DiagnosticSilencerMode1C2D.Default;
                break;
            case DiagnosticPreset1C2D.D:
                useFixedFingerX = true;
                fixedFingerX = 0.0f;
                resendStaticEveryLoop = false;
                thetaMode = ThetaMode1C2D.SampleIndex;
                enableSilencer = true;
                silencerMode = DiagnosticSilencerMode1C2D.Disabled;
                break;
            case DiagnosticPreset1C2D.Custom:
                break;
        }

        sendProfilingMode = SendProfilingMode1C2D.FullSend;
        freezeLmAtCurrentTheta = false;
        useFixedFinalPos = false;
        buildSilencerDatagramInLoop = false;
        enableOverlay = true;
        enableRuntimeMarkers = true;
        enableCsvLogging = true;
        enableRingBufferLogging = true;

        _lastAppliedPreset = targetPreset;
        Interlocked.Exchange(ref _timingResetRequested, 1);
        _lastSilencerSignature = string.Empty;
        _lastCeilingWarningKey = string.Empty;
    }

    private void ApplyExplorationPreset(ExplorationPreset1C2D targetPreset)
    {
        switch (targetPreset)
        {
            case ExplorationPreset1C2D.Explore_20Points:
                ApplyExplorationBaselineCommon();
                PointsPerCycle = 20;
                break;
            case ExplorationPreset1C2D.Explore_16Points:
                ApplyExplorationBaselineCommon();
                PointsPerCycle = 16;
                break;
            case ExplorationPreset1C2D.Explore_12Points:
                ApplyExplorationBaselineCommon();
                PointsPerCycle = 12;
                break;
            case ExplorationPreset1C2D.Explore_10Points:
                ApplyExplorationBaselineCommon();
                PointsPerCycle = 10;
                break;
            case ExplorationPreset1C2D.None:
            default:
                break;
        }

        _lastAppliedExplorationPreset = targetPreset;
        Interlocked.Exchange(ref _timingResetRequested, 1);
        _lastCeilingWarningKey = string.Empty;
    }

    private void ApplyExplorationBaselineCommon()
    {
        thetaMode = ThetaMode1C2D.SampleIndex;
        resendStaticEveryLoop = false;
        timingDiagnosticMode = TimingDiagnosticMode1C2D.Normal;
        sendProfilingMode = SendProfilingMode1C2D.FullSend;
        useFixedFingerX = true;
        fixedFingerX = 0.0f;
        Frequency = 15;
        LMRadius = 0.004f;
        buildSilencerDatagramInLoop = false;
    }

    private void EnsureDiagnosticVisualizers()
    {
        if (focusVisualizer == null)
        {
            return;
        }

        ConfigureVisualizerColor(focusVisualizer, new Color(1.0f, 0.35f, 0.35f, 1.0f));

        if (!showCenterVisualizer || _centerVisualizerRuntime != null)
        {
            return;
        }

        _centerVisualizerRuntime = Instantiate(focusVisualizer, focusVisualizer.transform.parent);
        _centerVisualizerRuntime.name = "FocusCenterVisualizer_Runtime";
        _centerVisualizerRuntime.transform.localScale = focusVisualizer.transform.localScale * 0.8f;

        var centerCollider = _centerVisualizerRuntime.GetComponent<Collider>();
        if (centerCollider != null)
        {
            Destroy(centerCollider);
        }

        ConfigureVisualizerColor(_centerVisualizerRuntime, new Color(0.2f, 0.85f, 1.0f, 1.0f));
    }

    private static void ConfigureVisualizerColor(GameObject obj, Color color)
    {
        var renderer = obj.GetComponent<Renderer>();
        if (renderer == null) return;
        var material = renderer.material;
        material.color = color;
    }

    private void UpdateVisualizers()
    {
        if (focusVisualizer != null && focusVisualizer.activeSelf != enableRuntimeMarkers)
        {
            focusVisualizer.SetActive(enableRuntimeMarkers);
        }

        if (_centerVisualizerRuntime != null)
        {
            var centerShouldBeVisible = enableRuntimeMarkers && showCenterVisualizer;
            if (_centerVisualizerRuntime.activeSelf != centerShouldBeVisible)
            {
                _centerVisualizerRuntime.SetActive(centerShouldBeVisible);
            }
        }

        if (!enableRuntimeMarkers)
        {
            return;
        }

        if (focusVisualizer != null)
        {
            focusVisualizer.transform.position = CurrentFinalPosition;
        }

        if (_centerVisualizerRuntime != null && showCenterVisualizer)
        {
            _centerVisualizerRuntime.transform.position = CurrentCenterPosition;
        }
    }

    private void ApplySilencer(bool force)
    {
        if (_autd == null) return;

        var signature = $"{enableSilencer}|{silencerMode}|{phaseUs}|{intensityUs}";
        if (!force && signature == _lastSilencerSignature) return;

        try
        {
            var silencerDatagram = CreateSilencerDatagram(out var silencerSummary);
            _autd.Send(silencerDatagram);
            _currentSilencerSummary = silencerSummary;

            _lastSilencerSignature = signature;
        }
        catch (Exception e)
        {
            _currentSilencerSummary = $"Silencer apply failed: {e.Message}";
            Debug.LogWarning(_currentSilencerSummary);
        }
    }

    private Silencer CreateSilencerDatagram(out string summary)
    {
        if (!enableSilencer)
        {
            summary = "enableSilencer=false -> package default (FixedCompletionSteps, target=Intensity)";
            return new Silencer();
        }

        switch (silencerMode)
        {
            case DiagnosticSilencerMode1C2D.Disabled:
                summary = "Disabled via Silencer.Disable() (target=Intensity)";
                return Silencer.Disable();
            case DiagnosticSilencerMode1C2D.FixedCompletionTime:
                summary = $"FixedCompletionTime intensity={Mathf.Max(1, intensityUs)}us phase={Mathf.Max(1, phaseUs)}us target=Intensity";
                return new Silencer(
                    new FixedCompletionTime
                    {
                        Intensity = Duration.FromMicros((ulong)Mathf.Max(1, intensityUs)),
                        Phase = Duration.FromMicros((ulong)Mathf.Max(1, phaseUs)),
                        StrictMode = true
                    },
                    SilencerTarget.Intensity
                );
            case DiagnosticSilencerMode1C2D.FixedUpdateRate:
                summary = $"FixedUpdateRate rawIntensity={Mathf.Clamp(intensityUs, 0, ushort.MaxValue)} rawPhase={Mathf.Clamp(phaseUs, 0, ushort.MaxValue)} target=Intensity";
                return new Silencer(
                    new FixedUpdateRate
                    {
                        Intensity = (ushort)Mathf.Clamp(intensityUs, 0, ushort.MaxValue),
                        Phase = (ushort)Mathf.Clamp(phaseUs, 0, ushort.MaxValue)
                    },
                    SilencerTarget.Intensity
                );
            case DiagnosticSilencerMode1C2D.Default:
            default:
                summary = "Default (package default FixedCompletionSteps, target=Intensity)";
                return new Silencer();
        }
    }

    private void HapticLoop(CancellationToken token)
    {
        var stopwatch = new Stopwatch();
        stopwatch.Start();
        _loopStartUtc = DateTimeOffset.UtcNow;

        double nextUpdateTimeMs = 0.0;
        double previousLoopStartMs = -1.0;
        long sampleIndex = 0;
        var hasPreviousLmOffset = false;
        var previousLmOffsetZ = 0.0f;

        try
        {
            while (!token.IsCancellationRequested && _autd != null)
            {
                if (Interlocked.Exchange(ref _timingResetRequested, 0) == 1)
                {
                    nextUpdateTimeMs = stopwatch.Elapsed.TotalMilliseconds;
                    previousLoopStartMs = -1.0;
                    sampleIndex = 0;
                    hasPreviousLmOffset = false;
                    previousLmOffsetZ = 0.0f;
                    Interlocked.Exchange(ref _lateLoopCount, 0);
                }

                var freq = Mathf.Max(Frequency, 1);
                var points = Mathf.Max(PointsPerCycle, 1);
                var requestedPointRate = (double)freq * points;
                var requestedSendCallRate = requestedPointRate * (resendStaticEveryLoop ? 2.0 : 1.0);
                var updateIntervalMs = (float)(1000.0 / requestedPointRate);

                var loopStartMs = stopwatch.Elapsed.TotalMilliseconds;
                var interLoopDtMs = previousLoopStartMs < 0.0 ? 0.0f : (float)(loopStartMs - previousLoopStartMs);
                previousLoopStartMs = loopStartMs;
                var actualLoopRate = interLoopDtMs > 0.0f ? 1000.0f / interLoopDtMs : 0.0f;
                var scheduleLagMs = loopStartMs - nextUpdateTimeMs;
                if (scheduleLagMs > updateIntervalMs)
                {
                    Interlocked.Increment(ref _lateLoopCount);
                }

                var requestedWaitMs = UsesWait(timingDiagnosticMode)
                    ? (float)Math.Max(0.0, nextUpdateTimeMs - loopStartMs)
                    : (interLoopDtMs > 0.0f ? Mathf.Max(0.0f, updateIntervalMs - interLoopDtMs) : 0.0f);
                var actualWaitMs = 0.0f;
                if (UsesWait(timingDiagnosticMode) && requestedWaitMs > 0.0f)
                {
                    var waitStartMs = stopwatch.Elapsed.TotalMilliseconds;
                    while (!token.IsCancellationRequested && stopwatch.Elapsed.TotalMilliseconds < nextUpdateTimeMs)
                    {
                        Thread.SpinWait(100);
                    }
                    actualWaitMs = (float)(stopwatch.Elapsed.TotalMilliseconds - waitStartMs);
                }

                var sendPathStartMs = stopwatch.Elapsed.TotalMilliseconds;
                var preSendComputeStartMs = sendPathStartMs;
                var currentTimeMs = preSendComputeStartMs;

                var fX = _currentFingerX;
                var theta = ComputeThetaForLoop(freq, points, currentTimeMs, ref sampleIndex);
                var lmOffsetZ = ComputeLmOffsetZ(theta, LMRadius, pointSpacingMode);
                var stepDistanceCurrentMm = hasPreviousLmOffset
                    ? Mathf.Abs(lmOffsetZ - previousLmOffsetZ) * 1000.0f
                    : 0.0f;
                hasPreviousLmOffset = true;
                previousLmOffsetZ = lmOffsetZ;
                ComputeStepDistanceSummaryMm(points, LMRadius, pointSpacingMode, out var stepDistanceMeanMm, out var stepDistanceMaxMm, out var stepDistanceMinMm);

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
                        amp = Mathf.Clamp01(CalculateStrength(mode, fX, delay, cRad, halfLen, focusX));
                        _displayStrength = amp;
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

                var dynamicFinalPos = centerPos + new Vector3(0.0f, 0.0f, lmOffsetZ);
                var finalPos = useFixedFinalPos ? fixedFinalPos : dynamicFinalPos;
                var computeMs = (float)(stopwatch.Elapsed.TotalMilliseconds - preSendComputeStartMs);
                var sendCallsThisLoop = 0;
                var staticSendMs = 0.0f;
                var focusSendMs = 0.0f;
                var staticDatagramBuildMs = 0.0f;
                var focusDatagramBuildMs = 0.0f;
                var silencerDatagramBuildMs = 0.0f;
                var sendCallMs = 0.0f;
                var postSendBookkeepingMs = 0.0f;
                Focus focusDatagram = null;
                Static staticDatagram = null;
                var usesSend = UsesSend(timingDiagnosticMode);

                if (usesSend)
                {
                    if (buildSilencerDatagramInLoop)
                    {
                        var silencerBuildStartMs = stopwatch.Elapsed.TotalMilliseconds;
                        CreateSilencerDatagram(out _);
                        silencerDatagramBuildMs = (float)(stopwatch.Elapsed.TotalMilliseconds - silencerBuildStartMs);
                    }

                    var staticIntensity = DetermineStaticIntensityForLoop(sendProfilingMode, amp, _isStaticEnabled, resendStaticEveryLoop);
                    if (staticIntensity.HasValue)
                    {
                        var staticBuildStartMs = stopwatch.Elapsed.TotalMilliseconds;
                        staticDatagram = BuildStaticDatagram(staticIntensity.Value, ShouldReuseStaticDatagram(sendProfilingMode));
                        staticDatagramBuildMs = (float)(stopwatch.Elapsed.TotalMilliseconds - staticBuildStartMs);
                    }

                    if (ShouldBuildFocusDatagram(sendProfilingMode, amp))
                    {
                        var focusBuildStartMs = stopwatch.Elapsed.TotalMilliseconds;
                        var intensityByte = (byte)Mathf.Clamp(Mathf.RoundToInt(amp * 255.0f), 0, 255);
                        focusDatagram = BuildFocusDatagram(finalPos, intensityByte, ShouldReuseFocusDatagram(sendProfilingMode));
                        focusDatagramBuildMs = (float)(stopwatch.Elapsed.TotalMilliseconds - focusBuildStartMs);
                    }

                    if (!IsLoopSendSkipped(sendProfilingMode))
                    {
                        if (staticDatagram != null)
                        {
                            var staticSendStartMs = stopwatch.Elapsed.TotalMilliseconds;
                            _autd.Send(staticDatagram);
                            var staticElapsedMs = (float)(stopwatch.Elapsed.TotalMilliseconds - staticSendStartMs);
                            staticSendMs += staticElapsedMs;
                            sendCallMs += staticElapsedMs;
                            sendCallsThisLoop++;
                            _isStaticEnabled = staticIntensity.GetValueOrDefault() > 0;
                        }

                        if (focusDatagram != null && ShouldSendFocusDatagram(sendProfilingMode, amp))
                        {
                            var focusSendStartMs = stopwatch.Elapsed.TotalMilliseconds;
                            _autd.Send(focusDatagram);
                            var focusElapsedMs = (float)(stopwatch.Elapsed.TotalMilliseconds - focusSendStartMs);
                            focusSendMs += focusElapsedMs;
                            sendCallMs += focusElapsedMs;
                            sendCallsThisLoop++;
                        }
                    }
                }

                var sendMs = sendCallMs;
                var requestedLmFrequencyHz = freq;
                var effectiveLmFrequencyHz = thetaMode == ThetaMode1C2D.SampleIndex
                    ? (points > 0 ? actualLoopRate / points : 0.0f)
                    : freq;
                var lmFrequencyDeltaHz = effectiveLmFrequencyHz - requestedLmFrequencyHz;
                var postSendBookkeepingStartMs = stopwatch.Elapsed.TotalMilliseconds;

                _currentCenterX = centerPos.x;
                _currentCenterY = centerPos.y;
                _currentCenterZ = centerPos.z;
                _currentFinalX = finalPos.x;
                _currentFinalY = finalPos.y;
                _currentFinalZ = finalPos.z;
                _currentAmp = amp;
                _currentTheta = theta;

                var totalSendPathMs = computeMs + staticDatagramBuildMs + focusDatagramBuildMs + silencerDatagramBuildMs + sendCallMs;
                var provisionalLoopMs = (float)(stopwatch.Elapsed.TotalMilliseconds - loopStartMs);
                var provisionalLoopOverrunMs = provisionalLoopMs - updateIntervalMs;
                var provisionalBottleneckHint = ClassifyBottleneck(provisionalLoopMs, sendMs, actualWaitMs, timingDiagnosticMode);
                var provisionalSendCostHint = ClassifySendCost(
                    totalSendPathMs,
                    staticDatagramBuildMs + focusDatagramBuildMs + silencerDatagramBuildMs,
                    sendCallMs,
                    0.0f
                );

                var logIndex = AppendLogEntry(new DiagnosticLogEntry
                {
                    ElapsedMs = currentTimeMs,
                    Theta = theta,
                    CenterPos = centerPos,
                    FinalPos = finalPos,
                    Amp = amp,
                    InterLoopDtMs = interLoopDtMs,
                    ActualLoopRate = actualLoopRate,
                    RequestedPointRate = requestedPointRate,
                    RequestedSendCallRate = requestedSendCallRate,
                    SendCallsThisLoop = sendCallsThisLoop,
                    FingerX = fX,
                    TotalLoopMs = provisionalLoopMs,
                    ComputeMs = computeMs,
                    SendMs = sendMs,
                    StaticSendMs = staticSendMs,
                    FocusSendMs = focusSendMs,
                    RequestedWaitMs = requestedWaitMs,
                    ActualWaitMs = actualWaitMs,
                    LoopOverrunMs = provisionalLoopOverrunMs,
                    TargetIntervalMs = updateIntervalMs,
                    EffectiveLmFrequencyHz = effectiveLmFrequencyHz,
                    PreSendComputeMs = computeMs,
                    StaticDatagramBuildMs = staticDatagramBuildMs,
                    FocusDatagramBuildMs = focusDatagramBuildMs,
                    SilencerDatagramBuildMs = silencerDatagramBuildMs,
                    SendCallMs = sendCallMs,
                    PostSendBookkeepingMs = 0.0f,
                    TotalSendPathMs = totalSendPathMs,
                    ThetaMode = thetaMode.ToString(),
                    TimingDiagnosticMode = timingDiagnosticMode.ToString(),
                    BottleneckHint = provisionalBottleneckHint,
                    SendProfilingMode = sendProfilingMode.ToString(),
                    SendCostHint = provisionalSendCostHint,
                    SilencerSetting = _currentSilencerSummary,
                    FreezeLmAtCurrentTheta = freezeLmAtCurrentTheta,
                    UseFixedFinalPos = useFixedFinalPos,
                    BuildSilencerDatagramInLoop = buildSilencerDatagramInLoop,
                    EnableOverlay = enableOverlay,
                    EnableRuntimeMarkers = enableRuntimeMarkers,
                    EnableCsvLogging = enableCsvLogging,
                    EnableRingBufferLogging = enableRingBufferLogging,
                    PointSpacingMode = pointSpacingMode.ToString(),
                    StepDistanceCurrentMm = stepDistanceCurrentMm,
                    StepDistanceMeanMm = stepDistanceMeanMm,
                    StepDistanceMaxMm = stepDistanceMaxMm,
                    StepDistanceMinMm = stepDistanceMinMm,
                    RequestedLmFrequencyHz = requestedLmFrequencyHz,
                    LmFrequencyDeltaHz = lmFrequencyDeltaHz,
                    LmRadiusMm = LMRadius * 1000.0f,
                    PointsPerCycle = points,
                    FrequencyHz = freq,
                    ExplorationPreset = explorationPreset.ToString(),
                    ExploratoryBaselineActive = IsExploratoryBaselineActive()
                });

                postSendBookkeepingMs = (float)(stopwatch.Elapsed.TotalMilliseconds - postSendBookkeepingStartMs);
                totalSendPathMs += postSendBookkeepingMs;

                var loopEndMs = stopwatch.Elapsed.TotalMilliseconds;
                var totalLoopMs = (float)(loopEndMs - loopStartMs);
                var loopOverrunMs = totalLoopMs - updateIntervalMs;
                var bottleneckHint = ClassifyBottleneck(totalLoopMs, sendMs, actualWaitMs, timingDiagnosticMode);
                var sendCostHint = ClassifySendCost(
                    totalSendPathMs,
                    staticDatagramBuildMs + focusDatagramBuildMs + silencerDatagramBuildMs,
                    sendCallMs,
                    postSendBookkeepingMs
                );

                nextUpdateTimeMs += updateIntervalMs;
                if (loopEndMs > nextUpdateTimeMs + 20.0)
                {
                    nextUpdateTimeMs = loopEndMs + updateIntervalMs;
                }

                _interLoopDtMs = interLoopDtMs;
                _actualLoopRate = actualLoopRate;
                _totalLoopMs = totalLoopMs;
                _computeMs = computeMs;
                _sendMs = sendMs;
                _staticSendMs = staticSendMs;
                _focusSendMs = focusSendMs;
                _requestedWaitMs = requestedWaitMs;
                _actualWaitMs = actualWaitMs;
                _loopOverrunMs = loopOverrunMs;
                _targetIntervalMs = updateIntervalMs;
                _effectiveLmFrequencyHz = effectiveLmFrequencyHz;
                _requestedLmFrequencyHz = requestedLmFrequencyHz;
                _lmFrequencyDeltaHz = lmFrequencyDeltaHz;
                _preSendComputeMs = computeMs;
                _staticDatagramBuildMs = staticDatagramBuildMs;
                _focusDatagramBuildMs = focusDatagramBuildMs;
                _silencerDatagramBuildMs = silencerDatagramBuildMs;
                _sendCallMs = sendCallMs;
                _postSendBookkeepingMs = postSendBookkeepingMs;
                _totalSendPathMs = totalSendPathMs;
                _stepDistanceCurrentMm = stepDistanceCurrentMm;
                _stepDistanceMeanMm = stepDistanceMeanMm;
                _stepDistanceMaxMm = stepDistanceMaxMm;
                _stepDistanceMinMm = stepDistanceMinMm;
                _lastSendCallsThisLoop = sendCallsThisLoop;
                _currentBottleneckHint = bottleneckHint;
                _currentSendCostHint = sendCostHint;

                if (logIndex >= 0)
                {
                    UpdateLogEntry(logIndex, new DiagnosticLogEntry
                    {
                        ElapsedMs = currentTimeMs,
                        Theta = theta,
                        CenterPos = centerPos,
                        FinalPos = finalPos,
                        Amp = amp,
                        InterLoopDtMs = interLoopDtMs,
                        ActualLoopRate = actualLoopRate,
                        RequestedPointRate = requestedPointRate,
                        RequestedSendCallRate = requestedSendCallRate,
                        SendCallsThisLoop = sendCallsThisLoop,
                        FingerX = fX,
                        TotalLoopMs = totalLoopMs,
                        ComputeMs = computeMs,
                        SendMs = sendMs,
                        StaticSendMs = staticSendMs,
                        FocusSendMs = focusSendMs,
                        RequestedWaitMs = requestedWaitMs,
                        ActualWaitMs = actualWaitMs,
                        LoopOverrunMs = loopOverrunMs,
                        TargetIntervalMs = updateIntervalMs,
                        EffectiveLmFrequencyHz = effectiveLmFrequencyHz,
                        PreSendComputeMs = computeMs,
                        StaticDatagramBuildMs = staticDatagramBuildMs,
                        FocusDatagramBuildMs = focusDatagramBuildMs,
                        SilencerDatagramBuildMs = silencerDatagramBuildMs,
                        SendCallMs = sendCallMs,
                        PostSendBookkeepingMs = postSendBookkeepingMs,
                        TotalSendPathMs = totalSendPathMs,
                        ThetaMode = thetaMode.ToString(),
                        TimingDiagnosticMode = timingDiagnosticMode.ToString(),
                        BottleneckHint = bottleneckHint,
                        SendProfilingMode = sendProfilingMode.ToString(),
                        SendCostHint = sendCostHint,
                        SilencerSetting = _currentSilencerSummary,
                        FreezeLmAtCurrentTheta = freezeLmAtCurrentTheta,
                        UseFixedFinalPos = useFixedFinalPos,
                        BuildSilencerDatagramInLoop = buildSilencerDatagramInLoop,
                        EnableOverlay = enableOverlay,
                        EnableRuntimeMarkers = enableRuntimeMarkers,
                        EnableCsvLogging = enableCsvLogging,
                        EnableRingBufferLogging = enableRingBufferLogging,
                        PointSpacingMode = pointSpacingMode.ToString(),
                        StepDistanceCurrentMm = stepDistanceCurrentMm,
                        StepDistanceMeanMm = stepDistanceMeanMm,
                        StepDistanceMaxMm = stepDistanceMaxMm,
                        StepDistanceMinMm = stepDistanceMinMm,
                        RequestedLmFrequencyHz = requestedLmFrequencyHz,
                        LmFrequencyDeltaHz = lmFrequencyDeltaHz,
                        LmRadiusMm = LMRadius * 1000.0f,
                        PointsPerCycle = points,
                        FrequencyHz = freq,
                        ExplorationPreset = explorationPreset.ToString(),
                        ExploratoryBaselineActive = IsExploratoryBaselineActive()
                    });
                }
            }
        }
        catch (Exception e)
        {
            _lastLoopException = e.Message;
            Debug.LogError($"1Curve diagnostic loop failed: {e.Message}");
        }
    }

    private float ComputeTheta(int freq, int points, double currentTimeMs, ref long sampleIndex)
    {
        switch (thetaMode)
        {
            case ThetaMode1C2D.SampleIndex:
                var indexInCycle = sampleIndex % points;
                sampleIndex++;
                return (float)(2.0 * Math.PI * indexInCycle / points);
            case ThetaMode1C2D.WallClock:
            default:
                var t = currentTimeMs / 1000.0;
                return (float)(2.0 * Math.PI * freq * t);
        }
    }

    private float ComputeThetaForLoop(int freq, int points, double currentTimeMs, ref long sampleIndex)
    {
        if (!freezeLmAtCurrentTheta)
        {
            return ComputeTheta(freq, points, currentTimeMs, ref sampleIndex);
        }

        if (!_hasFrozenTheta)
        {
            _frozenTheta = ComputeTheta(freq, points, currentTimeMs, ref sampleIndex);
            _hasFrozenTheta = true;
        }

        return _frozenTheta;
    }

    private static float ComputeLmOffsetZ(float theta, float lmRadius, PointSpacingMode1C2D spacingMode)
    {
        switch (spacingMode)
        {
            case PointSpacingMode1C2D.SpatialUniform:
                return ComputeSpatialUniformLmOffsetZ(theta, lmRadius);
            case PointSpacingMode1C2D.AngularUniform:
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

    private static void ComputeStepDistanceSummaryMm(int points, float lmRadius, PointSpacingMode1C2D spacingMode, out float meanMm, out float maxMm, out float minMm)
    {
        if (points <= 0 || lmRadius <= 0.0f)
        {
            meanMm = 0.0f;
            maxMm = 0.0f;
            minMm = 0.0f;
            return;
        }

        var previousOffset = ComputeLmOffsetForCycleIndex(points - 1, points, lmRadius, spacingMode);
        var sumMm = 0.0f;
        maxMm = 0.0f;
        minMm = float.MaxValue;

        for (var i = 0; i < points; i++)
        {
            var currentOffset = ComputeLmOffsetForCycleIndex(i, points, lmRadius, spacingMode);
            var stepMm = Mathf.Abs(currentOffset - previousOffset) * 1000.0f;
            sumMm += stepMm;
            maxMm = Mathf.Max(maxMm, stepMm);
            minMm = Mathf.Min(minMm, stepMm);
            previousOffset = currentOffset;
        }

        meanMm = sumMm / points;
        if (minMm == float.MaxValue) minMm = 0.0f;
    }

    private static float ComputeLmOffsetForCycleIndex(int index, int points, float lmRadius, PointSpacingMode1C2D spacingMode)
    {
        var safePoints = Mathf.Max(points, 1);
        var phaseTheta = (float)(2.0 * Math.PI * index / safePoints);
        return ComputeLmOffsetZ(phaseTheta, lmRadius, spacingMode);
    }

    private static byte? DetermineStaticIntensityForLoop(SendProfilingMode1C2D mode, float amp, bool isStaticEnabled, bool resendStatic)
    {
        switch (mode)
        {
            case SendProfilingMode1C2D.FocusOnly_Send:
                return null;
            case SendProfilingMode1C2D.StaticOnly_Send:
                return amp > 0.0f ? (byte)255 : (byte)0;
            case SendProfilingMode1C2D.FullSend:
            case SendProfilingMode1C2D.BuildOnly_NoSend:
            case SendProfilingMode1C2D.CachedFocus_Send:
            case SendProfilingMode1C2D.CachedStaticAndFocus_Send:
            default:
                if (amp > 0.0f)
                {
                    return (resendStatic || !isStaticEnabled) ? (byte)255 : null;
                }

                return isStaticEnabled ? (byte)0 : null;
        }
    }

    private static bool ShouldBuildFocusDatagram(SendProfilingMode1C2D mode, float amp)
    {
        if (amp <= 0.0f) return false;
        return mode != SendProfilingMode1C2D.StaticOnly_Send;
    }

    private static bool ShouldSendFocusDatagram(SendProfilingMode1C2D mode, float amp)
    {
        if (amp <= 0.0f) return false;
        return mode != SendProfilingMode1C2D.BuildOnly_NoSend && mode != SendProfilingMode1C2D.StaticOnly_Send;
    }

    private static bool IsLoopSendSkipped(SendProfilingMode1C2D mode)
    {
        return mode == SendProfilingMode1C2D.BuildOnly_NoSend;
    }

    private static bool ShouldReuseFocusDatagram(SendProfilingMode1C2D mode)
    {
        return mode == SendProfilingMode1C2D.CachedFocus_Send || mode == SendProfilingMode1C2D.CachedStaticAndFocus_Send;
    }

    private static bool ShouldReuseStaticDatagram(SendProfilingMode1C2D mode)
    {
        return mode == SendProfilingMode1C2D.CachedStaticAndFocus_Send;
    }

    private Static BuildStaticDatagram(byte intensity, bool allowReuse)
    {
        if (!allowReuse)
        {
            return new Static(intensity);
        }

        return intensity > 0 ? _cachedStaticOnDatagram : _cachedStaticOffDatagram;
    }

    private Focus BuildFocusDatagram(Vector3 finalPos, byte intensity, bool allowReuse)
    {
        if (allowReuse &&
            _cachedFocusDatagram != null &&
            _cachedFocusIntensity == intensity &&
            Vector3.SqrMagnitude(_cachedFocusPosition - finalPos) <= 0.0000000001f)
        {
            return _cachedFocusDatagram;
        }

        var option = new FocusOption { Intensity = new EmitIntensity(intensity) };
        var datagram = new Focus(finalPos, option);

        if (allowReuse)
        {
            _cachedFocusDatagram = datagram;
            _cachedFocusPosition = finalPos;
            _cachedFocusIntensity = intensity;
        }

        return datagram;
    }

    private int AppendLogEntry(DiagnosticLogEntry entry)
    {
        if (!enableRingBufferLogging)
        {
            return -1;
        }

        lock (_logLock)
        {
            if (_logBuffer.Length == 0) return -1;
            var writtenIndex = _logNextIndex;
            _logBuffer[_logNextIndex] = entry;
            _logNextIndex = (_logNextIndex + 1) % _logBuffer.Length;
            if (_logCount < _logBuffer.Length) _logCount++;
            return writtenIndex;
        }
    }

    private void UpdateLogEntry(int index, DiagnosticLogEntry entry)
    {
        if (!enableRingBufferLogging || index < 0)
        {
            return;
        }

        lock (_logLock)
        {
            if (_logBuffer.Length == 0) return;
            _logBuffer[index] = entry;
        }
    }

    private void PrepareLogBuffer()
    {
        _logBuffer = new DiagnosticLogEntry[Mathf.Max(256, logCapacity)];
        _logNextIndex = 0;
        _logCount = 0;
    }

    private void FlushLogToCsvIfNeeded()
    {
        if (_logFlushed) return;
        _logFlushed = true;

        if (!enableCsvLogging)
        {
            _lastLogPath = "(csv logging disabled)";
            return;
        }

        try
        {
            var outputDir = Path.Combine(GetProjectRootPath(), "_outputs", "1curve-diagnostic");
            Directory.CreateDirectory(outputDir);

            var timestamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            var fileName = $"1curve-diagnostic_{timestamp}_{preset.ToString().ToLowerInvariant()}.csv";
            var fullPath = Path.Combine(outputDir, fileName);

            DiagnosticLogEntry[] orderedEntries;
            lock (_logLock)
            {
                orderedEntries = new DiagnosticLogEntry[_logCount];
                for (var i = 0; i < _logCount; i++)
                {
                    var srcIndex = (_logNextIndex - _logCount + i + _logBuffer.Length) % _logBuffer.Length;
                    orderedEntries[i] = _logBuffer[srcIndex];
                }
            }

            using var writer = new StreamWriter(fullPath, false, new UTF8Encoding(false));
            writer.WriteLine("timestamp,elapsedMs,theta,centerX,centerY,centerZ,finalX,finalY,finalZ,amp,interLoopDtMs,actualLoopRate,requestedPointRate,requestedSendCallRate,sendCallsThisLoop,fingerX,thetaMode,totalLoopMs,computeMs,sendMs,staticSendMs,focusSendMs,requestedWaitMs,actualWaitMs,loopOverrunMs,targetIntervalMs,effectiveLmFrequencyHz,preSendComputeMs,staticDatagramBuildMs,focusDatagramBuildMs,silencerDatagramBuildMs,sendCallMs,postSendBookkeepingMs,totalSendPathMs,timingDiagnosticMode,bottleneckHint,sendProfilingMode,sendCostHint,silencerSetting,freezeLmAtCurrentTheta,useFixedFinalPos,buildSilencerDatagramInLoop,enableOverlay,enableRuntimeMarkers,enableCsvLogging,enableRingBufferLogging,pointSpacingMode,stepDistanceCurrentMm,stepDistanceMeanMm,stepDistanceMaxMm,stepDistanceMinMm,requestedLmFrequencyHz,lmFrequencyDeltaHz,lmRadiusMm,pointsPerCycle,frequencyHz,explorationPreset,exploratoryBaselineActive");
            foreach (var entry in orderedEntries)
            {
                var timestampIso = _loopStartUtc.AddMilliseconds(entry.ElapsedMs).ToString("O", CultureInfo.InvariantCulture);
                writer.WriteLine(
                    string.Join(",",
                        timestampIso,
                        entry.ElapsedMs.ToString("F3", CultureInfo.InvariantCulture),
                        entry.Theta.ToString("F6", CultureInfo.InvariantCulture),
                        entry.CenterPos.x.ToString("F6", CultureInfo.InvariantCulture),
                        entry.CenterPos.y.ToString("F6", CultureInfo.InvariantCulture),
                        entry.CenterPos.z.ToString("F6", CultureInfo.InvariantCulture),
                        entry.FinalPos.x.ToString("F6", CultureInfo.InvariantCulture),
                        entry.FinalPos.y.ToString("F6", CultureInfo.InvariantCulture),
                        entry.FinalPos.z.ToString("F6", CultureInfo.InvariantCulture),
                        entry.Amp.ToString("F4", CultureInfo.InvariantCulture),
                        entry.InterLoopDtMs.ToString("F4", CultureInfo.InvariantCulture),
                        entry.ActualLoopRate.ToString("F3", CultureInfo.InvariantCulture),
                        entry.RequestedPointRate.ToString("F3", CultureInfo.InvariantCulture),
                        entry.RequestedSendCallRate.ToString("F3", CultureInfo.InvariantCulture),
                        entry.SendCallsThisLoop.ToString(CultureInfo.InvariantCulture),
                        entry.FingerX.ToString("F6", CultureInfo.InvariantCulture),
                        QuoteCsv(entry.ThetaMode),
                        entry.TotalLoopMs.ToString("F4", CultureInfo.InvariantCulture),
                        entry.ComputeMs.ToString("F4", CultureInfo.InvariantCulture),
                        entry.SendMs.ToString("F4", CultureInfo.InvariantCulture),
                        entry.StaticSendMs.ToString("F4", CultureInfo.InvariantCulture),
                        entry.FocusSendMs.ToString("F4", CultureInfo.InvariantCulture),
                        entry.RequestedWaitMs.ToString("F4", CultureInfo.InvariantCulture),
                        entry.ActualWaitMs.ToString("F4", CultureInfo.InvariantCulture),
                        entry.LoopOverrunMs.ToString("F4", CultureInfo.InvariantCulture),
                        entry.TargetIntervalMs.ToString("F4", CultureInfo.InvariantCulture),
                        entry.EffectiveLmFrequencyHz.ToString("F4", CultureInfo.InvariantCulture),
                        entry.PreSendComputeMs.ToString("F4", CultureInfo.InvariantCulture),
                        entry.StaticDatagramBuildMs.ToString("F4", CultureInfo.InvariantCulture),
                        entry.FocusDatagramBuildMs.ToString("F4", CultureInfo.InvariantCulture),
                        entry.SilencerDatagramBuildMs.ToString("F4", CultureInfo.InvariantCulture),
                        entry.SendCallMs.ToString("F4", CultureInfo.InvariantCulture),
                        entry.PostSendBookkeepingMs.ToString("F4", CultureInfo.InvariantCulture),
                        entry.TotalSendPathMs.ToString("F4", CultureInfo.InvariantCulture),
                        QuoteCsv(entry.TimingDiagnosticMode),
                        QuoteCsv(entry.BottleneckHint),
                        QuoteCsv(entry.SendProfilingMode),
                        QuoteCsv(entry.SendCostHint),
                        QuoteCsv(entry.SilencerSetting),
                        entry.FreezeLmAtCurrentTheta ? "true" : "false",
                        entry.UseFixedFinalPos ? "true" : "false",
                        entry.BuildSilencerDatagramInLoop ? "true" : "false",
                        entry.EnableOverlay ? "true" : "false",
                        entry.EnableRuntimeMarkers ? "true" : "false",
                        entry.EnableCsvLogging ? "true" : "false",
                        entry.EnableRingBufferLogging ? "true" : "false",
                        QuoteCsv(entry.PointSpacingMode),
                        entry.StepDistanceCurrentMm.ToString("F4", CultureInfo.InvariantCulture),
                        entry.StepDistanceMeanMm.ToString("F4", CultureInfo.InvariantCulture),
                        entry.StepDistanceMaxMm.ToString("F4", CultureInfo.InvariantCulture),
                        entry.StepDistanceMinMm.ToString("F4", CultureInfo.InvariantCulture),
                        entry.RequestedLmFrequencyHz.ToString("F4", CultureInfo.InvariantCulture),
                        entry.LmFrequencyDeltaHz.ToString("F4", CultureInfo.InvariantCulture),
                        entry.LmRadiusMm.ToString("F4", CultureInfo.InvariantCulture),
                        entry.PointsPerCycle.ToString(CultureInfo.InvariantCulture),
                        entry.FrequencyHz.ToString(CultureInfo.InvariantCulture),
                        QuoteCsv(entry.ExplorationPreset),
                        entry.ExploratoryBaselineActive ? "true" : "false"
                    )
                );
            }

            _lastLogPath = fullPath;
            Debug.Log($"1Curve diagnostic CSV saved: {fullPath}");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Failed to save 1Curve diagnostic CSV: {e.Message}");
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
        if (textMethod != null)
        {
            var strVal = (_displayStrength * 100.0f).ToString("F0", CultureInfo.InvariantCulture);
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
    }

    private void ReportRequestedRateWarning(bool force)
    {
        var key = $"{Frequency}|{PointsPerCycle}|{resendStaticEveryLoop}|{taskCeilingHz}";
        if (!force && key == _lastCeilingWarningKey) return;
        _lastCeilingWarningKey = key;

        if (RequestedSendCallRate > taskCeilingHz)
        {
            Debug.LogWarning(
                $"1Curve diagnostic requestedSendCallRate={RequestedSendCallRate:F1} Hz exceeds taskCeilingHz={taskCeilingHz:F1} Hz. " +
                $"requestedPointRate={RequestedPointRate:F1} Hz, resendStaticEveryLoop={resendStaticEveryLoop}."
            );
        }
    }

    private void OnGUI()
    {
        if (!enableOverlay) return;

        _diagnosticGuiStyle ??= new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            richText = true,
            wordWrap = true
        };

        var boxRect = new Rect(12, 12, 1000, 500);
        var previousColor = GUI.color;
        GUI.color = RequestedSendCallRate > taskCeilingHz
            ? new Color(1.0f, 0.82f, 0.82f, 0.95f)
            : new Color(0.95f, 0.95f, 0.95f, 0.90f);
        GUI.Box(boxRect, GUIContent.none);
        GUI.color = previousColor;

        GUI.Label(new Rect(24, 22, 976, 476), BuildDiagnosticOverlayText(), _diagnosticGuiStyle);
    }

    private string BuildDiagnosticOverlayText()
    {
        var builder = new StringBuilder(896);
        builder.AppendLine($"Preset={preset}  useFixedFingerX={useFixedFingerX}  fixedFingerX={fixedFingerX.ToString("F4", CultureInfo.InvariantCulture)} m");
        builder.AppendLine($"explorationPreset={explorationPreset}  exploratoryBaselineActive={IsExploratoryBaselineActive()}");
        builder.AppendLine($"thetaMode={thetaMode}  pointSpacingMode={pointSpacingMode}  Frequency={Frequency} Hz  PointsPerCycle={PointsPerCycle}  LMRadius={LMRadius.ToString("F4", CultureInfo.InvariantCulture)} m");
        builder.AppendLine($"timingDiagnosticMode={timingDiagnosticMode}  sendProfilingMode={sendProfilingMode}  requestedLmFrequencyHz={_requestedLmFrequencyHz.ToString("F3", CultureInfo.InvariantCulture)}  effectiveLmFrequencyHz={_effectiveLmFrequencyHz.ToString("F3", CultureInfo.InvariantCulture)}");
        builder.AppendLine($"lmFrequencyDeltaHz={_lmFrequencyDeltaHz.ToString("F3", CultureInfo.InvariantCulture)}  stepDistance axis=LM z offset");
        builder.AppendLine($"bottleneckHint={_currentBottleneckHint}  sendCostHint={_currentSendCostHint}");
        builder.AppendLine($"requestedPointRate={RequestedPointRate.ToString("F1", CultureInfo.InvariantCulture)} Hz  requestedSendCallRate={RequestedSendCallRate.ToString("F1", CultureInfo.InvariantCulture)} Hz");
        builder.AppendLine($"taskCeilingHz={taskCeilingHz.ToString("F1", CultureInfo.InvariantCulture)} Hz  <color={(RequestedSendCallRate > taskCeilingHz ? "red" : "green")}>ceilingStatus={(RequestedSendCallRate > taskCeilingHz ? "OVER" : "OK")}</color>");
        builder.AppendLine($"actualLoopRate={_actualLoopRate.ToString("F1", CultureInfo.InvariantCulture)} Hz  inter-loop dt={_interLoopDtMs.ToString("F3", CultureInfo.InvariantCulture)} ms  lateLoopCount={_lateLoopCount}");
        builder.AppendLine($"stepDistanceCurrentMm={_stepDistanceCurrentMm.ToString("F3", CultureInfo.InvariantCulture)}  stepDistanceMeanMm={_stepDistanceMeanMm.ToString("F3", CultureInfo.InvariantCulture)}  stepDistanceMaxMm={_stepDistanceMaxMm.ToString("F3", CultureInfo.InvariantCulture)}  stepDistanceMinMm={_stepDistanceMinMm.ToString("F3", CultureInfo.InvariantCulture)}");
        builder.AppendLine($"totalLoopMs={_totalLoopMs.ToString("F3", CultureInfo.InvariantCulture)}  computeMs={_computeMs.ToString("F3", CultureInfo.InvariantCulture)}  sendMs={_sendMs.ToString("F3", CultureInfo.InvariantCulture)}");
        builder.AppendLine($"staticSendMs={_staticSendMs.ToString("F3", CultureInfo.InvariantCulture)}  focusSendMs={_focusSendMs.ToString("F3", CultureInfo.InvariantCulture)}  sendCallsThisLoop={_lastSendCallsThisLoop}");
        builder.AppendLine($"preSendComputeMs={_preSendComputeMs.ToString("F3", CultureInfo.InvariantCulture)}  staticDatagramBuildMs={_staticDatagramBuildMs.ToString("F3", CultureInfo.InvariantCulture)}  focusDatagramBuildMs={_focusDatagramBuildMs.ToString("F3", CultureInfo.InvariantCulture)}");
        builder.AppendLine($"silencerDatagramBuildMs={_silencerDatagramBuildMs.ToString("F3", CultureInfo.InvariantCulture)}  sendCallMs={_sendCallMs.ToString("F3", CultureInfo.InvariantCulture)}  postSendBookkeepingMs={_postSendBookkeepingMs.ToString("F3", CultureInfo.InvariantCulture)}");
        builder.AppendLine($"totalSendPathMs={_totalSendPathMs.ToString("F3", CultureInfo.InvariantCulture)}  buildSilencerDatagramInLoop={buildSilencerDatagramInLoop}");
        if (sendProfilingMode == SendProfilingMode1C2D.BuildOnly_NoSend)
        {
            builder.AppendLine("<color=yellow>BuildOnly_NoSend active: loop send suppressed, output cleared once on entry/start.</color>");
        }
        builder.AppendLine($"targetIntervalMs={_targetIntervalMs.ToString("F3", CultureInfo.InvariantCulture)}  requestedWaitMs={_requestedWaitMs.ToString("F3", CultureInfo.InvariantCulture)}  actualWaitMs={_actualWaitMs.ToString("F3", CultureInfo.InvariantCulture)}");
        builder.AppendLine($"loopOverrunMs={_loopOverrunMs.ToString("F3", CultureInfo.InvariantCulture)}  resendStaticEveryLoop={resendStaticEveryLoop}");
        builder.AppendLine($"currentFingerX={_currentFingerX.ToString("F4", CultureInfo.InvariantCulture)} m  amp={_currentAmp.ToString("F3", CultureInfo.InvariantCulture)}  theta={_currentTheta.ToString("F3", CultureInfo.InvariantCulture)} rad");
        builder.AppendLine($"freezeLmAtCurrentTheta={freezeLmAtCurrentTheta}  useFixedFinalPos={useFixedFinalPos}  fixedFinalPos={FormatVector(fixedFinalPos)}");
        builder.AppendLine($"overlay={enableOverlay}  runtimeMarkers={enableRuntimeMarkers}  csvLogging={enableCsvLogging}  ringBufferLogging={enableRingBufferLogging}");
        builder.AppendLine($"centerPos={FormatVector(CurrentCenterPosition)}  finalPos={FormatVector(CurrentFinalPosition)}");
        builder.AppendLine($"silencer={_currentSilencerSummary}");
        builder.AppendLine($"logPath={(string.IsNullOrEmpty(_lastLogPath) ? "(pending flush)" : _lastLogPath)}");

        if (!string.IsNullOrEmpty(_lastLoopException))
        {
            builder.AppendLine($"<color=red>loopError={_lastLoopException}</color>");
        }

        return builder.ToString();
    }

    private static string FormatVector(Vector3 value)
    {
        return $"({value.x:F4}, {value.y:F4}, {value.z:F4})";
    }

    public double RequestedPointRate => (double)Mathf.Max(Frequency, 1) * Mathf.Max(PointsPerCycle, 1);

    public double RequestedSendCallRate => RequestedPointRate * (resendStaticEveryLoop ? 2.0 : 1.0);

    private static bool UsesWait(TimingDiagnosticMode1C2D mode)
    {
        return mode == TimingDiagnosticMode1C2D.Normal || mode == TimingDiagnosticMode1C2D.NoSend_KeepWait;
    }

    private static bool UsesSend(TimingDiagnosticMode1C2D mode)
    {
        return mode == TimingDiagnosticMode1C2D.Normal || mode == TimingDiagnosticMode1C2D.Send_NoWait;
    }

    private static bool IsNoSendMode(TimingDiagnosticMode1C2D mode)
    {
        return mode == TimingDiagnosticMode1C2D.NoSend_KeepWait || mode == TimingDiagnosticMode1C2D.NoSend_NoWait;
    }

    private bool IsExploratoryBaselineActive()
    {
        return thetaMode == ThetaMode1C2D.SampleIndex &&
               !resendStaticEveryLoop &&
               timingDiagnosticMode == TimingDiagnosticMode1C2D.Normal &&
               sendProfilingMode == SendProfilingMode1C2D.FullSend;
    }

    private static string ClassifyBottleneck(float totalLoopMs, float sendMs, float actualWaitMs, TimingDiagnosticMode1C2D mode)
    {
        if (totalLoopMs <= 0.0001f) return "Unclear";

        var sendRatio = sendMs / totalLoopMs;
        var waitRatio = actualWaitMs / totalLoopMs;

        // Simple heuristic for quick triage:
        // - One side >55% of the loop and the other side <25% => dominant bottleneck.
        // - Both >=25% => mixed contribution.
        if (!UsesSend(mode) && waitRatio >= 0.55f) return "Wait-bound";
        if (!UsesWait(mode) && sendRatio >= 0.55f) return "Send-bound";
        if (sendRatio >= 0.55f && waitRatio < 0.25f) return "Send-bound";
        if (waitRatio >= 0.55f && sendRatio < 0.25f) return "Wait-bound";
        if (sendRatio >= 0.25f && waitRatio >= 0.25f) return "Mixed";
        return "Unclear";
    }

    private static string ClassifySendCost(float totalSendPathMs, float datagramBuildMs, float sendCallMs, float postSendBookkeepingMs)
    {
        if (totalSendPathMs <= 0.0001f) return "Unclear";

        var buildRatio = datagramBuildMs / totalSendPathMs;
        var sendRatio = sendCallMs / totalSendPathMs;
        var debugRatio = postSendBookkeepingMs / totalSendPathMs;

        // Simple heuristic for send-path triage:
        // - One phase >55% and the others <25% => dominant cost.
        // - Multiple phases >=25% => mixed cost.
        if (buildRatio >= 0.55f && sendRatio < 0.25f && debugRatio < 0.25f) return "Datagram-build-bound";
        if (sendRatio >= 0.55f && buildRatio < 0.25f && debugRatio < 0.25f) return "Send-call-bound";
        if (debugRatio >= 0.35f && buildRatio < 0.35f && sendRatio < 0.45f) return "Debug-overhead";
        if ((buildRatio >= 0.25f && sendRatio >= 0.25f) ||
            (buildRatio >= 0.25f && debugRatio >= 0.25f) ||
            (sendRatio >= 0.25f && debugRatio >= 0.25f))
        {
            return "Mixed";
        }

        return "Unclear";
    }
}
