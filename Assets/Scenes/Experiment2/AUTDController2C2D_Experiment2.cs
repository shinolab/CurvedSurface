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

public enum SendMode2C2DExperiment2
{
    AwaitOrSyncBaseline,
    NoAwaitFireAndForget
}

public enum ComparePreset2C2DExperiment2
{
    AwaitLike90Hz,
    NoAwait500Hz,
    Manual
}

public enum Experiment2ThetaMode2C2D
{
    WallClock,
    SampleIndex
}

public enum Experiment2PointSpacingMode2C2D
{
    AngularUniform,
    SpatialUniform
}

public class AUTDController2C2D_Experiment2 : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Experiment2Manager2C2D _manager;
    [SerializeField] private TextMeshProUGUI textMethod;
    [SerializeField] private GameObject focusVisualizer;

    [Header("Preset")]
    [SerializeField] private ComparePreset2C2DExperiment2 preset = ComparePreset2C2DExperiment2.NoAwait500Hz;
    [SerializeField] private bool applyPresetOnStart = true;

    [Header("Input Settings")]
    [SerializeField] private float touchFrameWidth = 0.3465f;
    [SerializeField] private bool useFixedFingerX = false;
    [SerializeField] private float fixedFingerX = 0.0f;

    [Header("Send Compare")]
    [SerializeField] private SendMode2C2DExperiment2 sendMode = SendMode2C2DExperiment2.NoAwaitFireAndForget;
    [SerializeField] private bool matchBaseNoAwaitSendBehavior = true;
    [SerializeField] private bool dropFocusSendsWhenInactive = true;

    [Header("Haptic Settings (STM)")]
    [Range(1, 100)] public int Frequency = 5;
    [Range(4, 200)] public int PointsPerCycle = 100;
    [Range(0.001f, 0.01f)] public float LMRadius = 0.003f;
    [SerializeField] private Experiment2ThetaMode2C2D thetaMode = Experiment2ThetaMode2C2D.SampleIndex;
    [SerializeField] private Experiment2PointSpacingMode2C2D pointSpacingMode = Experiment2PointSpacingMode2C2D.SpatialUniform;
    [SerializeField] private bool resendStaticEveryLoop = false;

    [Header("Runtime Info")]
    [SerializeField] private bool showRuntimeInfo = false;

    private volatile float _currentFingerX;
    private volatile float _delay;
    private volatile float _halfCurveLength;
    private volatile float _curveRadius;
    private volatile float _curveHeightDepth;
    private volatile float _curveDistance;
    private volatile float _fingerRadius;
    private volatile float _gap;
    private volatile int _flagLM;
    private volatile bool _flagVideoConvex;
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
    private volatile float _currentCurveCenterX;
    private volatile float _currentLocalFingerX;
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
    private volatile bool _isStaticEnabled;
    private volatile bool _stimulusActive;
    private bool _shutdownRequested;
    private readonly object _autdSendLock = new();
    private volatile int _sendGeneration;
    private int _queuedFocusSends;
    private int _completedFocusSends;
    private int _droppedFocusSends;

    private int _timingResetRequested;
    private int _lastFrequency;
    private int _lastPointsPerCycle;
    private Experiment2ThetaMode2C2D _lastThetaMode;
    private ComparePreset2C2DExperiment2 _lastAppliedPreset = ComparePreset2C2DExperiment2.Manual;
    private GUIStyle _runtimeInfoStyle;

    public Vector3 CurrentTargetPosition => CurrentCenterPosition;
    public Vector3 CurrentCenterPosition => new Vector3(_currentCenterX, _currentCenterY, _currentCenterZ);
    public Vector3 CurrentFinalPosition => new Vector3(_currentFinalX, _currentFinalY, _currentFinalZ);
    public Vector3 CurrentPositionCenterPosition => new Vector3(_currentPositionCenterX, _currentPositionCenterY, _currentPositionCenterZ);
    public Vector3 CurrentStrengthCenterPosition => new Vector3(_currentStrengthCenterX, _currentStrengthCenterY, _currentStrengthCenterZ);
    public float CurrentFingerX => _currentFingerX;
    public float CurrentCurveCenterX => _currentCurveCenterX;
    public float CurrentLocalFingerX => _currentLocalFingerX;
    public float CurrentLocalPositionFocusX => _currentLocalPositionFocusX;
    public float CurrentIntensity => _currentAmp;
    public float ActualLoopRate => _actualLoopRate;
    public float ActualEnqueueRate => _actualEnqueueRate;
    public float EffectiveLmFrequencyHz => _effectiveLmFrequencyHz;
    public float ActualLoopDtMs => _actualLoopDtMs;
    public float CurrentTheta => _currentTheta;
    public bool UsesPositionComponent => _currentUsesPositionComponent == 1;
    public bool UsesStrengthComponent => _currentUsesStrengthComponent == 1;
    public bool IsStimulusActive => _stimulusActive;
    public bool IsAutdReady => _autd != null;
    public bool IsStaticEnabled => _isStaticEnabled;
    public bool ResendStaticEveryLoop => resendStaticEveryLoop;
    public bool MatchBaseNoAwaitSendBehavior => matchBaseNoAwaitSendBehavior;
    public bool DropFocusSendsWhenInactive => dropFocusSendsWhenInactive;
    public int QueuedFocusSends => Volatile.Read(ref _queuedFocusSends);
    public int CompletedFocusSends => Volatile.Read(ref _completedFocusSends);
    public int DroppedFocusSends => Volatile.Read(ref _droppedFocusSends);
    public string SendModeName => sendMode.ToString();
    public string ThetaModeName => thetaMode.ToString();
    public string PointSpacingModeName => pointSpacingMode.ToString();
    public double RequestedPointRate => (double)Mathf.Max(Frequency, 1) * Mathf.Max(PointsPerCycle, 1);

    public string AutdOutputState
    {
        get
        {
            if (_autd == null) return "AUTD not ready";
            if (!_stimulusActive) return _isStaticEnabled ? "Static unexpectedly on while inactive" : "Off";
            return _isStaticEnabled ? "Stimulus active" : "Active, waiting for in-range focus";
        }
    }

    private string SendModeRuntimeLabel => sendMode == SendMode2C2DExperiment2.NoAwaitFireAndForget
        ? "NoAwaitFireAndForget"
        : "AwaitOrSyncBaseline";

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
            if (wasActive || _isStaticEnabled)
            {
                SendStaticSafely(0);
            }

            _currentAmp = 0.0f;
            _displayStrength = 0.0f;
        }
    }

    private void Awake()
    {
        if (applyPresetOnStart && preset != ComparePreset2C2DExperiment2.Manual)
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
            Debug.Log($"Experiment2 two-convex spatial resolution initialized. preset={preset}, sendMode={SendModeRuntimeLabel}, requestedPointRate={RequestedPointRate:F1}Hz");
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
            if (managerObj != null) _manager = managerObj.GetComponent<Experiment2Manager2C2D>();
        }

        _lastFrequency = Frequency;
        _lastPointsPerCycle = PointsPerCycle;
        _lastThetaMode = thetaMode;

        _cts = new CancellationTokenSource();
        _hapticTask = Task.Run(() => HapticLoop(_cts.Token));
    }

    private void Update()
    {
        if (preset != _lastAppliedPreset && preset != ComparePreset2C2DExperiment2.Manual)
        {
            ApplyPreset(preset);
        }
        else if (preset == ComparePreset2C2DExperiment2.Manual)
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
                SendStaticSafely(0);
                _autd.Dispose();
                _autd = null;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Experiment2 shutdown encountered an error: {e.Message}");
        }
    }

    private void ApplyPreset(ComparePreset2C2DExperiment2 targetPreset)
    {
        switch (targetPreset)
        {
            case ComparePreset2C2DExperiment2.AwaitLike90Hz:
                Frequency = 5;
                PointsPerCycle = 18;
                LMRadius = 0.003f;
                sendMode = SendMode2C2DExperiment2.AwaitOrSyncBaseline;
                thetaMode = Experiment2ThetaMode2C2D.SampleIndex;
                pointSpacingMode = Experiment2PointSpacingMode2C2D.SpatialUniform;
                resendStaticEveryLoop = false;
                break;
            case ComparePreset2C2DExperiment2.NoAwait500Hz:
                Frequency = 5;
                PointsPerCycle = 100;
                LMRadius = 0.003f;
                sendMode = SendMode2C2DExperiment2.NoAwaitFireAndForget;
                thetaMode = Experiment2ThetaMode2C2D.SampleIndex;
                pointSpacingMode = Experiment2PointSpacingMode2C2D.SpatialUniform;
                resendStaticEveryLoop = false;
                break;
            case ComparePreset2C2DExperiment2.Manual:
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
        _curveHeightDepth = _manager.CurveHeightDepth;
        _curveDistance = _manager.CurveDistance;
        _fingerRadius = _manager.FingerRadius;
        var plane = _manager.PlaneYZ;
        _planeX = plane.x;
        _planeY = plane.y;
        _planeZ = plane.z;
        _flagLM = _manager.FlagLM;
        _flagVideoConvex = _manager.FlagVideoConvex;
        _gap = _manager.Gap;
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
        long sampleIndex = 0;
        double previousLoopStartMs = -1.0;
        double rateWindowStartMs = 0.0;
        var rateWindowLoopCount = 0;
        var rateWindowEnqueueCount = 0;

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

                var fX = _currentFingerX;
                var curveDistance = _curveDistance;
                var curveCenterX = fX <= 0.0f ? -curveDistance * 0.5f : curveDistance * 0.5f;
                var localFingerX = fX - curveCenterX;
                var theta = ComputeThetaForLoop(freq, points, loopStartMs, ref sampleIndex);
                var lmOffsetZ = ComputeLmOffsetZ(theta, LMRadius, pointSpacingMode);

                var delay = _delay;
                var halfLen = _halfCurveLength;
                var fingerRadius = _fingerRadius;
                var curveRadius = _curveRadius;
                var planeYZ = new Vector3(_planeX, _planeY, _planeZ);
                var mode = _flagLM;

                Vector3 centerPos;
                var positionCenterPos = new Vector3(fX, planeYZ.y + fingerRadius, planeYZ.z);
                var strengthCenterPos = new Vector3(fX, 0.0f, 0.0f) + planeYZ;
                var localPositionFocusX = 0.0f;
                var usesPositionComponent = false;
                var usesStrengthComponent = false;
                float amp;

                if (Mathf.Abs(localFingerX * delay) <= halfLen)
                {
                    localPositionFocusX = delay * localFingerX;
                    var positionFocusX = curveCenterX + localPositionFocusX;
                    var fingerToFocusX = fX - positionFocusX;
                    var root = Mathf.Sqrt(Mathf.Max(0.0f, fingerRadius * fingerRadius - fingerToFocusX * fingerToFocusX));
                    var positionFocusY = fingerRadius - root;

                    positionCenterPos = new Vector3(positionFocusX, positionFocusY, 0.0f) + planeYZ;
                    strengthCenterPos = new Vector3(fX, 0.0f, 0.0f) + planeYZ;

                    var strengthVal = Mathf.Clamp01(CalculateStrengthForCurve(true, localPositionFocusX, curveRadius, halfLen));

                    switch (mode)
                    {
                        case 0:
                            centerPos = positionCenterPos;
                            amp = 1.0f;
                            usesPositionComponent = true;
                            _displayStrength = 0.0f;
                            break;
                        case 1:
                            centerPos = strengthCenterPos;
                            amp = strengthVal;
                            usesStrengthComponent = true;
                            _displayStrength = strengthVal;
                            break;
                        default:
                            centerPos = positionCenterPos;
                            amp = 1.0f;
                            usesPositionComponent = true;
                            _displayStrength = 0.0f;
                            break;
                    }
                }
                else
                {
                    centerPos = new Vector3(fX, planeYZ.y + fingerRadius, planeYZ.z);
                    amp = 0.0f;
                    _displayStrength = 0.0f;
                }

                if (!_stimulusActive)
                {
                    amp = 0.0f;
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
                _currentCurveCenterX = curveCenterX;
                _currentLocalFingerX = localFingerX;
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
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Experiment2 haptic loop failed: {e.Message}");
        }
    }

    private void EnqueueFocusSend(Vector3 finalPos, FocusOption option)
    {
        var focus = new Focus(finalPos, option);
        switch (sendMode)
        {
            case SendMode2C2DExperiment2.NoAwaitFireAndForget:
                if (dropFocusSendsWhenInactive && !_stimulusActive)
                {
                    Interlocked.Increment(ref _droppedFocusSends);
                    return;
                }

                var sendGeneration = _sendGeneration;
                Interlocked.Increment(ref _queuedFocusSends);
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

                        if (matchBaseNoAwaitSendBehavior)
                        {
                            _autd?.Send(focus);
                        }
                        else
                        {
                            lock (_autdSendLock)
                            {
                                _autd?.Send(focus);
                            }
                        }

                        Interlocked.Increment(ref _completedFocusSends);
                    }
                    catch
                    {
                        // Fire-and-forget compare mode intentionally does not await each send completion.
                    }
                    finally
                    {
                        Interlocked.Decrement(ref _queuedFocusSends);
                    }
                });
                break;
            case SendMode2C2DExperiment2.AwaitOrSyncBaseline:
            default:
                _autd?.Send(focus);
                break;
        }
    }

    private void SendStaticSafely(int intensity)
    {
        try
        {
            var intensityByte = (byte)Mathf.Clamp(intensity, 0, 255);

            _autd?.Send(new Static(intensityByte));
            _isStaticEnabled = intensityByte > 0;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Experiment2 Static({intensity}) send failed: {e.Message}");
        }
    }

    private float ComputeThetaForLoop(int freq, int points, double currentTimeMs, ref long sampleIndex)
    {
        switch (thetaMode)
        {
            case Experiment2ThetaMode2C2D.SampleIndex:
                var indexInCycle = sampleIndex % points;
                sampleIndex++;
                return (float)(2.0 * Math.PI * indexInCycle / points);
            case Experiment2ThetaMode2C2D.WallClock:
            default:
                var t = currentTimeMs / 1000.0;
                return (float)(2.0 * Math.PI * freq * t);
        }
    }

    private static float ComputeLmOffsetZ(float theta, float lmRadius, Experiment2PointSpacingMode2C2D spacingMode)
    {
        return spacingMode switch
        {
            Experiment2PointSpacingMode2C2D.SpatialUniform => ComputeSpatialUniformLmOffsetZ(theta, lmRadius),
            _ => lmRadius * Mathf.Sin(theta)
        };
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
        textMethod.text = _flagLM == 0
            ? "Position (CPC)"
            : $"Strength (CSC): {strVal}%";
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

        GUI.Box(new Rect(12, 12, 760, 270), GUIContent.none);
        GUI.Label(new Rect(24, 22, 736, 246), BuildRuntimeInfoText(), _runtimeInfoStyle);
    }

    private string BuildRuntimeInfoText()
    {
        var builder = new StringBuilder(512);
        builder.AppendLine("Scene: Experiment2_TwoConvexSpatialResolution");
        builder.AppendLine($"StimulusActive={_stimulusActive}  AUTDReady={(_autd != null)}  Output={AutdOutputState}");
        builder.AppendLine($"Preset={preset}  SendMode={SendModeRuntimeLabel}");
        builder.AppendLine($"matchBaseNoAwaitSendBehavior={matchBaseNoAwaitSendBehavior}  dropFocusSendsWhenInactive={dropFocusSendsWhenInactive}");
        builder.AppendLine($"isStaticEnabled={_isStaticEnabled}  queuedFocusSends={_queuedFocusSends}  completedFocusSends={_completedFocusSends}  droppedFocusSends={_droppedFocusSends}");
        builder.AppendLine($"Frequency={Frequency}Hz  PointsPerCycle={PointsPerCycle}  LMRadius={LMRadius:F4}m");
        builder.AppendLine($"requestedPointRate={RequestedPointRate:F1}Hz  actualLoopRate={_actualLoopRate:F1}Hz  actualEnqueueRate={_actualEnqueueRate:F1}Hz");
        builder.AppendLine($"effectiveLmFrequencyHz={_effectiveLmFrequencyHz:F3}  thetaMode={thetaMode}  pointSpacingMode={pointSpacingMode}");
        builder.AppendLine($"CurveRadius={_curveRadius * 1000.0f:F1}mm  Height={_curveHeightDepth * 1000.0f:F1}mm  CurveDistance={_curveDistance * 1000.0f:F1}mm");
        builder.AppendLine($"currentFingerX={_currentFingerX:F4}m  selectedCurveCenterX={_currentCurveCenterX:F4}m  localFingerX={_currentLocalFingerX:F4}m");
        builder.AppendLine($"centerPos={FormatVector(CurrentCenterPosition)}  finalPos={FormatVector(CurrentFinalPosition)}  amp={_currentAmp:F3}");
        builder.AppendLine($"resendStaticEveryLoop={resendStaticEveryLoop}  useFixedFingerX={useFixedFingerX}  fixedFingerX={fixedFingerX:F4}m  loopDt={_actualLoopDtMs:F3}ms");
        return builder.ToString();
    }

    private static string FormatVector(Vector3 value)
    {
        return $"({value.x:F4}, {value.y:F4}, {value.z:F4})";
    }
}
