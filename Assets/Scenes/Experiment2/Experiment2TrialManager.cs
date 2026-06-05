using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

public enum Experiment2ConditionPreset
{
    ToH_MinimalValidation,
    Custom
}

public enum Experiment2MethodOrderMode
{
    BalancedByParticipantId,
    PositionFirst,
    StrengthFirst,
    Random
}

public class Experiment2TrialManager : MonoBehaviour
{
    [Header("Session")]
    [SerializeField] private string participantId = "P001";
    [SerializeField] private string sessionId = "S001";
    [SerializeField] private int randomSeed;
    [SerializeField] private bool generateSeedOnStart = true;

    [Header("Condition Preset")]
    [SerializeField] private Experiment2ConditionPreset conditionPreset = Experiment2ConditionPreset.ToH_MinimalValidation;
    [SerializeField] private Experiment2MethodOrderMode methodOrderMode = Experiment2MethodOrderMode.BalancedByParticipantId;

    [Header("Custom Condition Options")]
    [SerializeField] private float radiusMm = 5.0f;
    [SerializeField] private float heightMm = 5.0f;
    [SerializeField] private bool includePositionMethod = true;
    [SerializeField] private bool includeStrengthMethod = true;
    [SerializeField] private bool includeAscendingUntilTwo = false;
    [SerializeField] private bool includeOneUpOneDownStaircase = true;

    [Header("Threshold Protocols")]
    [SerializeField] private float ascendingStartDistanceMm = 0.0f;
    [SerializeField] private float staircaseStartDistanceMm = 0.0f;
    [SerializeField] private float stepDistanceMm = 2.0f;
    [SerializeField] private int maxReversals = 7;
    [SerializeField] private bool discardFirstReversal = true;
    [SerializeField] private float maxDistanceMm = 60.0f;

    [Header("Flow")]
    [SerializeField] private float interTrialDelaySec = 0.35f;
    [SerializeField] private float conditionCompleteDelaySec = 0.75f;
    [SerializeField] private bool showDebugOverlay = true;

    [Header("References")]
    [SerializeField] private Experiment2Manager2C2D manager;
    [SerializeField] private AUTDController2C2D_Experiment2 autdController;
    [SerializeField] private Experiment2UIController uiController;
    [SerializeField] private Experiment2Logger logger;

    private readonly List<Experiment2Condition> _conditions = new();
    private readonly List<float> _reversalDistancesMm = new();
    private readonly Queue<string> _lastResponses = new();

    private Experiment2TrialState _state = Experiment2TrialState.Idle;
    private Experiment2Response _pendingResponse = Experiment2Response.None;
    private int _currentConditionIndex;
    private int _conditionTrialIndex;
    private int _globalTrialIndex;
    private int _resolvedRandomSeed;
    private int _methodOrderIndex;
    private int _methodBlockCount;
    private int _reversalCount;
    private int _previousStaircaseDirection;
    private float _currentDistanceMm;
    private float _thresholdEstimateMm = float.NaN;
    private float _interTrialUntilRealtime;
    private float _conditionCompleteUntilRealtime;
    private long _trialStartUnixMs;
    private long _conditionStartUnixMs;
    private string _latestStatusMessage = "Not started";

    public Experiment2TrialState State => _state;
    public int RandomSeed => _resolvedRandomSeed;
    public Experiment2Condition CurrentCondition => IsConditionIndexValid() ? _conditions[_currentConditionIndex] : null;

    private int CurrentMethodBlockIndex => IsConditionIndexValid() ? _currentConditionIndex + 1 : 0;
    private int CurrentMethodBlockCount => _methodBlockCount > 0 ? _methodBlockCount : _conditions.Count;

    private void Awake()
    {
        EnsureReferences();
    }

    private void Start()
    {
        SetState(Experiment2TrialState.Setup);
        GenerateConditions();
        logger.Open(participantId, sessionId);
        _currentConditionIndex = 0;
        _globalTrialIndex = 0;
        EnterConditionReady();
    }

