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

public enum SendMode2C2DWTheta
{
    AwaitOrSyncBaseline,
    NoAwaitFireAndForget
}

public enum WThetaThetaMode2C2D
{
    WallClock,
    SampleIndex
}

public enum WThetaPointSpacingMode2C2D
{
    AngularUniform,
    SpatialUniform
}

public class AUTDController2C2D_WTheta : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Manager2C2D_WTheta _manager;
    [SerializeField] private TextMeshProUGUI textMethod;
    [SerializeField] private TextMeshProUGUI textDebug;
    [SerializeField] private GameObject focusVisualizer;

    [Header("Input Settings")]
    [SerializeField] private float touchFrameWidth = 0.3465f;
    [SerializeField] private bool useFixedFingerX = false;
    [SerializeField] private float fixedFingerX = 0.0f;

    [Header("Send Mode")]
    [SerializeField] private SendMode2C2DWTheta sendMode = SendMode2C2DWTheta.NoAwaitFireAndForget;

    [Header("Haptic Settings (STM)")]
    [Tooltip("Vibration frequency (Hz)")]
    [Range(1, 100)] public int Frequency = 5;

    [Tooltip("Points per cycle")]
    [Range(4, 200)] public int PointsPerCycle = 100;

    [Tooltip("Linear LM radius (meters)")]
    [Range(0.001f, 0.01f)] public float LMRadius = 0.003f;

    [SerializeField] private WThetaThetaMode2C2D thetaMode = WThetaThetaMode2C2D.SampleIndex;
    [SerializeField] private WThetaPointSpacingMode2C2D pointSpacingMode = WThetaPointSpacingMode2C2D.SpatialUniform;
    [SerializeField] private bool resendStaticEveryLoop = false;

    [Header("Runtime Info")]
    [SerializeField] private bool showRuntimeInfo = true;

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
    private volatile float _currentPAngle;
    private volatile float _lmTheta;
    private volatile float _phi;
    private volatile float _actualLoopRate;
    private volatile float _actualEnqueueRate;
    private volatile float _interLoopDtMs;
    private volatile float _effectiveLmFrequencyHz;
    private volatile int _stimulusActive;

    private Controller<AUTD3Sharp.Link.TwinCAT> _autd;
    private CancellationTokenSource _cts;
    private Task _hapticTask;
    private bool _shutdownRequested;
    private bool _isStaticEnabled;
    private readonly object _autdSendLock = new();

    private int _timingResetRequested;
    private int _lastFrequency;
    private int _lastPointsPerCycle;
    private WThetaThetaMode2C2D _lastThetaMode;

    private long _loopStartTimestamp;
    private long _inFlightCount;
    private long _enqueuedCount;
    private long _completedCount;
    private long _faultedCount;
    private long _maxObservedInFlight;
    private long _latestEnqueuedSeq;
    private long _latestCompletedSeq;
    private long _lastEnqueueTimestamp;
    private long _lastCompleteTimestamp;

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
    public float CurrentAmp => _currentAmp;
    public float ActualLoopRate => _actualLoopRate;
    public float ActualEnqueueRate => _actualEnqueueRate;
    public float EffectiveLmFrequencyHz => _effectiveLmFrequencyHz;
    public bool IsStimulusActive => _stimulusActive == 1;
    public string SendModeName => sendMode.ToString();
    public double RequestedPointRate => (double)Mathf.Max(Frequency, 1) * Mathf.Max(PointsPerCycle, 1);
    private string SendModeRuntimeLabel => sendMode == SendMode2C2DWTheta.NoAwaitFireAndForget
        ? "NoAwaitFireAndForget (Task.Run fallback)"
        : "AwaitOrSyncBaseline (sync Send)";

    private void Awake()
    {
        try
        {
            var devices = FindObjectsByType<AUTD3Device>(FindObjectsSortMode.InstanceID)
                .OrderBy(obj => obj.ID)
                .Select(obj => new AUTD3(pos: obj.transform.position, rot: obj.transform.rotation));

            _autd = Controller.Open(devices, new AUTD3Sharp.Link.TwinCAT());
            SendStaticSafely(0);
            Debug.Log($"2Curves WTheta initialized. sendMode={SendModeRuntimeLabel}, Freq={Frequency}Hz, Points={PointsPerCycle}, LMRadius={LMRadius:F4}m, Theta={thetaMode}, Spacing={pointSpacingMode}, resendStaticEveryLoop={resendStaticEveryLoop}");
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
            if (managerObj != null) _manager = managerObj.GetComponent<Manager2C2D_WTheta>();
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
        UpdateSelectedCurveStateForCurrentFinger();
        HandleTimingConfigurationChanges();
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

            lock (_autdSendLock)
            {
                if (_autd != null)
                {
                    _autd.Send(new Static(0));
                    _autd.Dispose();
                    _autd = null;
                    _isStaticEnabled = false;
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"2Curves WTheta shutdown encountered an error: {e.Message}");
        }
    }

    private void SyncManagerParameters()
    {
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
        _geometryValid = _manager.IsGeometryValid ? 1 : 0;

        var planeYZ = _manager.PlaneYZ;
        _planeX = planeYZ.x;
        _planeY = planeYZ.y;
        _planeZ = planeYZ.z;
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

    private void UpdateSelectedCurveStateForCurrentFinger()
    {
        var curveCenterX = _currentFingerX <= 0.0f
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
        Interlocked.Exchange(ref _loopStartTimestamp, Stopwatch.GetTimestamp());

        double nextUpdateTimeMs = 0.0;
        double previousLoopStartMs = -1.0;
        long sampleIndex = 0;
        double enqueueRateWindowStartMs = 0.0;
        int enqueueRateWindowCount = 0;

        try
        {
            while (!token.IsCancellationRequested && _autd != null)
            {
                if (Interlocked.Exchange(ref _timingResetRequested, 0) == 1)
                {
                    nextUpdateTimeMs = stopwatch.Elapsed.TotalMilliseconds;
                    previousLoopStartMs = -1.0;
                    sampleIndex = 0;
                    enqueueRateWindowStartMs = 0.0;
                    enqueueRateWindowCount = 0;
                    _actualEnqueueRate = 0.0f;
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

                var lmTheta = ComputeThetaForLoop(freq, points, loopStartMs, ref sampleIndex);
                var lmOffsetZ = ComputeLmOffsetZ(lmTheta, LMRadius, pointSpacingMode);

                var fingerX = _currentFingerX;
                var alpha = _delay;
                var curveDistance = _curveDistance;
                var halfWidth = _halfStimulusWidth;
                var fingerRadius = _fingerRadius;
                var curveRadius = _curveRadius;
                var thetaMax = _thetaMax;
                var curveCenterX = fingerX <= 0.0f
                    ? -curveDistance * 0.5f
                    : curveDistance * 0.5f;
                var localFingerX = fingerX - curveCenterX;
                var localSurfaceX = alpha * localFingerX;
                var surfaceX = curveCenterX + localSurfaceX;
                var planeYZ = new Vector3(_planeX, _planeY, _planeZ);
                var mode = _flagLM;

                var centerPos = new Vector3(fingerX, 0.0f, 0.0f) + planeYZ;
                var phi = 0.0f;
                var pAngle = -1.0f;
                var amp = 0.0f;
                var active = _geometryValid == 1 &&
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
                        pAngle = Mathf.Clamp01(1.0f - Mathf.Abs(phi) / Mathf.Max(thetaMax, 0.000001f));
                        amp = Mathf.Sqrt(pAngle);
                    }
                    else
                    {
                        centerPos = positionCenterPos;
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
                    enqueuedThisLoop = sendMode == SendMode2C2DWTheta.NoAwaitFireAndForget ? 1 : 0;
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
                _currentPAngle = pAngle;
                _currentCurveCenterX = curveCenterX;
                _currentLocalFingerX = localFingerX;
                _currentLocalSurfaceX = localSurfaceX;
                _currentSurfaceX = surfaceX;
                _lmTheta = lmTheta;
                _phi = phi;
                _interLoopDtMs = interLoopDtMs;
                _actualLoopRate = actualLoopRate;
                _effectiveLmFrequencyHz = thetaMode == WThetaThetaMode2C2D.SampleIndex
                    ? (points > 0 ? actualLoopRate / points : 0.0f)
                    : freq;
                _stimulusActive = active ? 1 : 0;

                if (enqueueRateWindowStartMs <= 0.0)
                {
                    enqueueRateWindowStartMs = loopStartMs;
                }

                enqueueRateWindowCount += enqueuedThisLoop;

                var enqueueRateWindowElapsedMs = loopStartMs - enqueueRateWindowStartMs;
                if (enqueueRateWindowElapsedMs >= 250.0)
                {
                    _actualEnqueueRate = (float)(enqueueRateWindowCount * 1000.0 / enqueueRateWindowElapsedMs);
                    enqueueRateWindowStartMs = loopStartMs;
                    enqueueRateWindowCount = 0;
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"2Curves WTheta loop failed: {e.Message}");
        }
    }

    private void SendFocusSafely(Vector3 finalPos, FocusOption option)
    {
        var focus = new Focus(finalPos, option);
        switch (sendMode)
        {
            case SendMode2C2DWTheta.NoAwaitFireAndForget:
                var seq = Interlocked.Increment(ref _enqueuedCount);
                Interlocked.Exchange(ref _latestEnqueuedSeq, seq);
                var inFlight = Interlocked.Increment(ref _inFlightCount);
                UpdateMaxObservedInFlight(inFlight);
                Interlocked.Exchange(ref _lastEnqueueTimestamp, Stopwatch.GetTimestamp());

                _ = Task.Run(() =>
                {
                    try
                    {
                        _autd?.Send(focus);
                        Interlocked.Increment(ref _completedCount);
                        Interlocked.Exchange(ref _latestCompletedSeq, seq);
                        Interlocked.Exchange(ref _lastCompleteTimestamp, Stopwatch.GetTimestamp());
                    }
                    catch
                    {
                        Interlocked.Increment(ref _faultedCount);
                        // Fire-and-forget mode intentionally does not await each send completion.
                    }
                    finally
                    {
                        Interlocked.Decrement(ref _inFlightCount);
                    }
                });
                break;
            case SendMode2C2DWTheta.AwaitOrSyncBaseline:
            default:
                lock (_autdSendLock)
                {
                    _autd?.Send(focus);
                }
                break;
        }
    }

    private void UpdateMaxObservedInFlight(long observed)
    {
        long current;
        while (observed > (current = Interlocked.Read(ref _maxObservedInFlight)))
        {
            if (Interlocked.CompareExchange(ref _maxObservedInFlight, observed, current) == current)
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

            lock (_autdSendLock)
            {
                _autd?.Send(new Static(intensityByte));
            }

            _isStaticEnabled = intensityByte > 0;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"2Curves WTheta Static({intensity}) send failed: {e.Message}");
        }
    }

    private float ComputeThetaForLoop(int freq, int points, double currentTimeMs, ref long sampleIndex)
    {
        switch (thetaMode)
        {
            case WThetaThetaMode2C2D.SampleIndex:
                var indexInCycle = sampleIndex % points;
                sampleIndex++;
                return (float)(2.0 * Math.PI * indexInCycle / points);
            case WThetaThetaMode2C2D.WallClock:
            default:
                var t = currentTimeMs / 1000.0;
                return (float)(2.0 * Math.PI * freq * t);
        }
    }

    private static float ComputeLmOffsetZ(float theta, float lmRadius, WThetaPointSpacingMode2C2D spacingMode)
    {
        switch (spacingMode)
        {
            case WThetaPointSpacingMode2C2D.SpatialUniform:
                return ComputeSpatialUniformLmOffsetZ(theta, lmRadius);
            case WThetaPointSpacingMode2C2D.AngularUniform:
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

    private void UpdateDisplayText()
    {
        if (textMethod == null) return;

        textMethod.text = _flagLM == 1 ? "Strength" : "Position";
    }

    private void UpdateDebugText()
    {
        if (textDebug != null)
        {
            textDebug.text = BuildRuntimeInfoText();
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
        if (!showRuntimeInfo || textDebug != null) return;

        _runtimeInfoStyle ??= new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            richText = true,
            wordWrap = true
        };

        GUI.Box(new Rect(12, 12, 760, 470), GUIContent.none);
        GUI.Label(new Rect(24, 22, 736, 446), BuildRuntimeInfoText(), _runtimeInfoStyle);
    }

    private string BuildRuntimeInfoText()
    {
        var builder = new StringBuilder(1024);
        var method = _flagLM == 1 ? "Strength" : "Position";
        var pAngleText = _currentPAngle >= 0.0f ? $"{_currentPAngle * 100.0f:F1}%" : "N/A";
        var inFlightCount = Interlocked.Read(ref _inFlightCount);
        var enqueuedCount = Interlocked.Read(ref _enqueuedCount);
        var completedCount = Interlocked.Read(ref _completedCount);
        var faultedCount = Interlocked.Read(ref _faultedCount);
        var maxObservedInFlight = Interlocked.Read(ref _maxObservedInFlight);
        var latestEnqueuedSeq = Interlocked.Read(ref _latestEnqueuedSeq);
        var latestCompletedSeq = Interlocked.Read(ref _latestCompletedSeq);
        var lastEnqueueTimestamp = Interlocked.Read(ref _lastEnqueueTimestamp);
        var lastCompleteTimestamp = Interlocked.Read(ref _lastCompleteTimestamp);
        var lastEnqueueElapsedSec = TimestampToElapsedSec(lastEnqueueTimestamp);
        var lastCompleteElapsedSec = TimestampToElapsedSec(lastCompleteTimestamp);
        var approxBacklogAgeMs = TimestampDeltaMs(lastEnqueueTimestamp, lastCompleteTimestamp);

        if (approxBacklogAgeMs <= 0.0 && inFlightCount > 0 && lastEnqueueTimestamp > 0)
        {
            approxBacklogAgeMs = TimestampDeltaMs(Stopwatch.GetTimestamp(), lastEnqueueTimestamp);
        }

        builder.AppendLine("Scene: 2Curves_WTheta");
        builder.AppendLine($"Method: {method}  active={(_stimulusActive == 1)}  contour=convex");
        builder.AppendLine($"sendMode={SendModeRuntimeLabel}");
        builder.AppendLine($"Frequency={Frequency}Hz  PointsPerCycle={PointsPerCycle}  requestedPointRate={RequestedPointRate:F1}Hz  LMRadius={LMRadius:F4}m");
        builder.AppendLine($"actualLoopRate={_actualLoopRate:F1}Hz  actualEnqueueRate={_actualEnqueueRate:F1}Hz  effectiveLmFrequencyHz={_effectiveLmFrequencyHz:F3}  loopDt={_interLoopDtMs:F3}ms");
        builder.AppendLine($"thetaMode={thetaMode}  pointSpacingMode={pointSpacingMode}  resendStaticEveryLoop={resendStaticEveryLoop}");
        builder.AppendLine($"inFlightCount={inFlightCount}  maxObservedInFlight={maxObservedInFlight}");
        builder.AppendLine($"enqueuedCount={enqueuedCount}  completedCount={completedCount}  faultedCount={faultedCount}");
        builder.AppendLine($"latestEnqueuedSeq={latestEnqueuedSeq}  latestCompletedSeq={latestCompletedSeq}");
        builder.AppendLine($"lastEnqueueElapsedSec={lastEnqueueElapsedSec:F3}  lastCompleteElapsedSec={lastCompleteElapsedSec:F3}  approxBacklogAgeMs={approxBacklogAgeMs:F2}");
        builder.AppendLine($"W={_halfStimulusWidth * 2000.0f:F1} mm  thetaMaxDeg={_thetaMax * Mathf.Rad2Deg:F2}  halfStimulusWidthMm={_halfStimulusWidth * 1000.0f:F2}");
        builder.AppendLine($"computedRadius={_curveRadius * 1000.0f:F2} mm  computedHeight={_curveHeightDepth * 1000.0f:F2} mm");
        builder.AppendLine($"D_arc={_dArc * 1000.0f:F2} mm  D_lat={_dLat * 1000.0f:F2} mm");
        builder.AppendLine($"alpha={_delay:F4}  actualFingerTravelWidth={_actualFingerTravelWidth * 1000.0f:F2} mm");
        builder.AppendLine($"CurveDistance={_curveDistance * 1000.0f:F2} mm  selectedCurveCenterX={_currentCurveCenterX * 1000.0f:F2} mm");
        builder.AppendLine($"currentFingerX={_currentFingerX * 1000.0f:F2} mm  localFingerX={_currentLocalFingerX * 1000.0f:F2} mm");
        builder.AppendLine($"localSurfaceX={_currentLocalSurfaceX * 1000.0f:F2} mm  surfaceX={_currentSurfaceX * 1000.0f:F2} mm  fingerMinusSurfaceX={(_currentFingerX - _currentSurfaceX) * 1000.0f:F2} mm");
        builder.AppendLine($"centerPos={FormatVector(CurrentCenterPosition)}");
        builder.AppendLine($"finalPos={FormatVector(CurrentFinalPosition)}");
        builder.AppendLine($"P_angle={pAngleText}  amp={_currentAmp:F3}");
        builder.AppendLine($"phi={_phi * Mathf.Rad2Deg:F2} deg  lmTheta={_lmTheta:F3} rad");
        builder.AppendLine($"useFixedFingerX={useFixedFingerX}  fixedFingerX={fixedFingerX:F4}m");

        if (_manager != null && !string.IsNullOrEmpty(_manager.ValidationWarning))
        {
            builder.AppendLine($"WARNING: {_manager.ValidationWarning}");
        }

        return builder.ToString();
    }

    private double TimestampToElapsedSec(long timestamp)
    {
        var startTimestamp = Interlocked.Read(ref _loopStartTimestamp);
        if (timestamp <= 0 || startTimestamp <= 0 || timestamp < startTimestamp)
        {
            return 0.0;
        }

        return (timestamp - startTimestamp) / (double)Stopwatch.Frequency;
    }

    private static double TimestampDeltaMs(long newerTimestamp, long olderTimestamp)
    {
        if (newerTimestamp <= 0 || olderTimestamp <= 0 || newerTimestamp < olderTimestamp)
        {
            return 0.0;
        }

        return (newerTimestamp - olderTimestamp) * 1000.0 / Stopwatch.Frequency;
    }

    private static string FormatVector(Vector3 value)
    {
        return $"({value.x:F4}, {value.y:F4}, {value.z:F4})";
    }
}
