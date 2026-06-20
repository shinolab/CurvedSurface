using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public sealed class Experiment2ToHDoubleStaircaseTrialManager : MonoBehaviour
{
    private const int ResumeSnapshotSchemaVersion = 1;
    private const string DefaultExperimentProfile =
        "Experiment2_260610_4Theta_DoubleStaircase_MovingPressStyle_RandomizationCsv";

    [Header("Session")]
    [SerializeField] private string participantId = "P001";
    [SerializeField] private int participantNumber = 1;
    [SerializeField] private string sessionId = "S001";
    [SerializeField] private string experimentProfile = DefaultExperimentProfile;

    [Header("Flow")]
    [SerializeField] private bool startWithParticipantRegistration = true;
    [SerializeField] private bool enablePracticeFlow = true;
    [SerializeField] private bool showDebugOverlay;
    [SerializeField] private float interTrialDelaySec = 0.25f;
    [SerializeField] private float breakDurationSec = 180.0f;
    [SerializeField] private int breakAfterConditionCount = 2;

    [Header("Files")]
    [SerializeField] private string randomizationRelativeDirectory = Experiment2ToHDoubleStaircaseRandomization.RelativeDirectory;
    [SerializeField] private string randomizationCsvFileName = Experiment2ToHDoubleStaircaseRandomization.CsvFileName;
    [SerializeField] private string runtimeOutputFolder = "_outputs/experiment2-toh-4theta-double-staircase";
    [SerializeField] private string logFilePrefix = "experiment2_toh_4theta_double_staircase";

    [Header("References")]
    [SerializeField] private Experiment2ToHManager2C2D manager;
    [SerializeField] private AUTDController2C2D_Experiment2ToH autdController;
    [SerializeField] private Experiment2ToHTempoGuideView tempoGuide;
    [SerializeField] private Experiment2ToHDoubleStaircaseUIController uiController;
    [SerializeField] private Experiment2ToHDoubleStaircaseLogger logger;
    [SerializeField] private Experiment2ToHSceneLayoutController sceneLayout;

    private readonly List<Experiment2ToHDoubleStaircaseCondition> _conditions =
        new List<Experiment2ToHDoubleStaircaseCondition>(8);
    private PracticeSpec[] _practiceSpecs;
    private PracticeSpec _activePractice;
    private Experiment2ToHDoubleStaircaseState _state =
        Experiment2ToHDoubleStaircaseState.ParticipantRegistration;
    private Experiment2ToHDoubleStaircaseCondition _activeCondition;
    private Experiment2ToHDoubleStaircaseTrack _activeTrack;
    private Experiment2ToHResponse _selectedResponse = Experiment2ToHResponse.None;
    private string _selectedResponseKey = string.Empty;
    private string _responseSelectedTime = string.Empty;
    private int _randomSeed;
    private int _currentPracticeIndex;
    private int _currentConditionIndex;
    private int _globalTrialIndex = 1;
    private float _trialStartRealtime;
    private string _trialStartTime = string.Empty;
    private float _interTrialUntilRealtime;
    private float _breakStartedRealtime;
    private string _latestStatus = "Not started";
    private string _randomizationCsvPath = string.Empty;
    private string _lastResumeSnapshotPath = string.Empty;
    private string _resumedFromCsvPath = string.Empty;
    private string _resumedFromSnapshotPath = string.Empty;
    private string _availableResumeSnapshotPath = string.Empty;
    private string _resumeSummaryText = string.Empty;
    private string _lastUndoStatus = string.Empty;
    private int _lastCompletedTrialIndex;
    private int _nextTrialRowId = 1;
    private int _nextCsvRowIndex = 1;
    private bool _mainStarted;
    private UndoSnapshot _lastUndoSnapshot;
    private ResumeSnapshotData _availableResumeSnapshot;

    private string ExperimentProfile => string.IsNullOrWhiteSpace(experimentProfile)
        ? DefaultExperimentProfile
        : experimentProfile.Trim();

    private sealed class PracticeSpec
    {
        public int Index;
        public float ThetaMaxDeg;
        public float DistanceMm;
        public Experiment2ToHResponse ExpectedResponse;
        public string ReadyText;
        public string ResponseExtraText;
        public bool HapticOnDuringReady;
        public bool ShowSingleVisualPreview;
        public bool ShowTempoDuringResponse;
    }

    private sealed class UndoSnapshot
    {
        public List<Experiment2ToHDoubleStaircaseCondition> Conditions =
            new List<Experiment2ToHDoubleStaircaseCondition>(8);
        public int CurrentConditionIndex;
        public int GlobalTrialIndex;
        public int LastCompletedTrialIndex;
        public string ActiveTrackStartType;
        public int UndoTargetGlobalTrialIndex;
        public string UndoTargetConditionId;
        public string UndoTargetTrackStartType;
        public int UndoTargetTrialRowId;
        public int UndoTargetCsvRowIndex;
    }

    [Serializable]
    private sealed class ResumeSnapshotData
    {
        public int schemaVersion;
        public string experimentProfile;
        public string participantId;
        public string sessionId;
        public string csvPath;
        public string randomizationCsvPath;
        public int randomSeed;
        public List<ConditionSnapshot> conditionOrder = new List<ConditionSnapshot>();
        public int currentConditionOrderIndex;
        public string currentState;
        public string activeTrackStartType;
        public int globalTrialIndex;
        public int lastCompletedTrialIndex;
        public int nextTrialRowId;
        public int nextCsvRowIndex;
        public bool isInBreak;
        public float breakRemainingSec;
        public string snapshotSavedTime;
    }

    [Serializable]
    private sealed class ConditionSnapshot
    {
        public int canonicalConditionIndex;
        public int conditionOrderIndex;
        public int conditionCount;
        public string conditionId;
        public float stimulusWidthMm;
        public float thetaMaxDeg;
        public float thetaMaxRad;
        public int conditionSeed;
        public float dMinMm;
        public float dMaxMm;
        public float lowStartMm;
        public float highStartMm;
        public bool conditionFinished;
        public float conditionThresholdMm;
        public List<string> lowHighPresentationHistory = new List<string>();
        public TrackSnapshot lowTrack;
        public TrackSnapshot highTrack;
    }

    [Serializable]
    private sealed class TrackSnapshot
    {
        public string trackLabel;
        public string startType;
        public string directionProfile;
        public float currentDistanceMm;
        public string previousDirection;
        public int reversalCount;
        public List<float> reversalDistancesMm = new List<float>();
        public int trialCount;
        public int boundaryClampCount;
        public string trackState;
        public string finishReason;
        public bool isFinished;
        public float trackThresholdMm;
        public string trackThresholdSourceReversals;
    }

    private void Awake()
    {
        showDebugOverlay = false;
        EnsureReferences();
        DisableLegacyRuntimeComponents();
        SuppressLegacyRuntimeOverlays();
    }

    private void OnValidate()
    {
        participantNumber = Mathf.Clamp(participantNumber, 1, 40);
        interTrialDelaySec = Mathf.Max(0.0f, interTrialDelaySec);
        breakDurationSec = Mathf.Max(0.0f, breakDurationSec);
    }

    private void Start()
    {
        showDebugOverlay = false;
        EnsureReferences();
        DisableLegacyRuntimeComponents();
        SuppressLegacyRuntimeOverlays();
        CreatePracticeSpecs();
        uiController.SetRegistrationInitialValue(participantNumber, sessionId);

        if (TryFindLatestResumeSnapshot(out _availableResumeSnapshot, out _availableResumeSnapshotPath))
        {
            EnterResumeConfirmation();
        }
        else if (startWithParticipantRegistration)
        {
            EnterParticipantRegistration();
        }
        else
        {
            if (!InitializeMainSession())
            {
                uiController.SetRegistrationError(Experiment2ToHDoubleStaircaseRandomization.MissingOrInvalidMessage);
                EnterParticipantRegistration();
            }
            else if (enablePracticeFlow)
            {
                EnterPracticeReady(0);
            }
            else
            {
                SelectNextTrackAndEnterReady("Main experiment ready");
            }
        }
    }

    private void Update()
    {
        EnsureReferences();
        SuppressLegacyRuntimeOverlays();

        if (Input.GetKeyDown(KeyCode.T))
        {
            showDebugOverlay = !showDebugOverlay;
            RefreshUi();
        }

        if (_state != Experiment2ToHDoubleStaircaseState.Finished &&
            _state != Experiment2ToHDoubleStaircaseState.Aborted &&
            Input.GetKeyDown(KeyCode.Escape))
        {
            AbortExperiment("Esc pressed");
            return;
        }

        switch (_state)
        {
            case Experiment2ToHDoubleStaircaseState.ResumeConfirmation:
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    ResumePreviousSession();
                }
                else if (Input.GetKeyDown(KeyCode.N))
                {
                    StartNewSessionFromResumePrompt();
                }
                break;
            case Experiment2ToHDoubleStaircaseState.ParticipantRegistration:
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    ConfirmRegistration();
                }
                break;
            case Experiment2ToHDoubleStaircaseState.PracticeTrialReady:
                if (IsStartKeyDown())
                {
                    StartPracticeResponse();
                }
                break;
            case Experiment2ToHDoubleStaircaseState.PracticeResponse:
                HandleResponseSelectionInput();
                if (IsConfirmKeyDown())
                {
                    ConfirmPracticeResponse();
                }
                break;
            case Experiment2ToHDoubleStaircaseState.MainTrialReady:
                if (Input.GetKeyDown(KeyCode.U))
                {
                    TryUndoLastConfirmedTrial();
                }
                else if (IsStartKeyDown())
                {
                    StartMainResponse();
                }
                break;
            case Experiment2ToHDoubleStaircaseState.MainResponse:
                if (Input.GetKeyDown(KeyCode.U))
                {
                    TryUndoLastConfirmedTrial();
                }
                else
                {
                    HandleResponseSelectionInput();
                    if (IsConfirmKeyDown())
                    {
                        ConfirmMainResponse();
                    }
                }
                break;
            case Experiment2ToHDoubleStaircaseState.InterTrial:
                if (Time.realtimeSinceStartup >= _interTrialUntilRealtime)
                {
                    SelectNextTrackAndEnterReady("Next trial ready");
                }
                break;
            case Experiment2ToHDoubleStaircaseState.Break:
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    ResumeAfterBreak();
                }
                break;
        }

        RefreshUi();
    }

    private void EnterParticipantRegistration()
    {
        _mainStarted = false;
        _globalTrialIndex = 1;
        _lastCompletedTrialIndex = 0;
        _nextTrialRowId = 1;
        _nextCsvRowIndex = 1;
        _currentPracticeIndex = 0;
        _currentConditionIndex = 0;
        _activePractice = null;
        _activeCondition = null;
        _activeTrack = null;
        _conditions.Clear();
        _selectedResponse = Experiment2ToHResponse.None;
        _selectedResponseKey = string.Empty;
        _responseSelectedTime = string.Empty;
        _lastUndoSnapshot = null;
        _lastUndoStatus = string.Empty;
        _lastResumeSnapshotPath = string.Empty;
        _resumedFromCsvPath = string.Empty;
        _resumedFromSnapshotPath = string.Empty;
        tempoGuide.Hide();
        autdController?.SetStimulusActive(false);
        SetState(Experiment2ToHDoubleStaircaseState.ParticipantRegistration, "Participant registration");
    }

    private void EnterResumeConfirmation()
    {
        _resumeSummaryText = BuildResumeSummary(_availableResumeSnapshot);
        tempoGuide.Hide();
        autdController?.SetStimulusActive(false);
        SetState(Experiment2ToHDoubleStaircaseState.ResumeConfirmation, "Resume previous session");
    }

    private void StartNewSessionFromResumePrompt()
    {
        _availableResumeSnapshot = null;
        _availableResumeSnapshotPath = string.Empty;
        _resumeSummaryText = string.Empty;
        EnterParticipantRegistration();
    }

    private void ConfirmRegistration()
    {
        if (!uiController.TryGetRegistrationValues(out participantNumber, out participantId, out sessionId, out var error))
        {
            _latestStatus = error;
            RefreshUi();
            return;
        }

        if (!InitializeMainSession())
        {
            uiController.SetRegistrationError(Experiment2ToHDoubleStaircaseRandomization.MissingOrInvalidMessage);
            SetState(
                Experiment2ToHDoubleStaircaseState.ParticipantRegistration,
                Experiment2ToHDoubleStaircaseRandomization.MissingOrInvalidMessage);
            return;
        }

        if (enablePracticeFlow)
        {
            EnterPracticeReady(0);
        }
        else
        {
            SelectNextTrackAndEnterReady("Main experiment ready");
        }
    }

    private bool InitializeMainSession()
    {
        _conditions.Clear();
        _randomSeed = 620000 + participantNumber;
        _randomizationCsvPath = Experiment2ToHDoubleStaircaseRandomization.FullCsvPathFor(
            randomizationRelativeDirectory,
            randomizationCsvFileName);

        if (!Experiment2ToHDoubleStaircaseRandomization.TryLoadForParticipant(
            participantNumber,
            _randomizationCsvPath,
            out var randomizationRows,
            out var error))
        {
            _latestStatus = string.IsNullOrEmpty(error)
                ? Experiment2ToHDoubleStaircaseRandomization.MissingOrInvalidMessage
                : error;
            return false;
        }

        for (var i = 0; i < randomizationRows.Count; i++)
        {
            var row = randomizationRows[i];
            var condition = new Experiment2ToHDoubleStaircaseCondition(
                Experiment2ToHDoubleStaircaseRandomization.CanonicalConditionIndexFor(row.StimulusWidthMm, row.ThetaMaxDeg),
                row.ConditionId,
                row.ThetaMaxDeg,
                row.ConditionSeed,
                row.StimulusWidthMm,
                row.DMinMm,
                row.DMaxMm,
                row.LowStartMm,
                row.HighStartMm)
            {
                ConditionOrderIndex = row.ConditionOrderIndex,
                ConditionCount = randomizationRows.Count,
                ThetaMaxRad = row.ThetaMaxRad,
            };
            _conditions.Add(condition);
        }

        ApplyConditionCountToConditions();

        _currentConditionIndex = 0;
        _globalTrialIndex = 1;
        _lastCompletedTrialIndex = 0;
        _nextTrialRowId = 1;
        _nextCsvRowIndex = 1;
        _mainStarted = false;
        _lastUndoSnapshot = null;
        _lastUndoStatus = string.Empty;
        _activeCondition = _conditions.Count > 0 ? _conditions[0] : null;
        _activeTrack = null;
        _latestStatus = string.Format(
            CultureInfo.InvariantCulture,
            "Session initialized: participant={0}, randomization rows={1}",
            participantId,
            _conditions.Count);
        return _conditions.Count == 4 || _conditions.Count == 8;
    }

    private void CreatePracticeSpecs()
    {
        _practiceSpecs = new[]
        {
            new PracticeSpec
            {
                Index = 1,
                ThetaMaxDeg = 85.0f,
                DistanceMm = 24.0f,
                ExpectedResponse = Experiment2ToHResponse.Two,
                HapticOnDuringReady = true,
                ShowSingleVisualPreview = true,
                ShowTempoDuringResponse = false,
                ReadyText = "In this experiment, you will judge how many convex surfaces you perceive.\n"
                    + "Move your finger left and right and check whether the haptic sensation feels like the image.",
                ResponseExtraText = "Move your finger left and right 1 to 3 times, then decide how many convex surfaces you felt.",
            },
            new PracticeSpec
            {
                Index = 2,
                ThetaMaxDeg = 85.0f,
                DistanceMm = 0.0f,
                ExpectedResponse = Experiment2ToHResponse.One,
                HapticOnDuringReady = false,
                ShowSingleVisualPreview = false,
                ShowTempoDuringResponse = true,
                ReadyText = "From now on, the preview image you just saw will not be shown.\n"
                    + "A finger tempo guide will also appear in the upper right.",
                ResponseExtraText = "In some trials, the two convex surfaces may overlap completely.\n"
                    + "Move your finger left and right 1 to 3 times, then decide how many convex surfaces you felt.",
            },
            new PracticeSpec
            {
                Index = 3,
                ThetaMaxDeg = 85.0f,
                DistanceMm = 9.0f,
                ExpectedResponse = Experiment2ToHResponse.None,
                HapticOnDuringReady = false,
                ShowSingleVisualPreview = false,
                ShowTempoDuringResponse = true,
                ReadyText = "This is the final practice.",
                ResponseExtraText = "In some trials, the two convex surfaces may overlap slightly.\n"
                    + "Move your finger left and right 1 to 3 times, then decide how many convex surfaces you felt.",
            },
        };
    }

    private void ApplyConditionCountToConditions()
    {
        var conditionCount = Mathf.Max(1, _conditions.Count);
        for (var i = 0; i < _conditions.Count; i++)
        {
            if (_conditions[i] != null)
            {
                _conditions[i].ConditionCount = conditionCount;
            }
        }
    }

    private void EnterPracticeReady(int practiceArrayIndex)
    {
        if (_practiceSpecs == null || practiceArrayIndex >= _practiceSpecs.Length)
        {
            SelectNextTrackAndEnterReady("Main experiment ready");
            return;
        }

        _activePractice = _practiceSpecs[practiceArrayIndex];
        _currentPracticeIndex = practiceArrayIndex;
        _selectedResponse = Experiment2ToHResponse.None;
        _selectedResponseKey = string.Empty;
        _responseSelectedTime = string.Empty;
        ApplyPracticeCondition(_activePractice);
        tempoGuide.Hide();
        autdController?.SetStimulusActive(_activePractice.HapticOnDuringReady);
        SetState(
            Experiment2ToHDoubleStaircaseState.PracticeTrialReady,
            string.Format(CultureInfo.InvariantCulture, "Practice {0} ready", _activePractice.Index));
    }

    private void StartPracticeResponse()
    {
        if (_activePractice == null)
        {
            return;
        }

        ApplyPracticeCondition(_activePractice);
        _selectedResponse = Experiment2ToHResponse.None;
        _selectedResponseKey = string.Empty;
        _responseSelectedTime = string.Empty;

        if (_activePractice.ShowTempoDuringResponse)
        {
            tempoGuide.Show();
        }
        else
        {
            tempoGuide.Hide();
        }

        autdController?.SetStimulusActive(true);
        SetState(
            Experiment2ToHDoubleStaircaseState.PracticeResponse,
            string.Format(CultureInfo.InvariantCulture, "Practice {0} response", _activePractice.Index));
    }

    private void ConfirmPracticeResponse()
    {
        if (_selectedResponse == Experiment2ToHResponse.None)
        {
            _latestStatus = "Select an answer before confirming.";
            RefreshUi();
            return;
        }

        autdController?.SetStimulusActive(false);
        tempoGuide.Hide();
        var nextPracticeIndex = _currentPracticeIndex + 1;
        if (_practiceSpecs != null && nextPracticeIndex < _practiceSpecs.Length)
        {
            EnterPracticeReady(nextPracticeIndex);
        }
        else
        {
            SelectNextTrackAndEnterReady("Main experiment ready");
        }
    }

    private void SelectNextTrackAndEnterReady(string status)
    {
        if (_conditions.Count == 0)
        {
            FinishExperiment();
            return;
        }

        _activeCondition = _conditions[_currentConditionIndex];
        var activeTracks = _activeCondition.ActiveTracks();
        if (activeTracks.Count == 0)
        {
            CompleteConditionOrFinish();
            return;
        }

        _activeTrack = SelectTrackForCondition(_activeCondition, activeTracks);
        if (_activeTrack == null)
        {
            CompleteConditionOrFinish();
            return;
        }

        _activeCondition.RecordTrackPresentation(_activeTrack.StartType);
        ApplyMainCondition();
        _lastUndoStatus = string.Empty;
        _selectedResponse = Experiment2ToHResponse.None;
        _selectedResponseKey = string.Empty;
        _responseSelectedTime = string.Empty;
        tempoGuide.Hide();
        autdController?.SetStimulusActive(false);
        SetState(Experiment2ToHDoubleStaircaseState.MainTrialReady, status);
    }

    private Experiment2ToHDoubleStaircaseTrack SelectTrackForCondition(
        Experiment2ToHDoubleStaircaseCondition condition,
        List<Experiment2ToHDoubleStaircaseTrack> activeTracks)
    {
        if (condition == null || activeTracks == null || activeTracks.Count == 0)
        {
            return null;
        }

        if (activeTracks.Count == 1)
        {
            return activeTracks[0];
        }

        var random = new System.Random(condition.ConditionSeed);
        var randomDrawCount = condition.LowHighPresentationHistory != null
            ? condition.LowHighPresentationHistory.Count
            : 0;
        var choice = 0;
        for (var i = 0; i <= randomDrawCount; i++)
        {
            choice = random.Next(2);
        }

        var preferredStartType = choice == 0 ? Experiment2ToHStartType.LowStart : Experiment2ToHStartType.HighStart;
        var preferredTrack = FindTrackByStartType(condition, preferredStartType.ToString());
        if (preferredTrack != null && preferredTrack.IsActive)
        {
            return preferredTrack;
        }

        return preferredStartType == Experiment2ToHStartType.LowStart ? condition.HighTrack : condition.LowTrack;
    }

    private void StartMainResponse()
    {
        if (_activeCondition == null || _activeTrack == null)
        {
            SelectNextTrackAndEnterReady("Main experiment ready");
            return;
        }

        if (!_mainStarted)
        {
            _mainStarted = true;
            logger.Open(participantId, sessionId);
        }

        ApplyMainCondition();
        _selectedResponse = Experiment2ToHResponse.None;
        _selectedResponseKey = string.Empty;
        _responseSelectedTime = string.Empty;
        _trialStartRealtime = Time.realtimeSinceStartup;
        _trialStartTime = TimestampForCsv();
        tempoGuide.Show();
        autdController?.SetStimulusActive(true);
        SetState(Experiment2ToHDoubleStaircaseState.MainResponse, "Response");
    }

    private void ConfirmMainResponse()
    {
        if (_activeCondition == null || _activeTrack == null)
        {
            return;
        }

        if (_selectedResponse == Experiment2ToHResponse.None)
        {
            _latestStatus = "Select an answer before confirming.";
            RefreshUi();
            return;
        }

        var undoSnapshot = CaptureUndoSnapshotForCurrentTrial();
        var trialEndTime = TimestampForCsv();
        var responseTimeSec = Math.Max(0.0, Time.realtimeSinceStartup - _trialStartRealtime);
        var responseConfirmedAt = trialEndTime;
        var result = _activeTrack.ApplyResponse(_selectedResponse);
        var row = BuildTrialRow(result, trialEndTime, responseTimeSec, responseConfirmedAt);
        row.SnapshotPath = ExpectedResumeSnapshotPath();
        AssignNewTrialRowIdentifiers(ref row);
        undoSnapshot.UndoTargetTrialRowId = row.TrialRowId;
        undoSnapshot.UndoTargetCsvRowIndex = row.CsvRowIndex;
        logger.AppendTrial(row);
        AdvanceRowCountersAfterWrite(row);
        _latestStatus = string.Format(
            CultureInfo.InvariantCulture,
            "Saved trial {0}: {1} {2}, d={3:0.#}mm, reversals={4}",
            _globalTrialIndex,
            _activeTrack.StartType,
            Experiment2ToHDoubleStaircaseTrack.ResponseCode(_selectedResponse),
            result.DistanceAfterResponseMm,
            result.ReversalCount);

        _lastCompletedTrialIndex = _globalTrialIndex;
        _lastUndoSnapshot = undoSnapshot;
        _globalTrialIndex++;
        _selectedResponse = Experiment2ToHResponse.None;
        _selectedResponseKey = string.Empty;
        _responseSelectedTime = string.Empty;
        autdController?.SetStimulusActive(false);
        tempoGuide.Hide();
        CompleteConditionOrContinue();
        WriteResumeSnapshot(row.SnapshotPath);
    }

    private void CompleteConditionOrContinue()
    {
        if (_activeCondition != null && _activeCondition.IsFinished)
        {
            CompleteConditionOrFinish();
            return;
        }

        _interTrialUntilRealtime = Time.realtimeSinceStartup + interTrialDelaySec;
        SetState(Experiment2ToHDoubleStaircaseState.InterTrial, "Inter trial");
    }

    private void CompleteConditionOrFinish()
    {
        var completedConditions = _currentConditionIndex + 1;
        if (completedConditions >= _conditions.Count)
        {
            FinishExperiment();
            return;
        }

        if (ShouldEnterBreakAfterCondition(completedConditions))
        {
            EnterBreak(completedConditions);
            return;
        }

        _currentConditionIndex++;
        SelectNextTrackAndEnterReady("Next condition ready");
    }

    private bool ShouldEnterBreakAfterCondition(int completedConditions)
    {
        return breakAfterConditionCount > 0 &&
            completedConditions == breakAfterConditionCount &&
            completedConditions < _conditions.Count;
    }

    private void EnterBreak(int completedConditions)
    {
        tempoGuide.Hide();
        autdController?.SetStimulusActive(false);
        _breakStartedRealtime = Time.realtimeSinceStartup;
        SetState(
            Experiment2ToHDoubleStaircaseState.Break,
            string.Format(CultureInfo.InvariantCulture, "Break after Condition {0}", completedConditions));
        WriteResumeSnapshot(ExpectedResumeSnapshotPath());
    }

    private void ResumeAfterBreak()
    {
        _currentConditionIndex++;
        SelectNextTrackAndEnterReady("Next condition ready");
        WriteResumeSnapshot(ExpectedResumeSnapshotPath());
    }

    private void FinishExperiment()
    {
        tempoGuide.Hide();
        autdController?.SetStimulusActive(false);
        SetState(Experiment2ToHDoubleStaircaseState.Finished, "Finished");
        WriteResumeSnapshot(ExpectedResumeSnapshotPath());
        logger.Close();
    }

    private void AbortExperiment(string reason)
    {
        if (_activeTrack != null && _state == Experiment2ToHDoubleStaircaseState.MainResponse)
        {
            _activeTrack.Abort();
        }

        tempoGuide.Hide();
        autdController?.SetStimulusActive(false);
        logger.Close();
        SetState(Experiment2ToHDoubleStaircaseState.Aborted, "Aborted: " + reason);
    }

    private Experiment2ToHDoubleStaircaseCsvRow BuildTrialRow(
        Experiment2ToHDoubleStaircaseApplyResult result,
        string trialEndTime,
        double responseTimeSec,
        string responseConfirmedAt)
    {
        var condition = _activeCondition;
        var track = _activeTrack;
        return new Experiment2ToHDoubleStaircaseCsvRow
        {
            RowType = "Trial",
            ParticipantId = participantId,
            SessionId = sessionId,
            RandomSeed = _randomSeed,
            GlobalTrialIndex = _globalTrialIndex,
            ConditionOrderIndex = condition != null ? condition.ConditionOrderIndex : 0,
            ConditionId = condition != null ? condition.ConditionId : string.Empty,
            ConditionProgressText = condition != null ? condition.ProgressText : string.Empty,
            StimulusWidthMm = condition != null ? condition.StimulusWidthMm : 0.0f,
            AppliedStimulusWidthMm = manager != null ? manager.StimulusWidthMm : (condition != null ? condition.StimulusWidthMm : 0.0f),
            ThetaMaxDeg = condition != null ? condition.ThetaMaxDeg : 0.0f,
            ThetaMaxRad = condition != null ? condition.ThetaMaxRad : 0.0f,
            ConditionSeed = condition != null ? condition.ConditionSeed : 0,
            RandomizationCsvPath = _randomizationCsvPath,
            TrackStartType = track != null ? track.StartType.ToString() : string.Empty,
            TrackDirectionProfile = track != null ? track.DirectionProfile : string.Empty,
            TrackTrialIndex = result.TrackTrialIndex,
            DistanceBeforeResponseMm = result.DistanceBeforeResponseMm,
            CurrentStepMm = result.CurrentStepMm,
            StepScheduleType = Experiment2ToHDoubleStaircaseDefaults.StepScheduleType,
            DMinMm = condition != null ? condition.DMinMm : Experiment2ToHDoubleStaircaseDefaults.DistanceMinMm,
            DMaxMm = condition != null ? condition.DMaxMm : Experiment2ToHDoubleStaircaseDefaults.DistanceMaxMm,
            Response = Experiment2ToHDoubleStaircaseTrack.ResponseLabel(_selectedResponse),
            ResponseCode = Experiment2ToHDoubleStaircaseTrack.ResponseCode(_selectedResponse),
            SelectedResponseBeforeConfirm = _selectedResponseKey,
            ResponseSelectedAt = _responseSelectedTime,
            ResponseConfirmedAt = responseConfirmedAt,
            DirectionBeforeResponse = result.DirectionBeforeResponse.ToString(),
            DirectionAfterResponse = result.DirectionAfterResponse.ToString(),
            IsReversal = result.IsReversal,
            ReversalCount = result.ReversalCount,
            ReversalIndex = result.ReversalIndex,
            ReversalDistanceMm = result.ReversalDistanceMm,
            ReversalDistancesSoFarMm = result.ReversalDistancesSoFarMm,
            DistanceAfterResponseMm = result.DistanceAfterResponseMm,
            TrackState = result.TrackState.ToString(),
            FinishReason = result.FinishReason.ToString(),
            TrackThresholdMm = result.TrackThresholdMm,
            TrackThresholdSourceReversals = result.TrackThresholdSourceReversals,
            ConditionThresholdMm = condition != null ? condition.ConditionThresholdMm : float.NaN,
            TrialStartTime = _trialStartTime,
            TrialEndTime = trialEndTime,
            ResponseTimeSec = responseTimeSec,
            TempoGuideVisible = tempoGuide != null && tempoGuide.Visible,
            TempoGuideRangeMm = tempoGuide != null ? tempoGuide.RangeMm : Experiment2ToHDoubleStaircaseDefaults.TempoGuideHalfRangeMm * 2.0f,
            TempoGuideSpeedMmPerSec = tempoGuide != null ? tempoGuide.SpeedMmPerSec : Experiment2ToHDoubleStaircaseDefaults.TempoGuideSpeedMmPerSec,
            TempoGuideEndpointPauseSec = tempoGuide != null ? tempoGuide.EndpointPauseSec : Experiment2ToHDoubleStaircaseDefaults.TempoGuideEndpointPauseSec,
            ActualLoopRate = autdController != null ? autdController.ActualLoopRate : 0.0f,
            ActualEnqueueRate = autdController != null ? autdController.ActualEnqueueRate : 0.0f,
            EffectiveLmFrequencyHz = autdController != null ? autdController.EffectiveLmFrequencyHz : 0.0f,
            QueuedFocusSends = autdController != null ? autdController.QueuedFocusSends : 0,
            FaultedFocusSends = autdController != null ? autdController.FaultedFocusSends : 0,
            BoundaryClamped = result.BoundaryClamped,
            BoundaryClampCount = result.BoundaryClampCount,
            LowHighPresentationHistory = condition != null ? condition.LowHighPresentationHistoryText() : string.Empty,
            ExperimentProfile = ExperimentProfile,
        };
    }

    private void AssignNewTrialRowIdentifiers(ref Experiment2ToHDoubleStaircaseCsvRow row)
    {
        row.CsvRowIndex = Mathf.Max(1, _nextCsvRowIndex);
        row.TrialRowId = Mathf.Max(1, _nextTrialRowId);
    }

    private void AssignCsvRowIdentifier(ref Experiment2ToHDoubleStaircaseCsvRow row)
    {
        row.CsvRowIndex = Mathf.Max(1, _nextCsvRowIndex);
    }

    private void AdvanceRowCountersAfterWrite(Experiment2ToHDoubleStaircaseCsvRow row)
    {
        if (row.CsvRowIndex >= _nextCsvRowIndex)
        {
            _nextCsvRowIndex = row.CsvRowIndex + 1;
        }

        if (row.TrialRowId >= _nextTrialRowId)
        {
            _nextTrialRowId = row.TrialRowId + 1;
        }
    }

    private void HandleResponseSelectionInput()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad6))
        {
            _selectedResponse = Experiment2ToHResponse.One;
            _selectedResponseKey = Input.GetKeyDown(KeyCode.Alpha1) ? "1" : "Keypad6";
            _responseSelectedTime = TimestampForCsv();
            _latestStatus = "Selected one convex surface";
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad9))
        {
            _selectedResponse = Experiment2ToHResponse.Two;
            _selectedResponseKey = Input.GetKeyDown(KeyCode.Alpha2) ? "2" : "Keypad9";
            _responseSelectedTime = TimestampForCsv();
            _latestStatus = "Selected two convex surfaces";
        }
    }

    private void ApplyPracticeCondition(PracticeSpec practice)
    {
        if (practice == null || manager == null)
        {
            return;
        }

        manager.ApplyCondition(
            new Experiment2ToHCondition(
                -200 - practice.Index,
                Experiment2ToHMethod.Position,
                Experiment2ToHDoubleStaircaseDefaults.StimulusWidthMm,
                practice.ThetaMaxDeg * Mathf.Deg2Rad,
                practice.DistanceMm));
    }

    private void ApplyMainCondition()
    {
        if (_activeCondition == null || _activeTrack == null || manager == null)
        {
            return;
        }

        manager.ApplyCondition(_activeCondition.ToHapticCondition(_activeTrack));
    }

    private string BuildInstructionText()
    {
        switch (_state)
        {
            case Experiment2ToHDoubleStaircaseState.ResumeConfirmation:
                return _resumeSummaryText;
            case Experiment2ToHDoubleStaircaseState.PracticeTrialReady:
                return _activePractice != null ? _activePractice.ReadyText : string.Empty;
            case Experiment2ToHDoubleStaircaseState.PracticeResponse:
                return _activePractice != null ? _activePractice.ResponseExtraText : string.Empty;
            case Experiment2ToHDoubleStaircaseState.MainTrialReady:
                return _lastUndoStatus;
            case Experiment2ToHDoubleStaircaseState.MainResponse:
                return "Move your finger left and right 1 to 3 times, then decide how many convex surfaces you felt.";
            case Experiment2ToHDoubleStaircaseState.InterTrial:
                return "Next trial is preparing.";
            case Experiment2ToHDoubleStaircaseState.Aborted:
                return _latestStatus;
            default:
                return string.Empty;
        }
    }

    private void RefreshUi()
    {
        if (uiController == null)
        {
            return;
        }

        uiController.SetView(
            _state,
            _latestStatus,
            BuildInstructionText(),
            _activeCondition != null ? _activeCondition.ProgressText : string.Empty,
            SelectedResponseText(),
            BuildDebugText(),
            BreakRemainingSec(),
            _activePractice != null ? _activePractice.Index : 0,
            _activePractice != null && _activePractice.ShowSingleVisualPreview &&
                _state == Experiment2ToHDoubleStaircaseState.PracticeTrialReady,
            showDebugOverlay);
    }

    private string SelectedResponseText()
    {
        if (_selectedResponse == Experiment2ToHResponse.None)
        {
            return string.Empty;
        }

        switch (_selectedResponse)
        {
            case Experiment2ToHResponse.One:
                return "1";
            case Experiment2ToHResponse.Two:
                return "2";
            case Experiment2ToHResponse.None:
            default:
                return string.Empty;
        }
    }

    private string BuildDebugText()
    {
        var builder = new StringBuilder(1024);
        builder.AppendLine("Experiment2 ToH 4Theta DoubleStaircase");
        builder.AppendLine("state: " + _state);
        builder.AppendLine("participantId: " + participantId);
        builder.AppendLine("sessionId: " + sessionId);
        builder.AppendLine("randomSeed: " + _randomSeed.ToString(CultureInfo.InvariantCulture));
        builder.AppendLine("randomizationCsv: " + (string.IsNullOrEmpty(_randomizationCsvPath) ? "(not loaded)" : _randomizationCsvPath));
        builder.AppendLine("globalTrialIndex: " + _globalTrialIndex.ToString(CultureInfo.InvariantCulture));
        builder.AppendLine("lastCompletedTrialIndex: " + _lastCompletedTrialIndex.ToString(CultureInfo.InvariantCulture));
        builder.AppendLine("nextTrialRowId: " + _nextTrialRowId.ToString(CultureInfo.InvariantCulture));
        builder.AppendLine("nextCsvRowIndex: " + _nextCsvRowIndex.ToString(CultureInfo.InvariantCulture));
        if (IsPracticeState(_state) && _activePractice != null)
        {
            builder.AppendLine("condition: Practice " + _activePractice.Index.ToString(CultureInfo.InvariantCulture));
            builder.AppendLine(string.Format(CultureInfo.InvariantCulture, "W=10.0 theta={0:F1} d={1:F1}", _activePractice.ThetaMaxDeg, _activePractice.DistanceMm));
        }
        else if (_activeCondition != null)
        {
            builder.AppendLine("condition: " + _activeCondition.ProgressText + " " + _activeCondition.ConditionId);
            builder.AppendLine(string.Format(CultureInfo.InvariantCulture, "W={0:F1} theta={1:F1}", _activeCondition.StimulusWidthMm, _activeCondition.ThetaMaxDeg));
            builder.AppendLine("conditionSeed: " + _activeCondition.ConditionSeed.ToString(CultureInfo.InvariantCulture));
            builder.AppendLine("lowHighHistory: " + _activeCondition.LowHighPresentationHistoryText());
        }
        AppendAppliedHapticDebug(builder);
        if (_activeTrack != null)
        {
            builder.AppendLine("track: " + _activeTrack.StartType + " " + _activeTrack.DirectionProfile);
            builder.AppendLine(string.Format(CultureInfo.InvariantCulture, "d={0:G9}mm step={1:G9}mm", _activeTrack.CurrentDistanceMm, _activeTrack.CurrentStepMm));
            builder.AppendLine("reversals: " + _activeTrack.ReversalCount.ToString(CultureInfo.InvariantCulture));
            builder.AppendLine("trackState: " + _activeTrack.TrackState);
            builder.AppendLine("reversalDistances: " + _activeTrack.ReversalDistancesText());
        }
        builder.AppendLine("selected: " + (string.IsNullOrEmpty(SelectedResponseText()) ? "-" : SelectedResponseText()));
        if (!string.IsNullOrEmpty(_lastUndoStatus))
        {
            builder.AppendLine("undo: " + _lastUndoStatus);
        }
        if (tempoGuide != null && tempoGuide.Visible)
        {
            builder.AppendLine(tempoGuide.DebugSummary);
        }
        builder.AppendLine("csv: " + (logger != null && !string.IsNullOrEmpty(logger.LastLogPath) ? logger.LastLogPath : "(not open)"));
        builder.AppendLine("snapshot: " + (string.IsNullOrEmpty(_lastResumeSnapshotPath) ? "(not saved)" : _lastResumeSnapshotPath));
        if (!string.IsNullOrEmpty(_resumedFromSnapshotPath))
        {
            builder.AppendLine("resumedFromSnapshot: " + _resumedFromSnapshotPath);
        }
        if (autdController != null)
        {
            builder.AppendLine(string.Format(CultureInfo.InvariantCulture, "AUTD active={0} loop={1:F1}Hz enqueue={2:F1}Hz", autdController.IsStimulusActive, autdController.ActualLoopRate, autdController.ActualEnqueueRate));
            builder.AppendLine(string.Format(CultureInfo.InvariantCulture, "queued={0} faulted={1}", autdController.QueuedFocusSends, autdController.FaultedFocusSends));
        }
        return builder.ToString();
    }

    private void AppendAppliedHapticDebug(StringBuilder builder)
    {
        if (builder == null || manager == null)
        {
            return;
        }

        builder.AppendLine(string.Format(
            CultureInfo.InvariantCulture,
            "appliedHaptic: method={0} W={1:F1} theta={2:F1} d={3:F1}",
            manager.MethodLabel,
            manager.StimulusWidthMm,
            manager.ThetaMaxDeg,
            manager.CurveDistanceMm));

        if (!string.IsNullOrEmpty(manager.ValidationWarning))
        {
            builder.AppendLine("appliedHapticWarning: " + manager.ValidationWarning);
        }
    }

    private static bool IsPracticeState(Experiment2ToHDoubleStaircaseState state)
    {
        return state == Experiment2ToHDoubleStaircaseState.PracticeTrialReady ||
            state == Experiment2ToHDoubleStaircaseState.PracticeResponse;
    }

    private float BreakRemainingSec()
    {
        if (_state != Experiment2ToHDoubleStaircaseState.Break)
        {
            return 0.0f;
        }

        return Mathf.Max(0.0f, breakDurationSec - (Time.realtimeSinceStartup - _breakStartedRealtime));
    }

    private void SetState(Experiment2ToHDoubleStaircaseState nextState, string status)
    {
        _state = nextState;
        _latestStatus = status;
        ApplySceneLayout();
        RefreshUi();
    }

    private UndoSnapshot CaptureUndoSnapshotForCurrentTrial()
    {
        var snapshot = new UndoSnapshot
        {
            CurrentConditionIndex = _currentConditionIndex,
            GlobalTrialIndex = _globalTrialIndex,
            LastCompletedTrialIndex = _lastCompletedTrialIndex,
            ActiveTrackStartType = _activeTrack != null ? _activeTrack.StartType.ToString() : string.Empty,
            UndoTargetGlobalTrialIndex = _globalTrialIndex,
            UndoTargetConditionId = _activeCondition != null ? _activeCondition.ConditionId : string.Empty,
            UndoTargetTrackStartType = _activeTrack != null ? _activeTrack.StartType.ToString() : string.Empty,
        };

        for (var i = 0; i < _conditions.Count; i++)
        {
            snapshot.Conditions.Add(_conditions[i].DeepCopy());
        }

        return snapshot;
    }

    private void TryUndoLastConfirmedTrial()
    {
        if (_state != Experiment2ToHDoubleStaircaseState.MainTrialReady &&
            _state != Experiment2ToHDoubleStaircaseState.MainResponse)
        {
            _latestStatus = "Undo is accepted only during Main TrialReady or Response.";
            return;
        }

        if (_lastUndoSnapshot == null)
        {
            _latestStatus = "No confirmed main Trial is available to undo.";
            return;
        }

        var undoSnapshot = _lastUndoSnapshot;
        RestoreUndoSnapshot(undoSnapshot);
        var undoRow = BuildUndoRow(undoSnapshot);
        undoRow.SnapshotPath = ExpectedResumeSnapshotPath();
        AssignCsvRowIdentifier(ref undoRow);
        logger.AppendRow(undoRow);
        AdvanceRowCountersAfterWrite(undoRow);
        _lastUndoSnapshot = null;
        _lastUndoStatus = "Undo applied.";
        _latestStatus = _lastUndoStatus;
        WriteResumeSnapshot(undoRow.SnapshotPath);
        RefreshUi();
    }

    private void RestoreUndoSnapshot(UndoSnapshot snapshot)
    {
        _conditions.Clear();
        for (var i = 0; i < snapshot.Conditions.Count; i++)
        {
            _conditions.Add(snapshot.Conditions[i].DeepCopy());
        }
        ApplyConditionCountToConditions();

        _currentConditionIndex = Mathf.Clamp(snapshot.CurrentConditionIndex, 0, Mathf.Max(0, _conditions.Count - 1));
        _globalTrialIndex = Mathf.Max(1, snapshot.GlobalTrialIndex);
        _lastCompletedTrialIndex = Mathf.Max(0, snapshot.LastCompletedTrialIndex);
        _activeCondition = _conditions.Count > 0 ? _conditions[_currentConditionIndex] : null;
        _activeTrack = FindTrackByStartType(_activeCondition, snapshot.ActiveTrackStartType);
        _selectedResponse = Experiment2ToHResponse.None;
        _selectedResponseKey = string.Empty;
        _responseSelectedTime = string.Empty;
        tempoGuide.Hide();
        autdController?.SetStimulusActive(false);
        ApplyMainCondition();
        SetState(Experiment2ToHDoubleStaircaseState.MainTrialReady, "Undo applied");
    }

    private Experiment2ToHDoubleStaircaseCsvRow BuildUndoRow(UndoSnapshot snapshot)
    {
        return new Experiment2ToHDoubleStaircaseCsvRow
        {
            RowType = "Undo",
            ParticipantId = participantId,
            SessionId = sessionId,
            RandomSeed = _randomSeed,
            GlobalTrialIndex = _globalTrialIndex,
            ConditionOrderIndex = _activeCondition != null ? _activeCondition.ConditionOrderIndex : 0,
            ConditionId = _activeCondition != null ? _activeCondition.ConditionId : string.Empty,
            ConditionProgressText = _activeCondition != null ? _activeCondition.ProgressText : string.Empty,
            StimulusWidthMm = _activeCondition != null ? _activeCondition.StimulusWidthMm : 0.0f,
            AppliedStimulusWidthMm = manager != null ? manager.StimulusWidthMm : (_activeCondition != null ? _activeCondition.StimulusWidthMm : 0.0f),
            ThetaMaxDeg = _activeCondition != null ? _activeCondition.ThetaMaxDeg : 0.0f,
            ThetaMaxRad = _activeCondition != null ? _activeCondition.ThetaMaxRad : 0.0f,
            ConditionSeed = _activeCondition != null ? _activeCondition.ConditionSeed : 0,
            RandomizationCsvPath = _randomizationCsvPath,
            TrackStartType = _activeTrack != null ? _activeTrack.StartType.ToString() : string.Empty,
            TrackDirectionProfile = _activeTrack != null ? _activeTrack.DirectionProfile : string.Empty,
            StepScheduleType = Experiment2ToHDoubleStaircaseDefaults.StepScheduleType,
            DMinMm = _activeCondition != null ? _activeCondition.DMinMm : Experiment2ToHDoubleStaircaseDefaults.DistanceMinMm,
            DMaxMm = _activeCondition != null ? _activeCondition.DMaxMm : Experiment2ToHDoubleStaircaseDefaults.DistanceMaxMm,
            UndoTargetGlobalTrialIndex = snapshot != null ? snapshot.UndoTargetGlobalTrialIndex : 0,
            UndoTargetConditionId = snapshot != null ? snapshot.UndoTargetConditionId : string.Empty,
            UndoTargetTrackStartType = snapshot != null ? snapshot.UndoTargetTrackStartType : string.Empty,
            UndoTargetTrialRowId = snapshot != null ? snapshot.UndoTargetTrialRowId : 0,
            UndoTargetCsvRowIndex = snapshot != null ? snapshot.UndoTargetCsvRowIndex : 0,
            UndoTime = TimestampForCsv(),
            ExperimentProfile = ExperimentProfile,
        };
    }

    private void ResumePreviousSession()
    {
        if (_availableResumeSnapshot == null ||
            string.IsNullOrEmpty(_availableResumeSnapshotPath) ||
            !RestoreFromResumeSnapshot(_availableResumeSnapshot, _availableResumeSnapshotPath))
        {
            _latestStatus = "Resume snapshot is missing or invalid.";
            EnterParticipantRegistration();
            return;
        }

        logger.Open(participantId, sessionId, "resume");
        var resumeRow = BuildResumeRow();
        resumeRow.SnapshotPath = ExpectedResumeSnapshotPath();
        AssignCsvRowIdentifier(ref resumeRow);
        logger.AppendRow(resumeRow);
        AdvanceRowCountersAfterWrite(resumeRow);
        WriteResumeSnapshot(resumeRow.SnapshotPath);
        _latestStatus = "Resumed previous session.";
        RefreshUi();
    }

    private Experiment2ToHDoubleStaircaseCsvRow BuildResumeRow()
    {
        return new Experiment2ToHDoubleStaircaseCsvRow
        {
            RowType = "Resume",
            ParticipantId = participantId,
            SessionId = sessionId,
            RandomSeed = _randomSeed,
            GlobalTrialIndex = _globalTrialIndex,
            ConditionOrderIndex = _activeCondition != null ? _activeCondition.ConditionOrderIndex : 0,
            ConditionId = _activeCondition != null ? _activeCondition.ConditionId : string.Empty,
            ConditionProgressText = _activeCondition != null ? _activeCondition.ProgressText : string.Empty,
            StimulusWidthMm = _activeCondition != null ? _activeCondition.StimulusWidthMm : 0.0f,
            AppliedStimulusWidthMm = manager != null ? manager.StimulusWidthMm : (_activeCondition != null ? _activeCondition.StimulusWidthMm : 0.0f),
            ThetaMaxDeg = _activeCondition != null ? _activeCondition.ThetaMaxDeg : 0.0f,
            ThetaMaxRad = _activeCondition != null ? _activeCondition.ThetaMaxRad : 0.0f,
            ConditionSeed = _activeCondition != null ? _activeCondition.ConditionSeed : 0,
            RandomizationCsvPath = _randomizationCsvPath,
            TrackStartType = _activeTrack != null ? _activeTrack.StartType.ToString() : string.Empty,
            TrackDirectionProfile = _activeTrack != null ? _activeTrack.DirectionProfile : string.Empty,
            StepScheduleType = Experiment2ToHDoubleStaircaseDefaults.StepScheduleType,
            DMinMm = _activeCondition != null ? _activeCondition.DMinMm : Experiment2ToHDoubleStaircaseDefaults.DistanceMinMm,
            DMaxMm = _activeCondition != null ? _activeCondition.DMaxMm : Experiment2ToHDoubleStaircaseDefaults.DistanceMaxMm,
            ResumedFromCsvPath = _resumedFromCsvPath,
            ResumedFromSnapshotPath = _resumedFromSnapshotPath,
            ResumeTime = TimestampForCsv(),
            ExperimentProfile = ExperimentProfile,
        };
    }

    private bool RestoreFromResumeSnapshot(ResumeSnapshotData snapshot, string snapshotPath)
    {
        if (!IsCompatibleResumeSnapshot(snapshot))
        {
            return false;
        }

        participantId = snapshot.participantId;
        sessionId = string.IsNullOrEmpty(snapshot.sessionId) ? "S001" : snapshot.sessionId;
        participantNumber = ParticipantNumberFromId(participantId);
        _randomizationCsvPath = snapshot.randomizationCsvPath;
        _randomSeed = snapshot.randomSeed;
        _globalTrialIndex = Mathf.Max(1, snapshot.globalTrialIndex);
        _lastCompletedTrialIndex = Mathf.Max(0, snapshot.lastCompletedTrialIndex);
        _nextTrialRowId = ResolveNextTrialRowId(snapshot);
        _nextCsvRowIndex = ResolveNextCsvRowIndex(snapshot);
        _lastUndoSnapshot = null;
        _lastUndoStatus = string.Empty;
        _resumedFromCsvPath = snapshot.csvPath;
        _resumedFromSnapshotPath = snapshotPath;
        _mainStarted = true;
        _activePractice = null;
        _currentPracticeIndex = 0;
        _selectedResponse = Experiment2ToHResponse.None;
        _selectedResponseKey = string.Empty;
        _responseSelectedTime = string.Empty;

        _conditions.Clear();
        if (snapshot.conditionOrder != null)
        {
            for (var i = 0; i < snapshot.conditionOrder.Count; i++)
            {
                _conditions.Add(RestoreCondition(snapshot.conditionOrder[i]));
            }
        }

        if (_conditions.Count == 0)
        {
            return false;
        }

        ApplyConditionCountToConditions();

        _currentConditionIndex = FindConditionIndexByOrder(snapshot.currentConditionOrderIndex);
        if (_currentConditionIndex < 0)
        {
            _currentConditionIndex = Mathf.Clamp(snapshot.currentConditionOrderIndex - 1, 0, _conditions.Count - 1);
        }

        _activeCondition = _conditions[_currentConditionIndex];
        _activeTrack = FindTrackByStartType(_activeCondition, snapshot.activeTrackStartType);
        tempoGuide.Hide();
        autdController?.SetStimulusActive(false);

        if (snapshot.isInBreak || snapshot.currentState == Experiment2ToHDoubleStaircaseState.Break.ToString())
        {
            var elapsedBreakSec = Mathf.Max(0.0f, breakDurationSec - Mathf.Max(0.0f, snapshot.breakRemainingSec));
            _breakStartedRealtime = Time.realtimeSinceStartup - elapsedBreakSec;
            SetState(
                Experiment2ToHDoubleStaircaseState.Break,
                string.Format(
                    CultureInfo.InvariantCulture,
                    "Break after Condition {0}",
                    snapshot.currentConditionOrderIndex));
            return true;
        }

        if (snapshot.currentState == Experiment2ToHDoubleStaircaseState.Finished.ToString())
        {
            SetState(Experiment2ToHDoubleStaircaseState.Finished, "Finished");
            return true;
        }

        var canResumeSameTrialReady =
            snapshot.currentState == Experiment2ToHDoubleStaircaseState.MainTrialReady.ToString() &&
            _activeTrack != null &&
            _activeTrack.IsActive;
        if (canResumeSameTrialReady)
        {
            ApplyMainCondition();
            SetState(Experiment2ToHDoubleStaircaseState.MainTrialReady, "Resumed session");
        }
        else
        {
            SelectNextTrackAndEnterReady("Resumed session");
        }

        return true;
    }

    private static int ResolveNextTrialRowId(ResumeSnapshotData snapshot)
    {
        if (snapshot == null)
        {
            return 1;
        }

        if (snapshot.nextTrialRowId > 0)
        {
            return snapshot.nextTrialRowId;
        }

        var nextFromCsv = ReadMaxIntColumnFromCsv(snapshot.csvPath, "trialRowId") + 1;
        var nextFromCompletedTrial = Mathf.Max(1, snapshot.lastCompletedTrialIndex + 1);
        return Mathf.Max(nextFromCsv, nextFromCompletedTrial);
    }

    private static int ResolveNextCsvRowIndex(ResumeSnapshotData snapshot)
    {
        if (snapshot == null)
        {
            return 1;
        }

        if (snapshot.nextCsvRowIndex > 0)
        {
            return snapshot.nextCsvRowIndex;
        }

        var nextFromCsv = ReadMaxIntColumnFromCsv(snapshot.csvPath, "csvRowIndex") + 1;
        var nextFromCompletedTrial = Mathf.Max(1, snapshot.lastCompletedTrialIndex + 1);
        return Mathf.Max(nextFromCsv, nextFromCompletedTrial);
    }

    private static int ReadMaxIntColumnFromCsv(string csvPath, string columnName)
    {
        if (string.IsNullOrEmpty(csvPath) || string.IsNullOrEmpty(columnName) || !File.Exists(csvPath))
        {
            return 0;
        }

        try
        {
            var lines = File.ReadAllLines(csvPath);
            if (lines.Length < 2)
            {
                return 0;
            }

            var header = SplitCsvLine(lines[0]);
            var columnIndex = -1;
            for (var i = 0; i < header.Length; i++)
            {
                if (header[i].Trim() == columnName)
                {
                    columnIndex = i;
                    break;
                }
            }

            if (columnIndex < 0)
            {
                return 0;
            }

            var maxValue = 0;
            for (var i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i]))
                {
                    continue;
                }

                var cells = SplitCsvLine(lines[i]);
                if (columnIndex < cells.Length &&
                    int.TryParse(cells[columnIndex].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) &&
                    value > maxValue)
                {
                    maxValue = value;
                }
            }

            return maxValue;
        }
        catch (Exception)
        {
            return 0;
        }
    }

    private static string[] SplitCsvLine(string line)
    {
        if (string.IsNullOrEmpty(line))
        {
            return new string[0];
        }

        var cells = new List<string>();
        var current = string.Empty;
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current += '"';
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (ch == ',' && !inQuotes)
            {
                cells.Add(current);
                current = string.Empty;
            }
            else
            {
                current += ch;
            }
        }

        cells.Add(current);
        return cells.ToArray();
    }

    private string ExpectedResumeSnapshotPath()
    {
        if (logger == null || string.IsNullOrEmpty(logger.LastLogPath))
        {
            return string.Empty;
        }

        return Path.ChangeExtension(logger.LastLogPath, ".resume.json");
    }

    private void WriteResumeSnapshot(string snapshotPath)
    {
        if (!_mainStarted || logger == null || !logger.IsOpen)
        {
            return;
        }

        if (string.IsNullOrEmpty(snapshotPath))
        {
            snapshotPath = ExpectedResumeSnapshotPath();
        }

        if (string.IsNullOrEmpty(snapshotPath))
        {
            return;
        }

        try
        {
            var directory = Path.GetDirectoryName(snapshotPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var snapshot = BuildResumeSnapshot();
            File.WriteAllText(snapshotPath, JsonUtility.ToJson(snapshot, true), new UTF8Encoding(false));
            _lastResumeSnapshotPath = snapshotPath;
        }
        catch (Exception ex)
        {
            _latestStatus = "Resume snapshot save failed: " + ex.Message;
        }
    }

    private ResumeSnapshotData BuildResumeSnapshot()
    {
        var data = new ResumeSnapshotData
        {
            schemaVersion = ResumeSnapshotSchemaVersion,
            experimentProfile = ExperimentProfile,
            participantId = participantId,
            sessionId = sessionId,
            csvPath = logger != null ? logger.LastLogPath : string.Empty,
            randomizationCsvPath = _randomizationCsvPath,
            randomSeed = _randomSeed,
            currentConditionOrderIndex = _activeCondition != null ? _activeCondition.ConditionOrderIndex : 0,
            currentState = _state.ToString(),
            activeTrackStartType = _activeTrack != null ? _activeTrack.StartType.ToString() : string.Empty,
            globalTrialIndex = _globalTrialIndex,
            lastCompletedTrialIndex = _lastCompletedTrialIndex,
            nextTrialRowId = _nextTrialRowId,
            nextCsvRowIndex = _nextCsvRowIndex,
            isInBreak = _state == Experiment2ToHDoubleStaircaseState.Break,
            breakRemainingSec = BreakRemainingSec(),
            snapshotSavedTime = TimestampForCsv(),
        };

        for (var i = 0; i < _conditions.Count; i++)
        {
            data.conditionOrder.Add(CaptureConditionSnapshot(_conditions[i]));
        }

        return data;
    }

    private ConditionSnapshot CaptureConditionSnapshot(Experiment2ToHDoubleStaircaseCondition condition)
    {
        return new ConditionSnapshot
        {
            canonicalConditionIndex = condition.CanonicalConditionIndex,
            conditionOrderIndex = condition.ConditionOrderIndex,
            conditionCount = condition.ConditionCount,
            conditionId = condition.ConditionId,
            stimulusWidthMm = condition.StimulusWidthMm,
            thetaMaxDeg = condition.ThetaMaxDeg,
            thetaMaxRad = condition.ThetaMaxRad,
            conditionSeed = condition.ConditionSeed,
            dMinMm = condition.DMinMm,
            dMaxMm = condition.DMaxMm,
            lowStartMm = condition.LowStartMm,
            highStartMm = condition.HighStartMm,
            conditionFinished = condition.IsFinished,
            conditionThresholdMm = condition.ConditionThresholdMm,
            lowHighPresentationHistory = condition.LowHighPresentationHistory != null
                ? new List<string>(condition.LowHighPresentationHistory)
                : new List<string>(),
            lowTrack = CaptureTrackSnapshot(condition.LowTrack),
            highTrack = CaptureTrackSnapshot(condition.HighTrack),
        };
    }

    private TrackSnapshot CaptureTrackSnapshot(Experiment2ToHDoubleStaircaseTrack track)
    {
        if (track == null)
        {
            return null;
        }

        return new TrackSnapshot
        {
            trackLabel = track.TrackLabel,
            startType = track.StartType.ToString(),
            directionProfile = track.DirectionProfile,
            currentDistanceMm = track.CurrentDistanceMm,
            previousDirection = track.PreviousDirection.ToString(),
            reversalCount = track.ReversalCount,
            reversalDistancesMm = track.ReversalDistancesMm != null
                ? new List<float>(track.ReversalDistancesMm)
                : new List<float>(),
            trialCount = track.TrackTrialIndex,
            boundaryClampCount = track.BoundaryClampCount,
            trackState = track.TrackState.ToString(),
            finishReason = track.FinishReason.ToString(),
            isFinished = track.IsFinished,
            trackThresholdMm = track.TrackThresholdMm,
            trackThresholdSourceReversals = track.TrackThresholdSourceReversals,
        };
    }

    private Experiment2ToHDoubleStaircaseCondition RestoreCondition(ConditionSnapshot snapshot)
    {
        var condition = new Experiment2ToHDoubleStaircaseCondition(
            snapshot.canonicalConditionIndex,
            snapshot.conditionId,
            snapshot.thetaMaxDeg,
            snapshot.conditionSeed,
            snapshot.stimulusWidthMm,
            snapshot.dMinMm,
            snapshot.dMaxMm,
            snapshot.lowStartMm,
            snapshot.highStartMm)
        {
            ConditionOrderIndex = snapshot.conditionOrderIndex,
            ConditionCount = snapshot.conditionCount > 0 ? snapshot.conditionCount : 4,
            ThetaMaxRad = snapshot.thetaMaxRad,
            LowHighPresentationHistory = snapshot.lowHighPresentationHistory != null
                ? new List<string>(snapshot.lowHighPresentationHistory)
                : new List<string>(),
        };

        condition.LowTrack = RestoreTrack(
            snapshot.lowTrack,
            "Low",
            Experiment2ToHStartType.LowStart,
            "Ascending",
            condition.LowStartMm,
            condition.DMinMm,
            condition.DMaxMm);
        condition.HighTrack = RestoreTrack(
            snapshot.highTrack,
            "High",
            Experiment2ToHStartType.HighStart,
            "Descending",
            condition.HighStartMm,
            condition.DMinMm,
            condition.DMaxMm);
        return condition;
    }

    private Experiment2ToHDoubleStaircaseTrack RestoreTrack(
        TrackSnapshot snapshot,
        string fallbackLabel,
        Experiment2ToHStartType fallbackStartType,
        string fallbackDirectionProfile,
        float fallbackStartDistanceMm,
        float dMinMm,
        float dMaxMm)
    {
        if (snapshot == null)
        {
            return new Experiment2ToHDoubleStaircaseTrack(
                fallbackLabel,
                fallbackStartType,
                fallbackDirectionProfile,
                fallbackStartDistanceMm,
                dMinMm,
                dMaxMm);
        }

        var track = new Experiment2ToHDoubleStaircaseTrack(
            string.IsNullOrEmpty(snapshot.trackLabel) ? fallbackLabel : snapshot.trackLabel,
            ParseStartType(snapshot.startType, fallbackStartType),
            string.IsNullOrEmpty(snapshot.directionProfile) ? fallbackDirectionProfile : snapshot.directionProfile,
            snapshot.currentDistanceMm,
            dMinMm,
            dMaxMm)
        {
            CurrentDistanceMm = Mathf.Clamp(snapshot.currentDistanceMm, dMinMm, dMaxMm),
            PreviousDirection = ParseDirection(snapshot.previousDirection),
            ReversalCount = snapshot.reversalCount,
            ReversalDistancesMm = snapshot.reversalDistancesMm != null
                ? new List<float>(snapshot.reversalDistancesMm)
                : new List<float>(),
            TrackTrialIndex = snapshot.trialCount,
            BoundaryClampCount = snapshot.boundaryClampCount,
            TrackState = ParseTrackState(snapshot.trackState),
            FinishReason = ParseFinishReason(snapshot.finishReason),
            TrackThresholdMm = snapshot.trackThresholdMm,
            TrackThresholdSourceReversals = snapshot.trackThresholdSourceReversals,
        };
        return track;
    }

    private bool TryFindLatestResumeSnapshot(out ResumeSnapshotData snapshot, out string snapshotPath)
    {
        snapshot = null;
        snapshotPath = string.Empty;
        if (logger == null)
        {
            return false;
        }

        var outputDir = logger.OutputDirectoryPath;
        if (!Directory.Exists(outputDir))
        {
            return false;
        }

        var candidates = Directory.GetFiles(outputDir, "*.resume.json", SearchOption.TopDirectoryOnly);
        var latestTicks = long.MinValue;
        for (var i = 0; i < candidates.Length; i++)
        {
            try
            {
                var json = File.ReadAllText(candidates[i]);
                var candidate = JsonUtility.FromJson<ResumeSnapshotData>(json);
                if (!IsCompatibleResumeSnapshot(candidate))
                {
                    continue;
                }

                var ticks = File.GetLastWriteTimeUtc(candidates[i]).Ticks;
                if (ticks > latestTicks)
                {
                    latestTicks = ticks;
                    snapshot = candidate;
                    snapshotPath = candidates[i];
                }
            }
            catch (Exception)
            {
                // Ignore malformed or incompatible snapshots.
            }
        }

        return snapshot != null && !string.IsNullOrEmpty(snapshotPath);
    }

    private bool IsCompatibleResumeSnapshot(ResumeSnapshotData snapshot)
    {
        return snapshot != null &&
            snapshot.schemaVersion == ResumeSnapshotSchemaVersion &&
            snapshot.experimentProfile == ExperimentProfile;
    }

    private string BuildResumeSummary(ResumeSnapshotData snapshot)
    {
        if (snapshot == null)
        {
            return string.Empty;
        }

        var conditionCount = snapshot.conditionOrder != null && snapshot.conditionOrder.Count > 0
            ? snapshot.conditionOrder.Count
            : Mathf.Max(1, _conditions.Count);

        return "Participant: " + snapshot.participantId + "\n"
            + "Session: " + snapshot.sessionId + "\n"
            + "Last completed trial: " + snapshot.lastCompletedTrialIndex.ToString(CultureInfo.InvariantCulture) + "\n"
            + "Condition: " + snapshot.currentConditionOrderIndex.ToString(CultureInfo.InvariantCulture)
            + " / " + conditionCount.ToString(CultureInfo.InvariantCulture) + "\n"
            + "State: " + snapshot.currentState;
    }

    private int FindConditionIndexByOrder(int conditionOrderIndex)
    {
        for (var i = 0; i < _conditions.Count; i++)
        {
            if (_conditions[i].ConditionOrderIndex == conditionOrderIndex)
            {
                return i;
            }
        }

        return -1;
    }

    private static Experiment2ToHDoubleStaircaseTrack FindTrackByStartType(
        Experiment2ToHDoubleStaircaseCondition condition,
        string startType)
    {
        if (condition == null || string.IsNullOrEmpty(startType))
        {
            return null;
        }

        if (startType == Experiment2ToHStartType.LowStart.ToString())
        {
            return condition.LowTrack;
        }

        if (startType == Experiment2ToHStartType.HighStart.ToString())
        {
            return condition.HighTrack;
        }

        return null;
    }

    private static int ParticipantNumberFromId(string id)
    {
        if (!string.IsNullOrEmpty(id) &&
            id.Length >= 2 &&
            id[0] == 'P' &&
            int.TryParse(id.Substring(1), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
        {
            return Mathf.Clamp(number, 1, 40);
        }

        return 1;
    }

    private static Experiment2ToHStartType ParseStartType(string value, Experiment2ToHStartType fallback)
    {
        try
        {
            return string.IsNullOrEmpty(value)
                ? fallback
                : (Experiment2ToHStartType)Enum.Parse(typeof(Experiment2ToHStartType), value);
        }
        catch (Exception)
        {
            return fallback;
        }
    }

    private static Experiment2ToHDirection ParseDirection(string value)
    {
        try
        {
            return string.IsNullOrEmpty(value)
                ? Experiment2ToHDirection.None
                : (Experiment2ToHDirection)Enum.Parse(typeof(Experiment2ToHDirection), value);
        }
        catch (Exception)
        {
            return Experiment2ToHDirection.None;
        }
    }

    private static Experiment2ToHDoubleStaircaseTrackState ParseTrackState(string value)
    {
        try
        {
            return string.IsNullOrEmpty(value)
                ? Experiment2ToHDoubleStaircaseTrackState.Active
                : (Experiment2ToHDoubleStaircaseTrackState)Enum.Parse(typeof(Experiment2ToHDoubleStaircaseTrackState), value);
        }
        catch (Exception)
        {
            return Experiment2ToHDoubleStaircaseTrackState.Active;
        }
    }

    private static Experiment2ToHDoubleStaircaseFinishReason ParseFinishReason(string value)
    {
        try
        {
            return string.IsNullOrEmpty(value)
                ? Experiment2ToHDoubleStaircaseFinishReason.None
                : (Experiment2ToHDoubleStaircaseFinishReason)Enum.Parse(typeof(Experiment2ToHDoubleStaircaseFinishReason), value);
        }
        catch (Exception)
        {
            return Experiment2ToHDoubleStaircaseFinishReason.None;
        }
    }

    private void ApplySceneLayout()
    {
        SuppressLegacyRuntimeOverlays();

        if (sceneLayout == null)
        {
            return;
        }

        var registrationLike =
            _state == Experiment2ToHDoubleStaircaseState.ParticipantRegistration ||
            _state == Experiment2ToHDoubleStaircaseState.ResumeConfirmation;
        var practiceSinglePreviewActive =
            _state == Experiment2ToHDoubleStaircaseState.PracticeTrialReady &&
            _activePractice != null &&
            _activePractice.ShowSingleVisualPreview;

        sceneLayout.SetRegistrationLayoutActive(registrationLike);
        sceneLayout.SetPracticeParticipantLayoutActive(false);
        sceneLayout.SetPracticeParticipantSingleVisualActive(practiceSinglePreviewActive);
        sceneLayout.SetViewMode(Experiment2ToHViewMode.Participant);
    }

    private static bool IsStartKeyDown()
    {
        return Input.GetKeyDown(KeyCode.Keypad0);
    }

    private static bool IsConfirmKeyDown()
    {
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
    }

    private static string TimestampForCsv()
    {
        return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
    }

    private void EnsureReferences()
    {
        if (manager == null) manager = GetComponent<Experiment2ToHManager2C2D>() ?? FindObjectOfType<Experiment2ToHManager2C2D>();
        if (autdController == null) autdController = FindObjectOfType<AUTDController2C2D_Experiment2ToH>();
        if (tempoGuide == null) tempoGuide = GetComponent<Experiment2ToHTempoGuideView>() ?? gameObject.AddComponent<Experiment2ToHTempoGuideView>();
        if (uiController == null) uiController = GetComponent<Experiment2ToHDoubleStaircaseUIController>() ?? gameObject.AddComponent<Experiment2ToHDoubleStaircaseUIController>();
        if (logger == null) logger = GetComponent<Experiment2ToHDoubleStaircaseLogger>() ?? gameObject.AddComponent<Experiment2ToHDoubleStaircaseLogger>();
        logger.ConfigureOutput(runtimeOutputFolder, logFilePrefix);
        if (sceneLayout == null) sceneLayout = GetComponent<Experiment2ToHSceneLayoutController>() ?? FindObjectOfType<Experiment2ToHSceneLayoutController>();
    }

    private void DisableLegacyRuntimeComponents()
    {
        var oldTrialManager = GetComponent<Experiment2ToHTrialManager>();
        if (oldTrialManager != null) oldTrialManager.enabled = false;

        var oldUi = GetComponent<Experiment2ToHUIController>();
        if (oldUi != null) oldUi.enabled = false;

        var oldLogger = GetComponent<Experiment2ToHLogger>();
        if (oldLogger != null) oldLogger.enabled = false;
    }

    private void SuppressLegacyRuntimeOverlays()
    {
        HideRuntimeObject("Experiment2ToHCanvas");
    }

    private static void HideRuntimeObject(string objectName)
    {
        var runtimeObject = GameObject.Find(objectName);
        if (runtimeObject != null)
        {
            runtimeObject.SetActive(false);
        }
    }
}
