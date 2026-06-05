using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class Experiment1TrialManager : MonoBehaviour
{
    private const float EndpointEpsilon = 0.0001f;

    [Header("Session")]
    [SerializeField] private string participantId = "P001";
    [SerializeField] private string sessionId = "S001";

    [Header("Flow")]
    [SerializeField] private int restEveryNTrials = 14;
    [SerializeField] private float interTrialDelaySec = 0.75f;
    [SerializeField] private bool showDebugOverlay = true;
    [SerializeField] private float keyRepeatDelaySec = 0.35f;
    [SerializeField] private float keyRepeatIntervalSec = 0.07f;

    [Header("References")]
    [SerializeField] private Experiment1Manager1C2D manager;
    [SerializeField] private AUTDController1C2D_Experiment1 autdController;
    [SerializeField] private Experiment1ReferenceCurveController referenceCurve;
    [SerializeField] private Experiment1UIController uiController;
    [SerializeField] private Experiment1Logger logger;
    [SerializeField] private Experiment1SceneLayoutController sceneLayout;

    private readonly List<Experiment1Condition> _trials = new();
    private Experiment1TrialState _state = Experiment1TrialState.Idle;
    private Experiment1Condition _practice1Condition;
    private Experiment1Condition _practice2Condition;
    private Experiment1Condition _activePracticeCondition;
    private int _currentTrialIndex;
    private int _resolvedRandomSeed;
    private long _trialStartUnixMs;
    private float _interTrialUntilRealtime;
    private float _nextUpRepeatRealtime;
    private float _nextDownRepeatRealtime;
    private float _lastActualLoopRateDuringTrial;
    private float _lastActualEnqueueRateDuringTrial;
    private float _lastEffectiveLmFrequencyHzDuringTrial;
    private int _trialStartDroppedFocusSends;
    private int _trialStartFaultedFocusSends;
    private string _randomizationSource = "Not loaded";
    private int _loadedRandomizationTrials;
    private bool _mainExperimentStarted;
    private int _startTrialIndex = 1;
    private bool _isRetakeSession;
    private string _latestStatusMessage = "Not started";

    public Experiment1TrialState State => _state;
    public int TotalTrials => _trials.Count;
    public int CurrentTrialIndex => _currentTrialIndex;
    public int RandomSeed => _resolvedRandomSeed;
    public Experiment1Condition CurrentCondition => IsTrialIndexValid() ? _trials[_currentTrialIndex] : null;

    private void Awake()
    {
        EnsureReferences();
    }

    private void Start()
    {
        SetState(Experiment1TrialState.Setup);
        CreatePracticeConditions();
        _currentTrialIndex = 0;
        if (uiController != null) uiController.SetRegistrationInitialValues(participantId, sessionId);
        EnterParticipantRegistration();
    }

    private void Update()
    {
        EnsureReferences();

        if (uiController != null && uiController.HandleViewModeToggleInput())
        {
            RefreshUi();
        }

        if (_state != Experiment1TrialState.Finished && _state != Experiment1TrialState.Aborted && Input.GetKeyDown(KeyCode.Escape))
        {
            AbortExperiment("Esc pressed");
            return;
        }

        switch (_state)
        {
            case Experiment1TrialState.ParticipantRegistration:
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    ConfirmRegistrationAndEnterPractice();
                }
                break;
            case Experiment1TrialState.Practice1Ready:
                if (IsBeginKeyDown())
                {
                    StartPractice(1);
                }
                break;
            case Experiment1TrialState.Practice1Active:
                HandlePracticeInput(1);
                break;
            case Experiment1TrialState.Practice2Ready:
                if (IsBeginKeyDown())
                {
                    StartPractice(2);
                }
                break;
            case Experiment1TrialState.Practice2Active:
                HandlePracticeInput(2);
                break;
            case Experiment1TrialState.HeadphoneInstruction:
                if (IsBeginKeyDown())
                {
                    EnterMainExperimentReady();
                }
                break;
            case Experiment1TrialState.MainExperimentReady:
                if (IsBeginKeyDown())
                {
                    EnterTrialReady();
                }
                break;
            case Experiment1TrialState.TrialReady:
                if (IsBeginKeyDown())
                {
                    StartCurrentTrial();
                }
                break;
            case Experiment1TrialState.StimulusActive:
                HandleResponseInput();
                break;
            case Experiment1TrialState.InterTrial:
                if (Time.realtimeSinceStartup >= _interTrialUntilRealtime)
                {
                    AdvanceAfterInterTrial();
                }
                break;
            case Experiment1TrialState.Rest:
                if (IsBeginKeyDown())
                {
                    EnterTrialReady();
                }
                break;
        }

        RefreshUi();
    }

    private bool GenerateTrials()
    {
        _trials.Clear();
        _loadedRandomizationTrials = 0;

        if (!Experiment1RandomizationLoader.TryLoadParticipant(
                participantId,
                out var loadedTrials,
                out var loadedRandomSeed,
                out var sourcePath,
                out var errorMessage))
        {
            _resolvedRandomSeed = 0;
            _randomizationSource = "randomization_master.csv";
            _latestStatusMessage = $"Randomization error: {errorMessage}";
            Debug.LogError($"Randomization error: {errorMessage}");
            return false;
        }

        _resolvedRandomSeed = loadedRandomSeed;
        _trials.AddRange(loadedTrials);
        _loadedRandomizationTrials = _trials.Count;
        _randomizationSource = System.IO.Path.GetFileName(sourcePath);

        if (_trials.Count != 48)
        {
            _latestStatusMessage = $"Randomization error: loaded {_trials.Count} trials; expected 48.";
            Debug.LogError(_latestStatusMessage);
            _trials.Clear();
            _loadedRandomizationTrials = 0;
            return false;
        }

        _latestStatusMessage = $"Randomization loaded: participant={participantId}, seed={_resolvedRandomSeed}, trials={_trials.Count}";
        Debug.Log($"Experiment1 randomization loaded: participant={participantId}, seed={_resolvedRandomSeed}, trials={_trials.Count}, source={_randomizationSource}");
        return true;
    }

    private void CreatePracticeConditions()
    {
        _practice1Condition = new Experiment1Condition(
            -101,
            Experiment1Method.Position,
            40.0f,
            Mathf.PI / 4.0f,
            Experiment1StartType.LowStart);

        _practice2Condition = new Experiment1Condition(
            -102,
            Experiment1Method.Position,
            20.0f,
            Mathf.PI / 2.0f,
            Experiment1StartType.HighStart);
    }

    private void EnterParticipantRegistration()
    {
        _mainExperimentStarted = false;
        _activePracticeCondition = null;
        _trials.Clear();
        _loadedRandomizationTrials = 0;
        _resolvedRandomSeed = 0;
        _randomizationSource = "Not loaded";
        _startTrialIndex = 1;
        _isRetakeSession = false;
        referenceCurve.SetVisible(false);
        autdController.SetStimulusActive(false);
        SetState(Experiment1TrialState.ParticipantRegistration);
    }

    private void ConfirmRegistrationAndEnterPractice()
    {
        if (uiController == null)
        {
            _latestStatusMessage = "Registration UI is not available.";
            RefreshUi();
            return;
        }

        if (!uiController.TryGetRegistrationValues(out var enteredParticipantId, out var enteredSessionId, out var enteredStartTrialIndex, out var registrationError))
        {
            _latestStatusMessage = string.IsNullOrEmpty(registrationError)
                ? "Please enter valid registration values."
                : registrationError;
            uiController.SetRegistrationError(_latestStatusMessage);
            RefreshUi();
            return;
        }

        participantId = enteredParticipantId;
        sessionId = enteredSessionId;
        _startTrialIndex = Mathf.Clamp(enteredStartTrialIndex, 1, 48);
        _isRetakeSession = _startTrialIndex > 1;
        uiController.SetRegistrationError(string.Empty);

        if (!GenerateTrials())
        {
            uiController.SetRegistrationError(_latestStatusMessage);
            RefreshUi();
            return;
        }

        _currentTrialIndex = _startTrialIndex - 1;
        if (_isRetakeSession)
        {
            EnterHeadphoneInstruction();
        }
        else
        {
            EnterPracticeReady(1);
        }
    }

    private void EnterPracticeReady(int practiceNumber)
    {
        _activePracticeCondition = practiceNumber == 1 ? _practice1Condition : _practice2Condition;
        manager.ApplyCondition(_activePracticeCondition);
        referenceCurve.ResetForStartType(_activePracticeCondition.StartType);
        referenceCurve.SetVisible(true);
        autdController.SetStimulusActive(false);
        ResetTrialRuntimeSnapshots();
        SetState(practiceNumber == 1 ? Experiment1TrialState.Practice1Ready : Experiment1TrialState.Practice2Ready);
    }

    private void StartPractice(int practiceNumber)
    {
        _activePracticeCondition = practiceNumber == 1 ? _practice1Condition : _practice2Condition;
        manager.ApplyCondition(_activePracticeCondition);
        referenceCurve.ResetForStartType(_activePracticeCondition.StartType);
        referenceCurve.BeginResponse();
        referenceCurve.SetVisible(true);
        ResetTrialRuntimeSnapshots();
        autdController.SetStimulusActive(true);
        SetState(practiceNumber == 1 ? Experiment1TrialState.Practice1Active : Experiment1TrialState.Practice2Active);
    }

    private void HandlePracticeInput(int practiceNumber)
    {
        HandleAdjustmentKeys(KeyCode.UpArrow, KeyCode.Keypad7, true, ref _nextUpRepeatRealtime);
        HandleAdjustmentKeys(KeyCode.DownArrow, KeyCode.Keypad4, false, ref _nextDownRepeatRealtime);

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            CompletePractice(practiceNumber);
        }
    }

    private void CompletePractice(int practiceNumber)
    {
        CaptureAutdRatesDuringTrial();
        autdController.SetStimulusActive(false);
        referenceCurve.SetVisible(false);

        if (practiceNumber == 1)
        {
            SetState(Experiment1TrialState.Practice1Completed);
            EnterPracticeReady(2);
            return;
        }

        SetState(Experiment1TrialState.Practice2Completed);
        EnterHeadphoneInstruction();
    }

    private void EnterHeadphoneInstruction()
    {
        _activePracticeCondition = null;
        referenceCurve.SetVisible(false);
        autdController.SetStimulusActive(false);
        SetState(Experiment1TrialState.HeadphoneInstruction);
    }

    private void EnterMainExperimentReady()
    {
        _currentTrialIndex = _startTrialIndex - 1;
        SetState(Experiment1TrialState.MainExperimentReady);
    }

    private void EnterTrialReady()
    {
        if (!_mainExperimentStarted)
        {
            _mainExperimentStarted = true;
            logger.Open(participantId, sessionId);
            _currentTrialIndex = _startTrialIndex - 1;
        }

        if (!IsTrialIndexValid())
        {
            FinishExperiment();
            return;
        }

        var condition = CurrentCondition;
        manager.ApplyCondition(condition);
        referenceCurve.ResetForStartType(condition.StartType);
        referenceCurve.SetVisible(false);
        autdController.SetStimulusActive(false);
        ResetTrialRuntimeSnapshots();
        _trialStartUnixMs = 0;
        SetState(Experiment1TrialState.TrialReady);
    }

    private void StartCurrentTrial()
    {
        if (!IsTrialIndexValid()) return;

        manager.ApplyCondition(CurrentCondition);
        referenceCurve.ResetForStartType(CurrentCondition.StartType);
        referenceCurve.BeginResponse();
        referenceCurve.SetVisible(true);
        ResetTrialRuntimeSnapshots();
        _trialStartUnixMs = Experiment1Time.UnixMilliseconds();
        autdController.SetStimulusActive(true);
        SetState(Experiment1TrialState.StimulusActive);
    }

    private void HandleResponseInput()
    {
        HandleAdjustmentKeys(KeyCode.UpArrow, KeyCode.Keypad7, true, ref _nextUpRepeatRealtime);
        HandleAdjustmentKeys(KeyCode.DownArrow, KeyCode.Keypad4, false, ref _nextDownRepeatRealtime);

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            ConfirmResponse();
        }
    }

    private static bool IsBeginKeyDown()
    {
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Keypad0);
    }

    private void HandleAdjustmentKeys(KeyCode primaryKeyCode, KeyCode secondaryKeyCode, bool increaseCurvature, ref float nextRepeatRealtime)
    {
        var now = Time.realtimeSinceStartup;
        var isKeyDown = Input.GetKeyDown(primaryKeyCode) || Input.GetKeyDown(secondaryKeyCode);
        var isKeyHeld = Input.GetKey(primaryKeyCode) || Input.GetKey(secondaryKeyCode);

        if (isKeyDown)
        {
            ApplyReferenceAdjustment(increaseCurvature, false);
            nextRepeatRealtime = now + Mathf.Max(0.0f, keyRepeatDelaySec);
            return;
        }

        if (isKeyHeld && now >= nextRepeatRealtime)
        {
            ApplyReferenceAdjustment(increaseCurvature, true);
            nextRepeatRealtime = now + Mathf.Max(0.01f, keyRepeatIntervalSec);
        }

        if (!isKeyHeld)
        {
            nextRepeatRealtime = 0.0f;
        }
    }

    private void ApplyReferenceAdjustment(bool increaseCurvature, bool isHoldStep)
    {
        if (increaseCurvature)
        {
            referenceCurve.IncreaseCurvature(isHoldStep);
        }
        else
        {
            referenceCurve.DecreaseCurvature(isHoldStep);
        }
    }

    private void ConfirmResponse()
    {
        SetState(Experiment1TrialState.ResponseConfirmed);
        CaptureAutdRatesDuringTrial();
        autdController.SetStimulusActive(false);
        referenceCurve.SetVisible(false);

        var responseUnixMs = Experiment1Time.UnixMilliseconds();
        logger.AppendTrial(BuildLogEntry(responseUnixMs, "completed", string.Empty));
        _latestStatusMessage = "Response recorded";

        _interTrialUntilRealtime = Time.realtimeSinceStartup + Mathf.Max(0.0f, interTrialDelaySec);
        SetState(Experiment1TrialState.InterTrial);
    }

    private void AdvanceAfterInterTrial()
    {
        var completedTrials = _currentTrialIndex + 1;

        if (completedTrials >= _trials.Count)
        {
            FinishExperiment();
            return;
        }

        _currentTrialIndex++;

        if (restEveryNTrials > 0 && completedTrials % restEveryNTrials == 0)
        {
            SetState(Experiment1TrialState.Rest);
            referenceCurve.SetVisible(false);
            autdController.SetStimulusActive(false);
            return;
        }

        EnterTrialReady();
    }

    private void FinishExperiment()
    {
        referenceCurve.SetVisible(false);
        autdController.SetStimulusActive(false);
        SetState(Experiment1TrialState.Finished);
    }

    private void AbortExperiment(string reason)
    {
        CaptureAutdRatesDuringTrial();
        autdController.SetStimulusActive(false);
        referenceCurve.SetVisible(false);

        if (_mainExperimentStarted && IsTrialIndexValid())
        {
            var responseUnixMs = Experiment1Time.UnixMilliseconds();
            logger.AppendTrial(BuildLogEntry(responseUnixMs, "aborted", reason));
        }

        _latestStatusMessage = $"Aborted: {reason}";
        SetState(Experiment1TrialState.Aborted);
    }

    private Experiment1TrialLogEntry BuildLogEntry(long responseUnixMs, string status, string notes)
    {
        var condition = CurrentCondition;
        var trialStart = _trialStartUnixMs > 0 ? _trialStartUnixMs : responseUnixMs;
        var finalControlU = referenceCurve.ControlU;
        var upCount = referenceCurve.NumIncreaseKeyPresses;
        var downCount = referenceCurve.NumDecreaseKeyPresses;
        var endpointType = GetEndpointType(finalControlU);
        var actualLoopRate = _lastActualLoopRateDuringTrial > 0.0f
            ? _lastActualLoopRateDuringTrial
            : autdController.ActualLoopRate;
        var actualEnqueueRate = _lastActualEnqueueRateDuringTrial > 0.0f
            ? _lastActualEnqueueRateDuringTrial
            : autdController.ActualEnqueueRate;
        var effectiveLmFrequencyHz = _lastEffectiveLmFrequencyHzDuringTrial > 0.0f
            ? _lastEffectiveLmFrequencyHzDuringTrial
            : autdController.EffectiveLmFrequencyHz;

        return new Experiment1TrialLogEntry
        {
            ParticipantId = participantId,
            SessionId = sessionId,
            RandomSeed = _resolvedRandomSeed,
            TrialIndex = _currentTrialIndex + 1,
            TotalTrials = _trials.Count,
            ConditionId = condition?.ConditionId ?? 0,
            Method = condition?.Method.ToString() ?? string.Empty,
            RadiusMm = condition?.RadiusMm ?? 0.0f,
            HeightMm = condition?.HeightMm ?? 0.0f,
            StimulusWidthMm = condition?.StimulusWidthMm ?? 0.0f,
            ThetaMaxRad = condition?.ThetaMaxRad ?? 0.0f,
            ThetaMaxDeg = condition?.ThetaMaxDeg ?? 0.0f,
            HalfStimulusWidthMm = condition?.HalfStimulusWidthMm ?? 0.0f,
            DerivedRadiusMm = condition?.DerivedRadiusMm ?? 0.0f,
            DerivedHeightMm = condition?.DerivedHeightMm ?? 0.0f,
            DerivedCurvaturePerMm = condition?.DerivedCurvaturePerMm ?? 0.0f,
            StartType = condition?.StartType.ToString() ?? string.Empty,
            TrialStartUnixMs = trialStart,
            ResponseUnixMs = responseUnixMs,
            ResponseTimeSec = Math.Max(0.0, (responseUnixMs - trialStart) / 1000.0),
            InitialReferenceRadiusVirtualMm = referenceCurve.InitialReferenceRadiusVirtualMm,
            FinalReferenceRadiusVirtualMm = referenceCurve.CurrentReferenceRadiusVirtualMm,
            FinalReferenceCurvatureVirtual = referenceCurve.CurrentReferenceCurvatureVirtual,
            DisplayScalePxPerVirtualMm = referenceCurve.DisplayScalePxPerVirtualMm,
            CalibrationBarPx = referenceCurve.CalibrationBarPx,
            CalibrationBarMeasuredMm = referenceCurve.CalibrationBarMeasuredMm,
            ScreenMmPerPx = referenceCurve.ScreenMmPerPx,
            PhysicalScale = referenceCurve.PhysicalScale,
            TargetDisplayWidthMm = referenceCurve.TargetDisplayWidthMm,
            AutoComputeDisplayScaleFromTargetWidth = referenceCurve.AutoComputeDisplayScaleFromTargetWidth,
            ActualDisplayWidthMm = referenceCurve.ActualDisplayWidthMm,
            FinalReferenceRadiusDisplayMm = referenceCurve.CurrentReferenceRadiusDisplayMm,
            MatchedVisualCurvature = referenceCurve.CurrentReferenceCurvatureVirtual,
            IsEndpointResponse = endpointType != "None",
            Aborted = string.Equals(status, "aborted", StringComparison.OrdinalIgnoreCase),
            EndpointType = endpointType,
            AdjustmentMode = referenceCurve.AdjustmentMode.ToString(),
            ControlU = referenceCurve.ControlU,
            ExponentialControlBeta = referenceCurve.ExponentialControlBeta,
            SinglePressControlStep = referenceCurve.SinglePressControlStep,
            HoldControlStep = referenceCurve.HoldControlStep,
            SinglePressStepRatio = referenceCurve.SinglePressStepRatio,
            HoldStepRatio = referenceCurve.HoldStepRatio,
            KeyRepeatDelaySec = keyRepeatDelaySec,
            KeyRepeatIntervalSec = keyRepeatIntervalSec,
            ArcVerticalAlignment = referenceCurve.ArcVerticalAlignmentMode.ToString(),
            EffectiveArcHalfWidth = referenceCurve.EffectiveArcHalfWidthMm,
            EffectiveArcHalfWidthOverRRef = referenceCurve.EffectiveArcHalfWidthOverCurrentRadius,
            ClampArcHalfWidthToRadius = referenceCurve.ClampArcHalfWidthToRadius,
            IsArcHalfWidthClamped = referenceCurve.IsArcHalfWidthClamped,
            StartDefinitionMode = referenceCurve.StartDefinitionMode.ToString(),
            HighStartInitialU = referenceCurve.HighStartInitialU,
            LowStartInitialU = referenceCurve.LowStartInitialU,
            ComputedHighStartRadius = referenceCurve.ComputedHighStartRadius,
            ComputedLowStartRadius = referenceCurve.ComputedLowStartRadius,
            InitialControlU = referenceCurve.InitialControlU,
            FinalControlU = finalControlU,
            NumIncreaseKeyPresses = upCount,
            NumDecreaseKeyPresses = downCount,
            AdjustmentCount = upCount + downCount,
            UpCount = upCount,
            DownCount = downCount,
            ReferenceTrajectory = referenceCurve.BuildTrajectoryString(),
            FrequencySetting = autdController.Frequency,
            LmRadius = autdController.LMRadius,
            PointsPerCycle = autdController.PointsPerCycle,
            ThetaMode = autdController.ThetaModeName,
            PointSpacingMode = autdController.PointSpacingModeName,
            SendMode = autdController.SendModeName,
            PresetName = autdController.PresetName,
            RequestedPointRate = autdController.RequestedPointRate,
            ActualLoopRate = actualLoopRate,
            ActualEnqueueRate = actualEnqueueRate,
            EffectiveLmFrequencyHz = effectiveLmFrequencyHz,
            ResendStaticEveryLoop = autdController.ResendStaticEveryLoop,
            FingerX = autdController.CurrentFingerX,
            VirtualContactX = autdController.CurrentVirtualContactX,
            Alpha = autdController.CurrentAlpha,
            Phi = autdController.CurrentPhi,
            PressureNorm = autdController.CurrentPressureNorm,
            Amp = autdController.CurrentIntensity,
            CenterPos = autdController.CurrentCenterPosition,
            FinalPos = autdController.CurrentFinalPosition,
            Intensity = autdController.CurrentIntensity,
            DroppedFocusSends = Math.Max(0, autdController.DroppedFocusSends - _trialStartDroppedFocusSends),
            FailedFocusSends = Math.Max(0, autdController.FaultedFocusSends - _trialStartFaultedFocusSends),
            StartTrialIndex = _startTrialIndex,
            IsRetakeSession = _isRetakeSession,
            Status = status,
            Notes = notes
        };
    }

    private void ResetTrialRuntimeSnapshots()
    {
        _lastActualLoopRateDuringTrial = 0.0f;
        _lastActualEnqueueRateDuringTrial = 0.0f;
        _lastEffectiveLmFrequencyHzDuringTrial = 0.0f;
        _trialStartDroppedFocusSends = autdController != null ? autdController.DroppedFocusSends : 0;
        _trialStartFaultedFocusSends = autdController != null ? autdController.FaultedFocusSends : 0;
    }

    private void CaptureAutdRatesDuringTrial()
    {
        if (autdController == null) return;

        if (autdController.ActualLoopRate > 0.0f)
        {
            _lastActualLoopRateDuringTrial = autdController.ActualLoopRate;
        }

        if (autdController.ActualEnqueueRate > 0.0f)
        {
            _lastActualEnqueueRateDuringTrial = autdController.ActualEnqueueRate;
        }

        if (autdController.EffectiveLmFrequencyHz > 0.0f)
        {
            _lastEffectiveLmFrequencyHzDuringTrial = autdController.EffectiveLmFrequencyHz;
        }
    }

    private static string GetEndpointType(float controlU)
    {
        if (controlU <= EndpointEpsilon)
        {
            return "MinRadius";
        }

        if (controlU >= 1.0f - EndpointEpsilon)
        {
            return "MaxRadius";
        }

        return "None";
    }

    private void SetState(Experiment1TrialState nextState)
    {
        _state = nextState;
        ResetKeyRepeat();
        if (nextState != Experiment1TrialState.InterTrial && nextState != Experiment1TrialState.Aborted)
        {
            _latestStatusMessage = nextState.ToString();
        }
        RefreshUi();
    }

    private void ResetKeyRepeat()
    {
        _nextUpRepeatRealtime = 0.0f;
        _nextDownRepeatRealtime = 0.0f;
    }

    private void RefreshUi()
    {
        if (uiController == null) return;

        var viewMode = uiController.ViewMode;
        var practiceParticipantMode = IsPracticeState(_state) && viewMode == Experiment1ViewMode.Participant;
        referenceCurve.SetPracticeParticipantLayoutActive(practiceParticipantMode);
        referenceCurve.SetViewMode(viewMode);
        if (sceneLayout != null)
        {
            sceneLayout.SetRegistrationLayoutActive(_state == Experiment1TrialState.ParticipantRegistration);
            sceneLayout.SetPracticeParticipantLayoutActive(practiceParticipantMode);
            sceneLayout.SetViewMode(viewMode);
        }

        if (_state == Experiment1TrialState.StimulusActive || IsPracticeActiveState(_state))
        {
            CaptureAutdRatesDuringTrial();
        }

        uiController.SetDebugOverlayVisible(showDebugOverlay && viewMode == Experiment1ViewMode.Experimenter);
        uiController.SetStateText(_state, GetDisplayCondition(), _currentTrialIndex, _trials.Count);
        uiController.SetDebugText(BuildDebugText());
    }

    private string BuildDebugText()
    {
        var condition = GetDisplayCondition();
        var builder = new StringBuilder(1024);

        builder.AppendLine("Participant / Session");
        builder.AppendLine($"participantId: {participantId}");
        builder.AppendLine($"sessionId: {sessionId}");
        builder.AppendLine($"trial: {(_trials.Count > 0 ? _currentTrialIndex + 1 : 0)} / {_trials.Count}");
        builder.AppendLine($"conditionId: {(condition != null ? condition.ConditionId : 0)}");
        builder.AppendLine($"phase: {_state}");
        builder.AppendLine($"state: {_state}");
        builder.AppendLine();

        builder.AppendLine("Randomization");
        builder.AppendLine($"source: {_randomizationSource}");
        builder.AppendLine($"randomSeed: {_resolvedRandomSeed}");
        builder.AppendLine($"loadedTrials: {_loadedRandomizationTrials}");
        builder.AppendLine($"startTrialIndex: {_startTrialIndex}");
        builder.AppendLine($"isRetakeSession: {_isRetakeSession}");
        builder.AppendLine();

        builder.AppendLine("Condition");
        if (condition != null)
        {
            builder.AppendLine($"method: {condition.Method}");
            builder.AppendLine($"W: {condition.StimulusWidthMm:F1} mm");
            builder.AppendLine($"thetaMaxDeg: {condition.ThetaMaxDeg:F1}");
            builder.AppendLine($"startType: {condition.StartType}");
            builder.AppendLine($"derivedRadiusMm: {condition.DerivedRadiusMm:F3}");
            builder.AppendLine($"derivedHeightMm: {condition.DerivedHeightMm:F3}");
            builder.AppendLine($"derivedCurvature: {condition.DerivedCurvaturePerMm:F6}");
        }
        else
        {
            builder.AppendLine("method: -");
            builder.AppendLine("W: -");
            builder.AppendLine("thetaMaxDeg: -");
            builder.AppendLine("startType: -");
            builder.AppendLine("derivedRadiusMm: -");
            builder.AppendLine("derivedHeightMm: -");
            builder.AppendLine("derivedCurvature: -");
        }
        builder.AppendLine();

        builder.AppendLine("Reference");
        builder.AppendLine($"controlU: {referenceCurve.ControlU:F4}");
        builder.AppendLine($"R_ref: {referenceCurve.CurrentReferenceRadiusVirtualMm:F3} mm");
        builder.AppendLine($"matchedVisualCurvature: {referenceCurve.MatchedVisualCurvature:F6}");
        builder.AppendLine($"startDefinitionMode: {referenceCurve.StartDefinitionMode}");
        builder.AppendLine();

        builder.AppendLine("AUTD");
        builder.AppendLine($"AUTDReady: {autdController.IsAutdReady}");
        builder.AppendLine($"StimulusActive: {autdController.IsStimulusActive}");
        builder.AppendLine($"preset: {autdController.PresetName}");
        builder.AppendLine($"sendMode: {autdController.SendModeName}");
        builder.AppendLine($"actualLoopRate: {autdController.ActualLoopRate:F1} Hz");
        builder.AppendLine($"actualEnqueueRate: {autdController.ActualEnqueueRate:F1} Hz");
        builder.AppendLine($"effectiveLmFrequencyHz: {autdController.EffectiveLmFrequencyHz:F3} Hz");
        builder.AppendLine($"droppedFocusSends: {autdController.DroppedFocusSends}");
        builder.AppendLine();

        builder.AppendLine("CSV");
        builder.AppendLine($"currentCsvPath: {(_mainExperimentStarted ? logger.LastLogPath : "practice not logged")}");
        builder.AppendLine($"lastSaveStatus: {_latestStatusMessage}");

        return builder.ToString();
    }

    private Experiment1Condition GetDisplayCondition()
    {
        return _activePracticeCondition ?? CurrentCondition;
    }

    private static bool IsPracticeState(Experiment1TrialState state)
    {
        return state == Experiment1TrialState.Practice1Ready ||
               state == Experiment1TrialState.Practice1Active ||
               state == Experiment1TrialState.Practice1Completed ||
               state == Experiment1TrialState.Practice2Ready ||
               state == Experiment1TrialState.Practice2Active ||
               state == Experiment1TrialState.Practice2Completed;
    }

    private static bool IsPracticeActiveState(Experiment1TrialState state)
    {
        return state == Experiment1TrialState.Practice1Active ||
               state == Experiment1TrialState.Practice2Active;
    }

    private bool IsTrialIndexValid()
    {
        return _currentTrialIndex >= 0 && _currentTrialIndex < _trials.Count;
    }

    private void EnsureReferences()
    {
        if (manager == null) manager = GetComponent<Experiment1Manager1C2D>() ?? FindObjectOfType<Experiment1Manager1C2D>();
        if (autdController == null) autdController = FindObjectOfType<AUTDController1C2D_Experiment1>();
        if (referenceCurve == null) referenceCurve = GetComponent<Experiment1ReferenceCurveController>() ?? gameObject.AddComponent<Experiment1ReferenceCurveController>();
        if (uiController == null) uiController = GetComponent<Experiment1UIController>() ?? gameObject.AddComponent<Experiment1UIController>();
        if (logger == null) logger = GetComponent<Experiment1Logger>() ?? gameObject.AddComponent<Experiment1Logger>();
        if (sceneLayout == null) sceneLayout = GetComponent<Experiment1SceneLayoutController>() ?? gameObject.AddComponent<Experiment1SceneLayoutController>();
    }
}