    private void Update()
    {
        EnsureReferences();

        if (uiController != null && uiController.HandleViewModeToggleInput())
        {
            RefreshUi();
        }

        if (_state != Experiment2TrialState.Finished &&
            _state != Experiment2TrialState.Aborted &&
            Input.GetKeyDown(KeyCode.Escape))
        {
            AbortExperiment("Esc pressed");
            return;
        }

        switch (_state)
        {
            case Experiment2TrialState.TrialReady:
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    StartCurrentTrial();
                }
                break;
            case Experiment2TrialState.StimulusActive:
                HandleResponseInput();
                break;
            case Experiment2TrialState.InterTrial:
                if (Time.realtimeSinceStartup >= _interTrialUntilRealtime)
                {
                    EnterTrialReadyForCurrentCondition();
                }
                break;
            case Experiment2TrialState.ConditionComplete:
                if (Time.realtimeSinceStartup >= _conditionCompleteUntilRealtime)
                {
                    AdvanceAfterConditionComplete();
                }
                break;
        }

        RefreshUi();
    }

    private void GenerateConditions()
    {
        _resolvedRandomSeed = generateSeedOnStart || randomSeed == 0
            ? GenerateSessionSeed()
            : randomSeed;
        _resolvedRandomSeed = NormalizeSeed(_resolvedRandomSeed);

        _conditions.Clear();
        var orderedMethods = BuildOrderedMethods();
        var conditionId = 1;

        if (conditionPreset == Experiment2ConditionPreset.ToH_MinimalValidation)
        {
            foreach (var method in orderedMethods)
            {
                _conditions.Add(new Experiment2Condition(
                    conditionId++,
                    method,
                    Experiment2Protocol.OneUpOneDownStaircase,
                    5.0f,
                    5.0f,
                    0.0f));
            }
        }
        else
        {
            foreach (var method in orderedMethods)
            {
                AddCustomMethodConditions(method, ref conditionId);
            }
        }

        _methodBlockCount = _conditions.Count;

        if (_conditions.Count == 0)
        {
            Debug.LogWarning("Experiment2 generated no conditions. Enable at least one method and one protocol.");
        }
    }

    private List<Experiment2Method> BuildOrderedMethods()
    {
        var methods = new List<Experiment2Method>(2);

        if (includePositionMethod || conditionPreset == Experiment2ConditionPreset.ToH_MinimalValidation)
        {
            methods.Add(Experiment2Method.Position);
        }

        if (includeStrengthMethod || conditionPreset == Experiment2ConditionPreset.ToH_MinimalValidation)
        {
            methods.Add(Experiment2Method.Strength);
        }

        _methodOrderIndex = ResolveMethodOrderIndex(methods.Count);

        if (methods.Count >= 2 && _methodOrderIndex == 1)
        {
            methods.Reverse();
        }

        return methods;
    }

    private int ResolveMethodOrderIndex(int methodCount)
    {
        if (methodCount < 2) return 0;

        switch (methodOrderMode)
        {
            case Experiment2MethodOrderMode.PositionFirst:
                return 0;
            case Experiment2MethodOrderMode.StrengthFirst:
                return 1;
            case Experiment2MethodOrderMode.Random:
                return new System.Random(_resolvedRandomSeed).Next(2);
            case Experiment2MethodOrderMode.BalancedByParticipantId:
            default:
                var participantNumber = ExtractParticipantNumber(participantId);
                if (participantNumber > 0)
                {
                    return participantNumber % 2 == 0 ? 1 : 0;
                }

                return NormalizeSeed(participantId?.GetHashCode() ?? 1) % 2;
        }
    }

    private void AddCustomMethodConditions(Experiment2Method method, ref int conditionId)
    {
        if (includeAscendingUntilTwo)
        {
            _conditions.Add(new Experiment2Condition(
                conditionId++,
                method,
                Experiment2Protocol.AscendingUntilTwo,
                radiusMm,
                heightMm,
                ascendingStartDistanceMm));
        }

        if (includeOneUpOneDownStaircase)
        {
            _conditions.Add(new Experiment2Condition(
                conditionId++,
                method,
                Experiment2Protocol.OneUpOneDownStaircase,
                radiusMm,
                heightMm,
                staircaseStartDistanceMm));
        }
    }

    private int GenerateSessionSeed()
    {
        unchecked
        {
            var seed = Environment.TickCount;
            seed = (seed * 397) ^ (participantId?.GetHashCode() ?? 0);
            seed = (seed * 397) ^ (sessionId?.GetHashCode() ?? 0);
            return seed;
        }
    }

    private static int NormalizeSeed(int seed)
    {
        var normalized = seed & 0x7fffffff;
        return normalized == 0 ? 1 : normalized;
    }

    private static int ExtractParticipantNumber(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return 0;

        var number = 0;
        var multiplier = 1;
        var foundDigit = false;

        for (var i = value.Length - 1; i >= 0; i--)
        {
            var c = value[i];
            if (c < '0' || c > '9')
            {
                if (foundDigit) break;
                continue;
            }

            foundDigit = true;
            number += (c - '0') * multiplier;
            multiplier *= 10;
        }

        return foundDigit ? number : 0;
    }

    private void EnterConditionReady()
    {
        if (!IsConditionIndexValid())
        {
            FinishExperiment();
            return;
        }

        var condition = CurrentCondition;
        _conditionTrialIndex = 0;
        _reversalCount = 0;
        _previousStaircaseDirection = 0;
        _reversalDistancesMm.Clear();
        _lastResponses.Clear();
        _thresholdEstimateMm = float.NaN;
        _currentDistanceMm = Mathf.Clamp(condition.StartDistanceMm, 0.0f, maxDistanceMm);
        _pendingResponse = Experiment2Response.None;
        _trialStartUnixMs = 0;
        _conditionStartUnixMs = Experiment2Time.UnixMilliseconds();

        manager.ApplyCondition(condition, _currentDistanceMm);
        autdController.SetStimulusActive(false);
        _latestStatusMessage = "Ready";
        SetState(Experiment2TrialState.TrialReady);
    }

    private void EnterTrialReadyForCurrentCondition()
    {
        if (!IsConditionIndexValid())
        {
            FinishExperiment();
            return;
        }

        _pendingResponse = Experiment2Response.None;
        manager.ApplyCondition(CurrentCondition, _currentDistanceMm);
        autdController.SetStimulusActive(false);
        SetState(Experiment2TrialState.TrialReady);
    }

    private void StartCurrentTrial()
    {
        if (!IsConditionIndexValid()) return;

        _pendingResponse = Experiment2Response.None;
        manager.ApplyCondition(CurrentCondition, _currentDistanceMm);
        _trialStartUnixMs = Experiment2Time.UnixMilliseconds();
        autdController.SetStimulusActive(true);
        SetState(Experiment2TrialState.StimulusActive);
    }

    private void HandleResponseInput()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
        {
            _pendingResponse = Experiment2Response.One;
            RefreshUi();
        }

        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
        {
            _pendingResponse = Experiment2Response.Two;
            RefreshUi();
        }

        if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) &&
            _pendingResponse != Experiment2Response.None)
        {
            ConfirmResponse();
        }
    }

    private void ConfirmResponse()
    {
        if (!IsConditionIndexValid() || _pendingResponse == Experiment2Response.None) return;

        var response = _pendingResponse;
        var responseUnixMs = Experiment2Time.UnixMilliseconds();
        var loggedDistanceMm = _currentDistanceMm;
        var snapshot = CaptureAutdSnapshot();

        autdController.SetStimulusActive(false);

        var conditionComplete = ApplyProtocolResponse(
            response,
            loggedDistanceMm,
            out var isReversal,
            out var status,
            out var notes);

        AddLastResponse(loggedDistanceMm, response, isReversal);
        _globalTrialIndex++;

        logger.AppendTrial(BuildTrialLogEntry(
            responseUnixMs,
            loggedDistanceMm,
            response,
            isReversal,
            status,
            notes,
            snapshot));

        _conditionTrialIndex++;
        _pendingResponse = Experiment2Response.None;
        _latestStatusMessage = status;

        if (conditionComplete)
        {
            CompleteCondition(status, notes, responseUnixMs);
            return;
        }

        _interTrialUntilRealtime = Time.realtimeSinceStartup + Mathf.Max(0.0f, interTrialDelaySec);
        SetState(Experiment2TrialState.InterTrial);
    }

    private bool ApplyProtocolResponse(
        Experiment2Response response,
        float loggedDistanceMm,
        out bool isReversal,
        out string status,
        out string notes)
    {
        isReversal = false;
        status = "ongoing";
        notes = string.Empty;

        switch (CurrentCondition.Protocol)
        {
            case Experiment2Protocol.AscendingUntilTwo:
                return ApplyAscendingUntilTwoResponse(response, loggedDistanceMm, out status, out notes);
            case Experiment2Protocol.OneUpOneDownStaircase:
                return ApplyStaircaseResponse(response, loggedDistanceMm, out isReversal, out status, out notes);
            default:
                notes = "Unknown protocol";
                status = "error";
                return true;
        }
    }

    private bool ApplyAscendingUntilTwoResponse(
        Experiment2Response response,
        float loggedDistanceMm,
        out string status,
        out string notes)
    {
        if (response == Experiment2Response.Two)
        {
            _thresholdEstimateMm = loggedDistanceMm;
            status = "threshold_found";
            notes = "AscendingUntilTwo threshold is first distance answered Two.";
            return true;
        }

        if (loggedDistanceMm >= maxDistanceMm)
        {
            _thresholdEstimateMm = float.NaN;
            status = "max_distance_reached";
            notes = "No Two response before maxDistanceMm.";
            return true;
        }

        _currentDistanceMm = Mathf.Min(maxDistanceMm, loggedDistanceMm + Mathf.Max(0.001f, stepDistanceMm));
        status = "ongoing";
        notes = "One response increased distance.";
        return false;
    }

    private bool ApplyStaircaseResponse(
        Experiment2Response response,
        float loggedDistanceMm,
        out bool isReversal,
        out string status,
        out string notes)
    {
        var direction = response == Experiment2Response.One ? 1 : -1;
        isReversal = _previousStaircaseDirection != 0 && direction != _previousStaircaseDirection;

        if (isReversal)
        {
            _reversalCount++;
            _reversalDistancesMm.Add(loggedDistanceMm);
        }

        _previousStaircaseDirection = direction;
        _thresholdEstimateMm = CalculateStaircaseThresholdEstimate();

        if (_reversalCount >= Mathf.Max(1, maxReversals))
        {
            status = "threshold_found";
            notes = discardFirstReversal
                ? "OneUpOneDownStaircase threshold is mean of reversals excluding the first."
                : "OneUpOneDownStaircase threshold is mean of all reversals.";
            return true;
        }

        var nextDistanceMm = Mathf.Clamp(
            loggedDistanceMm + direction * Mathf.Max(0.001f, stepDistanceMm),
            0.0f,
            maxDistanceMm);

        _currentDistanceMm = nextDistanceMm;
        status = "ongoing";

        if (Mathf.Approximately(nextDistanceMm, loggedDistanceMm))
        {
            notes = response == Experiment2Response.One
                ? "One response requested an increase, but distance is clamped at maxDistanceMm."
                : "Two response requested a decrease, but distance is clamped at 0 mm.";
        }
        else
        {
            notes = response == Experiment2Response.One
                ? "One response increased distance."
                : "Two response decreased distance.";
        }

        return false;
    }

    private float CalculateStaircaseThresholdEstimate()
    {
        if (_reversalDistancesMm.Count == 0) return float.NaN;

        var startIndex = discardFirstReversal && _reversalDistancesMm.Count > 1 ? 1 : 0;
        var count = _reversalDistancesMm.Count - startIndex;
        if (count <= 0) return float.NaN;

        var sum = 0.0f;
        for (var i = startIndex; i < _reversalDistancesMm.Count; i++)
        {
            sum += _reversalDistancesMm[i];
        }

        return sum / count;
    }

    private void CompleteCondition(string status, string notes, long conditionEndUnixMs)
    {
        manager.ApplyCondition(CurrentCondition, _currentDistanceMm);
        autdController.SetStimulusActive(false);
        logger.AppendSummary(BuildSummaryLogEntry(conditionEndUnixMs, status, notes));

        _conditionCompleteUntilRealtime = Time.realtimeSinceStartup + Mathf.Max(0.0f, conditionCompleteDelaySec);
        SetState(Experiment2TrialState.ConditionComplete);
    }

    private void AdvanceAfterConditionComplete()
    {
        _currentConditionIndex++;
        EnterConditionReady();
    }

    private void FinishExperiment()
    {
        autdController.SetStimulusActive(false);
        SetState(Experiment2TrialState.Finished);
    }

    private void AbortExperiment(string reason)
    {
        autdController.SetStimulusActive(false);

        if (IsConditionIndexValid() && _state != Experiment2TrialState.ConditionComplete)
        {
            var now = Experiment2Time.UnixMilliseconds();
            logger.AppendSummary(BuildSummaryLogEntry(now, "aborted", reason));
        }

        _latestStatusMessage = $"Aborted: {reason}";
        SetState(Experiment2TrialState.Aborted);
    }

    private Experiment2TrialLogEntry BuildTrialLogEntry(
        long responseUnixMs,
        float loggedDistanceMm,
        Experiment2Response response,
        bool isReversal,
        string status,
        string notes,
        AutdSnapshot snapshot)
    {
        var condition = CurrentCondition;
        var trialStart = _trialStartUnixMs > 0 ? _trialStartUnixMs : responseUnixMs;

        return new Experiment2TrialLogEntry
        {
            ParticipantId = participantId,
            SessionId = sessionId,
            RandomSeed = _resolvedRandomSeed,
            ConditionPreset = conditionPreset.ToString(),
            MethodOrderMode = methodOrderMode.ToString(),
            MethodOrderIndex = _methodOrderIndex,
            MethodBlockIndex = CurrentMethodBlockIndex,
            MethodBlockCount = CurrentMethodBlockCount,
            ConditionId = condition?.ConditionId ?? 0,
            ConditionIndex = _currentConditionIndex + 1,
            TotalConditions = _conditions.Count,
            GlobalTrialIndex = _globalTrialIndex,
            TrialIndexInCondition = _conditionTrialIndex + 1,
            Method = condition?.Method.ToString() ?? string.Empty,
            LegacyMethodLabel = condition?.LegacyMethodLabel ?? string.Empty,
            RadiusMm = condition?.RadiusMm ?? 0.0f,
            HeightMm = condition?.HeightMm ?? 0.0f,
            DistanceMm = loggedDistanceMm,
            Response = response.ToString(),
            Protocol = condition?.Protocol.ToString() ?? string.Empty,
            ReversalCount = _reversalCount,
            IsReversal = isReversal,
            DiscardFirstReversal = discardFirstReversal,
            ThresholdEstimate = _thresholdEstimateMm,
            TrialStartUnixMs = trialStart,
            ResponseUnixMs = responseUnixMs,
            ResponseTimeSec = Math.Max(0.0, (responseUnixMs - trialStart) / 1000.0),
            FingerX = snapshot.FingerX,
            SelectedCurveCenterX = snapshot.SelectedCurveCenterX,
            LocalFingerX = snapshot.LocalFingerX,
            LocalPositionFocusX = snapshot.LocalPositionFocusX,
            CenterPos = snapshot.CenterPos,
            FinalPos = snapshot.FinalPos,
            Amp = snapshot.Amp,
            ActualLoopRate = snapshot.ActualLoopRate,
            ActualEnqueueRate = snapshot.ActualEnqueueRate,
            EffectiveLmFrequencyHz = snapshot.EffectiveLmFrequencyHz,
            FrequencySetting = snapshot.FrequencySetting,
            PointsPerCycle = snapshot.PointsPerCycle,
            LmRadius = snapshot.LmRadius,
            RequestedPointRate = snapshot.RequestedPointRate,
            ThetaMode = snapshot.ThetaMode,
            PointSpacingMode = snapshot.PointSpacingMode,
            SendMode = snapshot.SendMode,
            ResendStaticEveryLoop = snapshot.ResendStaticEveryLoop,
            UsesPositionComponent = snapshot.UsesPositionComponent,
            UsesStrengthComponent = snapshot.UsesStrengthComponent,
            AutdOutputState = snapshot.AutdOutputState,
            Status = status,
            Notes = notes
        };
    }

    private Experiment2SummaryLogEntry BuildSummaryLogEntry(long conditionEndUnixMs, string status, string notes)
    {
        var condition = CurrentCondition;
        var elapsedSec = Math.Max(0.0, (conditionEndUnixMs - _conditionStartUnixMs) / 1000.0);
        var snapshot = CaptureAutdSnapshot();
        var reversalDistances = BuildReversalDistancesString();

        return new Experiment2SummaryLogEntry
        {
            ParticipantId = participantId,
            SessionId = sessionId,
            RandomSeed = _resolvedRandomSeed,
            ConditionPreset = conditionPreset.ToString(),
            MethodOrderMode = methodOrderMode.ToString(),
            MethodOrderIndex = _methodOrderIndex,
            MethodBlockIndex = CurrentMethodBlockIndex,
            MethodBlockCount = CurrentMethodBlockCount,
            ConditionId = condition?.ConditionId ?? 0,
            ConditionIndex = _currentConditionIndex + 1,
            TotalConditions = _conditions.Count,
            Method = condition?.Method.ToString() ?? string.Empty,
            LegacyMethodLabel = condition?.LegacyMethodLabel ?? string.Empty,
            RadiusMm = condition?.RadiusMm ?? 0.0f,
            HeightMm = condition?.HeightMm ?? 0.0f,
            Protocol = condition?.Protocol.ToString() ?? string.Empty,
            StartDistanceMm = condition?.StartDistanceMm ?? 0.0f,
            StepDistanceMm = stepDistanceMm,
            MaxReversals = maxReversals,
            DiscardFirstReversal = discardFirstReversal,
            MaxDistanceMm = maxDistanceMm,
            FinalDistanceMm = _currentDistanceMm,
            ThresholdMm = _thresholdEstimateMm,
            ThresholdValid = !float.IsNaN(_thresholdEstimateMm),
            TrialsCompleted = _conditionTrialIndex,
            ReversalCount = _reversalCount,
            ReversalDistancesMm = reversalDistances,
            ConditionStartUnixMs = _conditionStartUnixMs,
            ConditionEndUnixMs = conditionEndUnixMs,
            ElapsedSec = elapsedSec,
            ActualLoopRate = snapshot.ActualLoopRate,
            ActualEnqueueRate = snapshot.ActualEnqueueRate,
            EffectiveLmFrequencyHz = snapshot.EffectiveLmFrequencyHz,
            FrequencySetting = snapshot.FrequencySetting,
            PointsPerCycle = snapshot.PointsPerCycle,
            LmRadius = snapshot.LmRadius,
            RequestedPointRate = snapshot.RequestedPointRate,
            ThetaMode = snapshot.ThetaMode,
            PointSpacingMode = snapshot.PointSpacingMode,
            SendMode = snapshot.SendMode,
            ResendStaticEveryLoop = snapshot.ResendStaticEveryLoop,
            Status = status,
            Notes = notes
        };
    }

    private AutdSnapshot CaptureAutdSnapshot()
    {
        if (autdController == null)
        {
            return default;
        }

        return new AutdSnapshot
        {
            FingerX = autdController.CurrentFingerX,
            SelectedCurveCenterX = autdController.CurrentCurveCenterX,
            LocalFingerX = autdController.CurrentLocalFingerX,
            LocalPositionFocusX = autdController.CurrentLocalPositionFocusX,
            CenterPos = autdController.CurrentCenterPosition,
            FinalPos = autdController.CurrentFinalPosition,
            Amp = autdController.CurrentIntensity,
            ActualLoopRate = autdController.ActualLoopRate,
            ActualEnqueueRate = autdController.ActualEnqueueRate,
            EffectiveLmFrequencyHz = autdController.EffectiveLmFrequencyHz,
            FrequencySetting = autdController.Frequency,
            PointsPerCycle = autdController.PointsPerCycle,
            LmRadius = autdController.LMRadius,
            RequestedPointRate = autdController.RequestedPointRate,
            ThetaMode = autdController.ThetaModeName,
            PointSpacingMode = autdController.PointSpacingModeName,
            SendMode = autdController.SendModeName,
            ResendStaticEveryLoop = autdController.ResendStaticEveryLoop,
            UsesPositionComponent = autdController.UsesPositionComponent,
            UsesStrengthComponent = autdController.UsesStrengthComponent,
            AutdOutputState = autdController.AutdOutputState
        };
    }

    private void SetState(Experiment2TrialState nextState)
    {
        _state = nextState;
        RefreshUi();
    }

    private void RefreshUi()
    {
        if (uiController == null) return;

        uiController.SetDebugOverlayVisible(showDebugOverlay);
        uiController.SetStateText(
            _state,
            CurrentCondition,
            CurrentMethodBlockIndex,
            CurrentMethodBlockCount,
            _conditionTrialIndex,
            _reversalCount,
            maxReversals,
            _pendingResponse);
        uiController.SetDebugText(BuildDebugText());
    }

    private string BuildDebugText()
    {
        var condition = CurrentCondition;
        var builder = new StringBuilder(1536);

        builder.AppendLine($"participantId: {participantId}");
        builder.AppendLine($"sessionId: {sessionId}");
        builder.AppendLine($"randomSeed: {_resolvedRandomSeed}");
        builder.AppendLine($"conditionPreset: {conditionPreset}");
        builder.AppendLine($"methodOrderMode: {methodOrderMode}");
        builder.AppendLine($"methodOrderIndex: {_methodOrderIndex} ({(_methodOrderIndex == 0 ? "PositionFirst" : "StrengthFirst")})");
        builder.AppendLine($"state: {_state}");
        builder.AppendLine($"methodBlock: {CurrentMethodBlockIndex} / {CurrentMethodBlockCount}");
        builder.AppendLine($"trialInBlock: {_conditionTrialIndex + 1}");

        if (condition != null)
        {
            builder.AppendLine($"conditionId: {condition.ConditionId}");
            builder.AppendLine($"method: {condition.Method}");
            builder.AppendLine($"legacyMethodLabel: {condition.LegacyMethodLabel}");
            builder.AppendLine($"r / h: {condition.RadiusMm:F1} mm / {condition.HeightMm:F1} mm");
            builder.AppendLine($"currentDistance: {_currentDistanceMm:F3} mm");
            builder.AppendLine($"protocol: {condition.Protocol}");
        }

        builder.AppendLine($"stepDistance: {stepDistanceMm:F3} mm");
        builder.AppendLine($"reversalCount: {_reversalCount} / {maxReversals}");
        builder.AppendLine($"discardFirstReversal: {discardFirstReversal}");
        builder.AppendLine($"lastResponses: {BuildLastResponsesString()}");
        builder.AppendLine($"thresholdEstimate: {FormatOptionalThreshold(_thresholdEstimateMm)}");
        builder.AppendLine($"pendingResponse: {_pendingResponse}");
        builder.AppendLine($"latestStatus: {_latestStatusMessage}");

        if (autdController != null)
        {
            builder.AppendLine($"AUTD output state: {autdController.AutdOutputState}");
            builder.AppendLine($"AUTD ready / stimulusActive: {autdController.IsAutdReady} / {autdController.IsStimulusActive}");
            builder.AppendLine($"isStaticEnabled: {autdController.IsStaticEnabled}");
            builder.AppendLine($"queuedFocusSends: {autdController.QueuedFocusSends}");
            builder.AppendLine($"completedFocusSends: {autdController.CompletedFocusSends}");
            builder.AppendLine($"droppedFocusSends: {autdController.DroppedFocusSends}");
            builder.AppendLine($"matchBaseNoAwaitSendBehavior: {autdController.MatchBaseNoAwaitSendBehavior}");
            builder.AppendLine($"dropFocusSendsWhenInactive: {autdController.DropFocusSendsWhenInactive}");
            builder.AppendLine($"fingerX: {autdController.CurrentFingerX:F6} m");
            builder.AppendLine($"selectedCurveCenterX: {autdController.CurrentCurveCenterX:F6} m");
            builder.AppendLine($"localFingerX: {autdController.CurrentLocalFingerX:F6} m");
            builder.AppendLine($"localPositionFocusX: {autdController.CurrentLocalPositionFocusX:F6} m");
            builder.AppendLine($"positionCenterPos: {FormatVector(autdController.CurrentPositionCenterPosition)}");
            builder.AppendLine($"strengthCenterPos: {FormatVector(autdController.CurrentStrengthCenterPosition)}");
            builder.AppendLine($"centerPos: {FormatVector(autdController.CurrentCenterPosition)}");
            builder.AppendLine($"finalPos: {FormatVector(autdController.CurrentFinalPosition)}");
            builder.AppendLine($"amp: {autdController.CurrentIntensity:F4}");
            builder.AppendLine($"actualLoopRate: {autdController.ActualLoopRate:F2} Hz");
            builder.AppendLine($"actualEnqueueRate: {autdController.ActualEnqueueRate:F2} Hz");
            builder.AppendLine($"effectiveLmFrequencyHz: {autdController.EffectiveLmFrequencyHz:F3} Hz");
            builder.AppendLine($"LM: Frequency={autdController.Frequency}Hz PointsPerCycle={autdController.PointsPerCycle} LMRadius={autdController.LMRadius:F4}m");
            builder.AppendLine($"sendMode: {autdController.SendModeName}");
            builder.AppendLine($"theta/spacing: {autdController.ThetaModeName} / {autdController.PointSpacingModeName}");
            builder.AppendLine($"resendStaticEveryLoop: {autdController.ResendStaticEveryLoop}");
        }

        if (logger != null)
        {
            builder.AppendLine($"trialLog: {logger.LastTrialLogPath}");
            builder.AppendLine($"summaryLog: {logger.LastSummaryLogPath}");
        }

        return builder.ToString();
    }

    private void AddLastResponse(float distanceMm, Experiment2Response response, bool isReversal)
    {
        var suffix = isReversal ? "*" : string.Empty;
        _lastResponses.Enqueue($"{distanceMm:F1}mm:{response}{suffix}");
        while (_lastResponses.Count > 8)
        {
            _lastResponses.Dequeue();
        }
    }

    private string BuildLastResponsesString()
    {
        return _lastResponses.Count == 0 ? "(none)" : string.Join(" | ", _lastResponses.ToArray());
    }

    private string BuildReversalDistancesString()
    {
        if (_reversalDistancesMm.Count == 0) return string.Empty;

        var parts = new string[_reversalDistancesMm.Count];
        for (var i = 0; i < _reversalDistancesMm.Count; i++)
        {
            parts[i] = _reversalDistancesMm[i].ToString("F6", CultureInfo.InvariantCulture);
        }

        return string.Join(";", parts);
    }

    private bool IsConditionIndexValid()
    {
        return _currentConditionIndex >= 0 && _currentConditionIndex < _conditions.Count;
    }

    private void EnsureReferences()
    {
        if (manager == null) manager = GetComponent<Experiment2Manager2C2D>() ?? FindObjectOfType<Experiment2Manager2C2D>();
        if (autdController == null) autdController = FindObjectOfType<AUTDController2C2D_Experiment2>();
        if (uiController == null) uiController = GetComponent<Experiment2UIController>() ?? gameObject.AddComponent<Experiment2UIController>();
        if (logger == null) logger = GetComponent<Experiment2Logger>() ?? gameObject.AddComponent<Experiment2Logger>();
    }

    private static string FormatOptionalThreshold(float value)
    {
        return float.IsNaN(value) ? "NaN" : $"{value:F3} mm";
    }

    private static string FormatVector(Vector3 value)
    {
        return $"({value.x:F4}, {value.y:F4}, {value.z:F4})";
    }

    private struct AutdSnapshot
    {
        public float FingerX;
        public float SelectedCurveCenterX;
        public float LocalFingerX;
        public float LocalPositionFocusX;
        public Vector3 CenterPos;
        public Vector3 FinalPos;
        public float Amp;
        public float ActualLoopRate;
        public float ActualEnqueueRate;
        public float EffectiveLmFrequencyHz;
        public int FrequencySetting;
        public int PointsPerCycle;
        public float LmRadius;
        public double RequestedPointRate;
        public string ThetaMode;
        public string PointSpacingMode;
        public string SendMode;
        public bool ResendStaticEveryLoop;
        public bool UsesPositionComponent;
        public bool UsesStrengthComponent;
        public string AutdOutputState;
    }
}
