using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public sealed class Experiment1CurvatureDoubleStaircaseTrialManager : MonoBehaviour
{
    private const int ResumeSnapshotSchemaVersion = 1;
    private const string ExperimentProfile =
        "Experiment1_260610_CurvatureDoubleStaircase_MovingPressStyle_RandomizationCsv";

    [Header("Session")]
    [SerializeField] private string participantId = "P001";
    [SerializeField] private int participantNumber = 1;
    [SerializeField] private string sessionId = "S001";

    [Header("Flow")]
    [SerializeField] private bool startWithParticipantRegistration = true;
    [SerializeField] private bool enablePracticeFlow = true;
    [SerializeField] private bool showDebugOverlay;
    [SerializeField] private float interTrialDelaySec = 0.25f;
    [SerializeField] private float breakDurationSec = 180.0f;

    [Header("References")]
    [SerializeField] private Experiment1Manager1C2D manager;
    [SerializeField] private AUTDController1C2D_Experiment1 autdController;
    [SerializeField] private Experiment1CurvatureReferenceView referenceView;
    [SerializeField] private Experiment1CurvatureTempoGuideView tempoGuide;
    [SerializeField] private Experiment1CurvatureDoubleStaircaseUIController uiController;
    [SerializeField] private Experiment1CurvatureDoubleStaircaseLogger logger;
    [SerializeField] private Experiment1SceneLayoutController sceneLayout;

    private readonly List<Experiment1CurvatureDoubleStaircaseCondition> _conditions =
        new List<Experiment1CurvatureDoubleStaircaseCondition>(8);
    private PracticeSpec[] _practiceSpecs;
    private PracticeSpec _activePractice;
    private Experiment1CurvatureDoubleStaircaseState _state =
        Experiment1CurvatureDoubleStaircaseState.ParticipantRegistration;
    private Experiment1CurvatureDoubleStaircaseCondition _activeCondition;
    private Experiment1CurvatureDoubleStaircaseTrack _activeTrack;
    private Experiment1CurvatureResponse _selectedResponse = Experiment1CurvatureResponse.None;
    private string _selectedResponseKey = string.Empty;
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
    private bool _mainStarted;
    private UndoSnapshot _lastUndoSnapshot;
    private ResumeSnapshotData _availableResumeSnapshot;

    private sealed class PracticeSpec
    {
        public int Index;
        public float StimulusWidthMm;
        public float ThetaMaxDeg;
        public string ReadyText;
        public string ResponseExtraText;
        public bool ReadyUsesSpace;
        public bool HapticOnDuringReady;
        public bool ReferenceOnDuringReady;
        public bool ShowVirtualFingerPreview;
        public bool ShowTempoDuringResponse;
    }

    private sealed class UndoSnapshot
    {
        public List<Experiment1CurvatureDoubleStaircaseCondition> Conditions =
            new List<Experiment1CurvatureDoubleStaircaseCondition>(8);
        public int CurrentConditionIndex;
        public int GlobalTrialIndex;
        public int LastCompletedTrialIndex;
        public string ActiveTrackStartType;
        public int UndoTargetGlobalTrialIndex;
        public string UndoTargetConditionId;
        public string UndoTargetTrackStartType;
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
        public bool isInBreak;
        public float breakRemainingSec;
        public string snapshotSavedTime;
    }

    [Serializable]
    private sealed class ConditionSnapshot
    {
        public int canonicalConditionIndex;
        public int conditionOrderIndex;
        public string conditionId;
        public float stimulusWidthMm;
        public float thetaMaxDeg;
        public float thetaMaxRad;
        public int conditionSeed;
        public bool conditionFinished;
        public float conditionPSEKappa;
        public float conditionPSERDisplayMm;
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
        public float currentKappa;
        public string previousDirection;
        public int reversalCount;
        public List<float> reversalKappas = new List<float>();
        public List<float> reversalRDisplayMm = new List<float>();
        public int trialCount;
        public string trackState;
        public string finishReason;
        public bool isFinished;
        public float trackPSEKappa;
        public float trackPSERDisplayMm;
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
        participantNumber = Mathf.Clamp(participantNumber, 1, 999);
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
                uiController.SetRegistrationError(Experiment1CurvatureDoubleStaircaseRandomization.MissingOrInvalidMessage);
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

        if (_state != Experiment1CurvatureDoubleStaircaseState.Finished &&
            _state != Experiment1CurvatureDoubleStaircaseState.Aborted &&
            Input.GetKeyDown(KeyCode.Escape))
        {
            AbortExperiment("Esc pressed");
            return;
        }

        switch (_state)
        {
            case Experiment1CurvatureDoubleStaircaseState.ResumeConfirmation:
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    ResumePreviousSession();
                }
                else if (Input.GetKeyDown(KeyCode.N))
                {
                    StartNewSessionFromResumePrompt();
                }
                break;
            case Experiment1CurvatureDoubleStaircaseState.ParticipantRegistration:
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    ConfirmRegistration();
                }
                break;
            case Experiment1CurvatureDoubleStaircaseState.PracticeTrialReady:
                if (PracticeReadyStartKeyDown())
                {
                    StartPracticeResponse();
                }
                break;
            case Experiment1CurvatureDoubleStaircaseState.PracticeResponse:
                HandleResponseSelectionInput();
                if (IsConfirmKeyDown())
                {
                    ConfirmPracticeResponse();
                }
                break;
            case Experiment1CurvatureDoubleStaircaseState.MainTrialReady:
                if (Input.GetKeyDown(KeyCode.U))
                {
                    TryUndoLastConfirmedTrial();
                }
                else if (IsStartKeyDown())
                {
                    StartMainResponse();
                }
                break;
            case Experiment1CurvatureDoubleStaircaseState.MainResponse:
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
            case Experiment1CurvatureDoubleStaircaseState.InterTrial:
                if (Time.realtimeSinceStartup >= _interTrialUntilRealtime)
                {
                    SelectNextTrackAndEnterReady("Next trial ready");
                }
                break;
            case Experiment1CurvatureDoubleStaircaseState.Break:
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
        _currentPracticeIndex = 0;
        _currentConditionIndex = 0;
        _activePractice = null;
        _activeCondition = null;
        _activeTrack = null;
        _conditions.Clear();
        _selectedResponse = Experiment1CurvatureResponse.None;
        _selectedResponseKey = string.Empty;
        _lastUndoSnapshot = null;
        _lastUndoStatus = string.Empty;
        _lastResumeSnapshotPath = string.Empty;
        _resumedFromCsvPath = string.Empty;
        _resumedFromSnapshotPath = string.Empty;
        referenceView.Hide();
        tempoGuide.Hide();
        autdController?.SetStimulusActive(false);
        SetState(Experiment1CurvatureDoubleStaircaseState.ParticipantRegistration, "Participant registration");
    }

    private void EnterResumeConfirmation()
    {
        _resumeSummaryText = BuildResumeSummary(_availableResumeSnapshot);
        referenceView.Hide();
        tempoGuide.Hide();
        autdController?.SetStimulusActive(false);
        SetState(Experiment1CurvatureDoubleStaircaseState.ResumeConfirmation, "Resume previous session");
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
            uiController.SetRegistrationError(Experiment1CurvatureDoubleStaircaseRandomization.MissingOrInvalidMessage);
            SetState(
                Experiment1CurvatureDoubleStaircaseState.ParticipantRegistration,
                Experiment1CurvatureDoubleStaircaseRandomization.MissingOrInvalidMessage);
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
        _randomSeed = 0;
        _randomizationCsvPath = Experiment1CurvatureDoubleStaircaseRandomization.FullCsvPath;

        if (!Experiment1CurvatureDoubleStaircaseRandomization.TryLoadForParticipant(
            participantNumber,
            out var randomizationRows,
            out var error))
        {
            _latestStatus = string.IsNullOrEmpty(error)
                ? Experiment1CurvatureDoubleStaircaseRandomization.MissingOrInvalidMessage
                : error;
            return false;
        }

        for (var i = 0; i < randomizationRows.Count; i++)
        {
            var row = randomizationRows[i];
            var condition = new Experiment1CurvatureDoubleStaircaseCondition(
                Experiment1CurvatureDoubleStaircaseRandomization.CanonicalConditionIndexFor(
                    row.StimulusWidthMm,
                    row.ThetaMaxDeg),
                row.StimulusWidthMm,
                row.ThetaMaxDeg,
                row.ConditionSeed)
            {
                ConditionOrderIndex = row.ConditionOrderIndex,
                ConditionId = row.ConditionId,
                ThetaMaxRad = row.ThetaMaxRad,
            };
            _conditions.Add(condition);
        }

        _currentConditionIndex = 0;
        _globalTrialIndex = 1;
        _lastCompletedTrialIndex = 0;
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
        return _conditions.Count == 8;
    }

    private void CreatePracticeSpecs()
    {
        _practiceSpecs = new[]
        {
            new PracticeSpec
            {
                Index = 1,
                StimulusWidthMm = 30.0f,
                ThetaMaxDeg = 85.0f,
                ReadyUsesSpace = true,
                HapticOnDuringReady = true,
                ReferenceOnDuringReady = false,
                ShowVirtualFingerPreview = true,
                ShowTempoDuringResponse = false,
                ReadyText = "In this practice, you will feel the curvature of a convex surface.\n"
                    + "Place your finger where the string touches your fingertip.\n"
                    + "Move your finger left and right and check whether the haptic surface feels like the visual surface.\n"
                    + "Focus on the curvature.",
                ResponseExtraText = "Compare the screen curve with the haptic convex surface.",
            },
            new PracticeSpec
            {
                Index = 2,
                StimulusWidthMm = 30.0f,
                ThetaMaxDeg = 45.0f,
                ReadyUsesSpace = false,
                HapticOnDuringReady = false,
                ReferenceOnDuringReady = false,
                ShowVirtualFingerPreview = false,
                ShowTempoDuringResponse = true,
                ReadyText = "From this point on, there is no preview before the response screen.\n"
                    + "Use the guide on the response screen while moving your finger.",
                ResponseExtraText = "Move your finger left and right while following the guide.\n"
                    + "After 1 to 3 round trips, judge the curvature and compare it with the screen curve.",
            },
            new PracticeSpec
            {
                Index = 3,
                StimulusWidthMm = 10.0f,
                ThetaMaxDeg = 85.0f,
                ReadyUsesSpace = false,
                HapticOnDuringReady = false,
                ReferenceOnDuringReady = false,
                ShowVirtualFingerPreview = false,
                ShowTempoDuringResponse = true,
                ReadyText = "This is the final practice trial.\n"
                    + "The haptic width is shorter in this practice.",
                ResponseExtraText = "Use the bar above the screen curve as a width reference.\n"
                    + "After 1 to 3 round trips, judge the curvature and compare it with the screen curve.",
            },
        };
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
        _selectedResponse = Experiment1CurvatureResponse.None;
        _selectedResponseKey = string.Empty;
        ApplyPracticeCondition(_activePractice);

        if (_activePractice.ReferenceOnDuringReady)
        {
            referenceView.Show(
                Experiment1CurvatureDoubleStaircaseDefaults.PracticeKappa,
                Experiment1CurvatureDoubleStaircaseDefaults.ScaleBarMmForWidth(_activePractice.StimulusWidthMm));
        }
        else
        {
            referenceView.Hide();
        }

        tempoGuide.Hide();
        autdController?.SetStimulusActive(_activePractice.HapticOnDuringReady);
        SetState(
            Experiment1CurvatureDoubleStaircaseState.PracticeTrialReady,
            string.Format(CultureInfo.InvariantCulture, "Practice {0} ready", _activePractice.Index));
    }

    private void StartPracticeResponse()
    {
        if (_activePractice == null)
        {
            return;
        }

        ApplyPracticeCondition(_activePractice);
        _selectedResponse = Experiment1CurvatureResponse.None;
        _selectedResponseKey = string.Empty;
        referenceView.Show(
            Experiment1CurvatureDoubleStaircaseDefaults.PracticeKappa,
            Experiment1CurvatureDoubleStaircaseDefaults.ScaleBarMmForWidth(_activePractice.StimulusWidthMm));

        if (_activePractice.ShowTempoDuringResponse)
        {
            tempoGuide.ShowForStimulusWidth(_activePractice.StimulusWidthMm);
        }
        else
        {
            tempoGuide.Hide();
        }

        autdController?.SetStimulusActive(true);
        SetState(
            Experiment1CurvatureDoubleStaircaseState.PracticeResponse,
            string.Format(CultureInfo.InvariantCulture, "Practice {0} response", _activePractice.Index));
    }

    private void ConfirmPracticeResponse()
    {
        if (_selectedResponse == Experiment1CurvatureResponse.None)
        {
            _latestStatus = "Select C or F before confirming.";
            RefreshUi();
            return;
        }

        autdController?.SetStimulusActive(false);
        referenceView.Hide();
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
        _selectedResponse = Experiment1CurvatureResponse.None;
        _selectedResponseKey = string.Empty;
        referenceView.Hide();
        tempoGuide.Hide();
        autdController?.SetStimulusActive(false);
        SetState(Experiment1CurvatureDoubleStaircaseState.MainTrialReady, status);
    }

    private Experiment1CurvatureDoubleStaircaseTrack SelectTrackForCondition(
        Experiment1CurvatureDoubleStaircaseCondition condition,
        List<Experiment1CurvatureDoubleStaircaseTrack> activeTracks)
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

        var preferredStartType = choice == 0 ? Experiment1StartType.LowStart : Experiment1StartType.HighStart;
        var preferredTrack = FindTrackByStartType(condition, preferredStartType.ToString());
        if (preferredTrack != null && preferredTrack.IsActive)
        {
            return preferredTrack;
        }

        return preferredStartType == Experiment1StartType.LowStart ? condition.HighTrack : condition.LowTrack;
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
        _selectedResponse = Experiment1CurvatureResponse.None;
        _selectedResponseKey = string.Empty;
        _trialStartRealtime = Time.realtimeSinceStartup;
        _trialStartTime = TimestampForCsv();
        referenceView.Show(
            _activeTrack.CurrentKappa,
            Experiment1CurvatureDoubleStaircaseDefaults.ScaleBarMmForWidth(_activeCondition.StimulusWidthMm));
        tempoGuide.ShowForStimulusWidth(_activeCondition.StimulusWidthMm);
        autdController?.SetStimulusActive(true);
        SetState(Experiment1CurvatureDoubleStaircaseState.MainResponse, "Response");
    }

    private void ConfirmMainResponse()
    {
        if (_activeCondition == null || _activeTrack == null)
        {
            return;
        }

        if (_selectedResponse == Experiment1CurvatureResponse.None)
        {
            _latestStatus = "Select C or F before confirming.";
            RefreshUi();
            return;
        }

        var undoSnapshot = CaptureUndoSnapshotForCurrentTrial();
        var trialEndTime = TimestampForCsv();
        var responseTimeSec = Math.Max(0.0, Time.realtimeSinceStartup - _trialStartRealtime);
        var result = _activeTrack.ApplyResponse(_selectedResponse);
        var row = BuildTrialRow(result, trialEndTime, responseTimeSec);
        row.SnapshotPath = ExpectedResumeSnapshotPath();
        logger.AppendTrial(row);
        _latestStatus = string.Format(
            CultureInfo.InvariantCulture,
            "Saved trial {0}: {1} {2}, reversals={3}",
            _globalTrialIndex,
            _activeTrack.StartType,
            Experiment1CurvatureDoubleStaircaseTrack.ResponseCode(_selectedResponse),
            result.ReversalCount);

        _lastCompletedTrialIndex = _globalTrialIndex;
        _lastUndoSnapshot = undoSnapshot;
        _globalTrialIndex++;
        _selectedResponse = Experiment1CurvatureResponse.None;
        _selectedResponseKey = string.Empty;
        autdController?.SetStimulusActive(false);
        referenceView.Hide();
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
        SetState(Experiment1CurvatureDoubleStaircaseState.InterTrial, "Inter trial");
    }

    private void CompleteConditionOrFinish()
    {
        var completedConditions = _currentConditionIndex + 1;
        if (completedConditions >= _conditions.Count)
        {
            FinishExperiment();
            return;
        }

        if (completedConditions == 2 || completedConditions == 4 || completedConditions == 6)
        {
            EnterBreak(completedConditions);
            return;
        }

        _currentConditionIndex++;
        SelectNextTrackAndEnterReady("Next condition ready");
    }

    private void EnterBreak(int completedConditions)
    {
        referenceView.Hide();
        tempoGuide.Hide();
        autdController?.SetStimulusActive(false);
        _breakStartedRealtime = Time.realtimeSinceStartup;
        SetState(
            Experiment1CurvatureDoubleStaircaseState.Break,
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
        referenceView.Hide();
        tempoGuide.Hide();
        autdController?.SetStimulusActive(false);
        SetState(Experiment1CurvatureDoubleStaircaseState.Finished, "Finished");
        WriteResumeSnapshot(ExpectedResumeSnapshotPath());
        logger.Close();
    }

    private void AbortExperiment(string reason)
    {
        if (_activeTrack != null && _state == Experiment1CurvatureDoubleStaircaseState.MainResponse)
        {
            _activeTrack.Abort();
        }

        referenceView.Hide();
        tempoGuide.Hide();
        autdController?.SetStimulusActive(false);
        logger.Close();
        SetState(Experiment1CurvatureDoubleStaircaseState.Aborted, "Aborted: " + reason);
    }

    private Experiment1CurvatureDoubleStaircaseCsvRow BuildTrialRow(
        Experiment1CurvatureStaircaseApplyResult result,
        string trialEndTime,
        double responseTimeSec)
    {
        var condition = _activeCondition;
        var track = _activeTrack;
        return new Experiment1CurvatureDoubleStaircaseCsvRow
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
            ThetaMaxDeg = condition != null ? condition.ThetaMaxDeg : 0.0f,
            ThetaMaxRad = condition != null ? condition.ThetaMaxRad : 0.0f,
            TrackStartType = track != null ? track.StartType.ToString() : string.Empty,
            TrackDirectionProfile = track != null ? track.DirectionProfile : string.Empty,
            TrackTrialIndex = result.TrackTrialIndex,
            KappaBeforeResponse = result.KappaBeforeResponse,
            RDisplayBeforeResponseMm = result.RDisplayBeforeResponseMm,
            StepKappa = result.StepKappa,
            StepKappaUsed = result.StepKappaUsed,
            ResponseCode = Experiment1CurvatureDoubleStaircaseTrack.ResponseCode(_selectedResponse),
            ResponseKey = _selectedResponseKey,
            ResponseLabel = Experiment1CurvatureDoubleStaircaseTrack.ResponseLabel(_selectedResponse),
            DirectionBeforeResponse = result.DirectionBeforeResponse.ToString(),
            DirectionAfterResponse = result.DirectionAfterResponse.ToString(),
            IsReversal = result.IsReversal,
            ReversalCount = result.ReversalCount,
            ReversalCountBeforeResponse = result.ReversalCountBeforeResponse,
            ReversalCountAfterResponse = result.ReversalCountAfterResponse,
            ReversalKappasSoFar = result.ReversalKappasSoFar,
            ReversalRDisplayMmSoFar = result.ReversalRDisplayMmSoFar,
            KappaAfterResponse = result.KappaAfterResponse,
            RDisplayAfterResponseMm = result.RDisplayAfterResponseMm,
            TrackState = result.TrackState.ToString(),
            FinishReason = result.FinishReason.ToString(),
            TrackPSEKappa = result.TrackPSEKappa,
            TrackPSERDisplayMm = result.TrackPSERDisplayMm,
            ConditionPSEKappa = condition != null ? condition.ConditionPSEKappa : float.NaN,
            ConditionPSERDisplayMm = condition != null ? condition.ConditionPSERDisplayMm : float.NaN,
            TrialStartTime = _trialStartTime,
            TrialEndTime = trialEndTime,
            ResponseTimeSec = responseTimeSec,
            ActualLoopRate = autdController != null ? autdController.ActualLoopRate : 0.0f,
            ActualEnqueueRate = autdController != null ? autdController.ActualEnqueueRate : 0.0f,
            EffectiveLmFrequencyHz = autdController != null ? autdController.EffectiveLmFrequencyHz : 0.0f,
            QueuedFocusSends = autdController != null ? autdController.QueuedFocusSends : 0,
            FaultedFocusSends = autdController != null ? autdController.FaultedFocusSends : 0,
            RandomizationCsvPath = _randomizationCsvPath,
            ConditionSeed = condition != null ? condition.ConditionSeed : 0,
        };
    }

    private void HandleResponseSelectionInput()
    {
        if (Input.GetKeyDown(KeyCode.Keypad7) || Input.GetKeyDown(KeyCode.C))
        {
            _selectedResponse = Experiment1CurvatureResponse.FeltMoreCurvedThanScreen;
            _selectedResponseKey = Input.GetKeyDown(KeyCode.C) ? "C" : "Keypad7";
            _latestStatus = "Selected C";
        }
        else if (Input.GetKeyDown(KeyCode.Keypad4) || Input.GetKeyDown(KeyCode.F))
        {
            _selectedResponse = Experiment1CurvatureResponse.FeltFlatterThanScreen;
            _selectedResponseKey = Input.GetKeyDown(KeyCode.F) ? "F" : "Keypad4";
            _latestStatus = "Selected F";
        }
    }

    private void ApplyPracticeCondition(PracticeSpec practice)
    {
        if (practice == null || manager == null)
        {
            return;
        }

        manager.ApplyCondition(
            new Experiment1Condition(
                -200 - practice.Index,
                Experiment1Method.Position,
                practice.StimulusWidthMm,
                practice.ThetaMaxDeg * Mathf.Deg2Rad,
                Experiment1StartType.HighStart));
    }

    private void ApplyMainCondition()
    {
        if (_activeCondition == null || _activeTrack == null || manager == null)
        {
            return;
        }

        manager.ApplyCondition(_activeCondition.ToHapticCondition(_activeTrack.StartType));
    }

    private string BuildInstructionText()
    {
        switch (_state)
        {
            case Experiment1CurvatureDoubleStaircaseState.ResumeConfirmation:
                return _resumeSummaryText;
            case Experiment1CurvatureDoubleStaircaseState.PracticeTrialReady:
                return _activePractice != null ? _activePractice.ReadyText : string.Empty;
            case Experiment1CurvatureDoubleStaircaseState.PracticeResponse:
                return _activePractice != null ? _activePractice.ResponseExtraText : string.Empty;
            case Experiment1CurvatureDoubleStaircaseState.MainTrialReady:
                return _lastUndoStatus;
            case Experiment1CurvatureDoubleStaircaseState.MainResponse:
                return "After 1 to 3 round trips, make your judgment.";
            case Experiment1CurvatureDoubleStaircaseState.InterTrial:
                return "Next trial is preparing.";
            case Experiment1CurvatureDoubleStaircaseState.Aborted:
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
            _activePractice != null && _activePractice.ShowVirtualFingerPreview &&
                _state == Experiment1CurvatureDoubleStaircaseState.PracticeTrialReady,
            showDebugOverlay);
    }

    private string SelectedResponseText()
    {
        if (_selectedResponse == Experiment1CurvatureResponse.None)
        {
            return string.Empty;
        }

        return Experiment1CurvatureDoubleStaircaseTrack.ResponseCode(_selectedResponse);
    }

    private string BuildDebugText()
    {
        var builder = new StringBuilder(1024);
        builder.AppendLine("CurvatureDoubleStaircase Phase 2");
        builder.AppendLine("state: " + _state);
        builder.AppendLine("participantId: " + participantId);
        builder.AppendLine("sessionId: " + sessionId);
        builder.AppendLine("randomSeed: " + _randomSeed.ToString(CultureInfo.InvariantCulture));
        builder.AppendLine("randomizationCsv: " + (string.IsNullOrEmpty(_randomizationCsvPath) ? "(not loaded)" : _randomizationCsvPath));
        builder.AppendLine("globalTrialIndex: " + _globalTrialIndex.ToString(CultureInfo.InvariantCulture));
        builder.AppendLine("lastCompletedTrialIndex: " + _lastCompletedTrialIndex.ToString(CultureInfo.InvariantCulture));
        if (IsPracticeState(_state) && _activePractice != null)
        {
            builder.AppendLine("condition: Practice " + _activePractice.Index.ToString(CultureInfo.InvariantCulture));
            builder.AppendLine(string.Format(CultureInfo.InvariantCulture, "W={0:F1} theta={1:F1}", _activePractice.StimulusWidthMm, _activePractice.ThetaMaxDeg));
        }
        else if (_activeCondition != null)
        {
            builder.AppendLine("condition: " + _activeCondition.ProgressText + " " + _activeCondition.ConditionId);
            builder.AppendLine(string.Format(CultureInfo.InvariantCulture, "W={0:F1} theta={1:F1}", _activeCondition.StimulusWidthMm, _activeCondition.ThetaMaxDeg));
            builder.AppendLine("conditionSeed: " + _activeCondition.ConditionSeed.ToString(CultureInfo.InvariantCulture));
            builder.AppendLine("lowHighHistory: " + _activeCondition.LowHighPresentationHistoryText());
        }
        AppendAppliedHapticDebug(builder);
        AppendVisualDebug(builder);
        if (_activeTrack != null)
        {
            builder.AppendLine("track: " + _activeTrack.StartType + " " + _activeTrack.DirectionProfile);
            builder.AppendLine(string.Format(CultureInfo.InvariantCulture, "kappa={0:G9} R={1:G9}", _activeTrack.CurrentKappa, _activeTrack.CurrentRDisplayMm));
            builder.AppendLine("reversals: " + _activeTrack.ReversalCount.ToString(CultureInfo.InvariantCulture));
            builder.AppendLine("trackState: " + _activeTrack.TrackState);
        }
        builder.AppendLine("selected: " + (string.IsNullOrEmpty(SelectedResponseText()) ? "-" : SelectedResponseText()));
        if (!string.IsNullOrEmpty(_lastUndoStatus))
        {
            builder.AppendLine("undo: " + _lastUndoStatus);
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

        var appliedCondition = manager.CurrentCondition;
        if (appliedCondition != null)
        {
            builder.AppendLine(string.Format(
                CultureInfo.InvariantCulture,
                "appliedHaptic: W={0:F1} theta={1:F1} start={2}",
                appliedCondition.StimulusWidthMm,
                appliedCondition.ThetaMaxDeg,
                appliedCondition.StartType));
            return;
        }

        builder.AppendLine(string.Format(
            CultureInfo.InvariantCulture,
            "appliedHaptic: W={0:F1} theta={1:F1}",
            manager.StimulusWidth * 1000.0f,
            manager.ThetaMaxDeg));
    }

    private void AppendVisualDebug(StringBuilder builder)
    {
        if (builder == null)
        {
            return;
        }

        if (referenceView != null && referenceView.Visible)
        {
            builder.AppendLine(referenceView.DebugSummary);
        }

        if (tempoGuide != null && tempoGuide.Visible)
        {
            builder.AppendLine(tempoGuide.DebugSummary);
        }
    }

    private static bool IsPracticeState(Experiment1CurvatureDoubleStaircaseState state)
    {
        return state == Experiment1CurvatureDoubleStaircaseState.PracticeTrialReady ||
            state == Experiment1CurvatureDoubleStaircaseState.PracticeResponse;
    }

    private float BreakRemainingSec()
    {
        if (_state != Experiment1CurvatureDoubleStaircaseState.Break)
        {
            return 0.0f;
        }

        return Mathf.Max(0.0f, breakDurationSec - (Time.realtimeSinceStartup - _breakStartedRealtime));
    }

    private void SetState(Experiment1CurvatureDoubleStaircaseState nextState, string status)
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
        if (_state != Experiment1CurvatureDoubleStaircaseState.MainTrialReady &&
            _state != Experiment1CurvatureDoubleStaircaseState.MainResponse)
        {
            _latestStatus = "Undo is accepted only during Main TrialReady or Response.";
            return;
        }

        if (_lastUndoSnapshot == null)
        {
            _latestStatus = "No confirmed main Trial is available to undo.";
            return;
        }

        RestoreUndoSnapshot(_lastUndoSnapshot);
        var undoRow = BuildUndoRow(_lastUndoSnapshot);
        undoRow.SnapshotPath = ExpectedResumeSnapshotPath();
        logger.AppendRow(undoRow);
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

        _currentConditionIndex = Mathf.Clamp(snapshot.CurrentConditionIndex, 0, Mathf.Max(0, _conditions.Count - 1));
        _globalTrialIndex = Mathf.Max(1, snapshot.GlobalTrialIndex);
        _lastCompletedTrialIndex = Mathf.Max(0, snapshot.LastCompletedTrialIndex);
        _activeCondition = _conditions.Count > 0 ? _conditions[_currentConditionIndex] : null;
        _activeTrack = FindTrackByStartType(_activeCondition, snapshot.ActiveTrackStartType);
        _selectedResponse = Experiment1CurvatureResponse.None;
        _selectedResponseKey = string.Empty;
        referenceView.Hide();
        tempoGuide.Hide();
        autdController?.SetStimulusActive(false);
        ApplyMainCondition();
        SetState(Experiment1CurvatureDoubleStaircaseState.MainTrialReady, "Undo applied.");
    }

    private Experiment1CurvatureDoubleStaircaseCsvRow BuildUndoRow(UndoSnapshot snapshot)
    {
        return new Experiment1CurvatureDoubleStaircaseCsvRow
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
            ThetaMaxDeg = _activeCondition != null ? _activeCondition.ThetaMaxDeg : 0.0f,
            ThetaMaxRad = _activeCondition != null ? _activeCondition.ThetaMaxRad : 0.0f,
            TrackStartType = _activeTrack != null ? _activeTrack.StartType.ToString() : string.Empty,
            TrackDirectionProfile = _activeTrack != null ? _activeTrack.DirectionProfile : string.Empty,
            RandomizationCsvPath = _randomizationCsvPath,
            ConditionSeed = _activeCondition != null ? _activeCondition.ConditionSeed : 0,
            UndoTargetGlobalTrialIndex = snapshot != null ? snapshot.UndoTargetGlobalTrialIndex : 0,
            UndoTargetConditionId = snapshot != null ? snapshot.UndoTargetConditionId : string.Empty,
            UndoTargetTrackStartType = snapshot != null ? snapshot.UndoTargetTrackStartType : string.Empty,
            UndoTime = TimestampForCsv(),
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
        logger.AppendRow(resumeRow);
        WriteResumeSnapshot(resumeRow.SnapshotPath);
        _latestStatus = "Resumed previous session.";
        RefreshUi();
    }

    private Experiment1CurvatureDoubleStaircaseCsvRow BuildResumeRow()
    {
        return new Experiment1CurvatureDoubleStaircaseCsvRow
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
            ThetaMaxDeg = _activeCondition != null ? _activeCondition.ThetaMaxDeg : 0.0f,
            ThetaMaxRad = _activeCondition != null ? _activeCondition.ThetaMaxRad : 0.0f,
            TrackStartType = _activeTrack != null ? _activeTrack.StartType.ToString() : string.Empty,
            TrackDirectionProfile = _activeTrack != null ? _activeTrack.DirectionProfile : string.Empty,
            RandomizationCsvPath = _randomizationCsvPath,
            ConditionSeed = _activeCondition != null ? _activeCondition.ConditionSeed : 0,
            ResumedFromCsvPath = _resumedFromCsvPath,
            ResumedFromSnapshotPath = _resumedFromSnapshotPath,
            ResumeTime = TimestampForCsv(),
        };
    }

    private bool RestoreFromResumeSnapshot(ResumeSnapshotData snapshot, string snapshotPath)
    {
        if (!IsCompatibleResumeSnapshot(snapshot))
        {
            return false;
        }

        participantId = snapshot.participantId;
        sessionId = snapshot.sessionId;
        participantNumber = ParticipantNumberFromId(participantId);
        _randomizationCsvPath = snapshot.randomizationCsvPath;
        _randomSeed = snapshot.randomSeed;
        _globalTrialIndex = Mathf.Max(1, snapshot.globalTrialIndex);
        _lastCompletedTrialIndex = Mathf.Max(0, snapshot.lastCompletedTrialIndex);
        _lastUndoSnapshot = null;
        _lastUndoStatus = string.Empty;
        _resumedFromCsvPath = snapshot.csvPath;
        _resumedFromSnapshotPath = snapshotPath;
        _mainStarted = true;
        _activePractice = null;
        _currentPracticeIndex = 0;
        _selectedResponse = Experiment1CurvatureResponse.None;
        _selectedResponseKey = string.Empty;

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

        _currentConditionIndex = FindConditionIndexByOrder(snapshot.currentConditionOrderIndex);
        if (_currentConditionIndex < 0)
        {
            _currentConditionIndex = Mathf.Clamp(snapshot.currentConditionOrderIndex - 1, 0, _conditions.Count - 1);
        }

        _activeCondition = _conditions[_currentConditionIndex];
        _activeTrack = FindTrackByStartType(_activeCondition, snapshot.activeTrackStartType);
        referenceView.Hide();
        tempoGuide.Hide();
        autdController?.SetStimulusActive(false);

        if (snapshot.isInBreak || snapshot.currentState == Experiment1CurvatureDoubleStaircaseState.Break.ToString())
        {
            var elapsedBreakSec = Mathf.Max(0.0f, breakDurationSec - Mathf.Max(0.0f, snapshot.breakRemainingSec));
            _breakStartedRealtime = Time.realtimeSinceStartup - elapsedBreakSec;
            SetState(
                Experiment1CurvatureDoubleStaircaseState.Break,
                string.Format(
                    CultureInfo.InvariantCulture,
                    "Break after Condition {0}",
                    snapshot.currentConditionOrderIndex));
            return true;
        }

        if (snapshot.currentState == Experiment1CurvatureDoubleStaircaseState.Finished.ToString())
        {
            SetState(Experiment1CurvatureDoubleStaircaseState.Finished, "Finished");
            return true;
        }

        var canResumeSameTrialReady =
            snapshot.currentState == Experiment1CurvatureDoubleStaircaseState.MainTrialReady.ToString() &&
            _activeTrack != null &&
            _activeTrack.IsActive;
        if (canResumeSameTrialReady)
        {
            ApplyMainCondition();
            SetState(Experiment1CurvatureDoubleStaircaseState.MainTrialReady, "Resumed session");
        }
        else
        {
            SelectNextTrackAndEnterReady("Resumed session");
        }

        return true;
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
            isInBreak = _state == Experiment1CurvatureDoubleStaircaseState.Break,
            breakRemainingSec = BreakRemainingSec(),
            snapshotSavedTime = TimestampForCsv(),
        };

        for (var i = 0; i < _conditions.Count; i++)
        {
            data.conditionOrder.Add(CaptureConditionSnapshot(_conditions[i]));
        }

        return data;
    }

    private ConditionSnapshot CaptureConditionSnapshot(Experiment1CurvatureDoubleStaircaseCondition condition)
    {
        return new ConditionSnapshot
        {
            canonicalConditionIndex = condition.CanonicalConditionIndex,
            conditionOrderIndex = condition.ConditionOrderIndex,
            conditionId = condition.ConditionId,
            stimulusWidthMm = condition.StimulusWidthMm,
            thetaMaxDeg = condition.ThetaMaxDeg,
            thetaMaxRad = condition.ThetaMaxRad,
            conditionSeed = condition.ConditionSeed,
            conditionFinished = condition.IsFinished,
            conditionPSEKappa = condition.ConditionPSEKappa,
            conditionPSERDisplayMm = condition.ConditionPSERDisplayMm,
            lowHighPresentationHistory = condition.LowHighPresentationHistory != null
                ? new List<string>(condition.LowHighPresentationHistory)
                : new List<string>(),
            lowTrack = CaptureTrackSnapshot(condition.LowTrack),
            highTrack = CaptureTrackSnapshot(condition.HighTrack),
        };
    }

    private TrackSnapshot CaptureTrackSnapshot(Experiment1CurvatureDoubleStaircaseTrack track)
    {
        if (track == null)
        {
            return null;
        }

        var snapshot = new TrackSnapshot
        {
            trackLabel = track.TrackLabel,
            startType = track.StartType.ToString(),
            directionProfile = track.DirectionProfile,
            currentKappa = track.CurrentKappa,
            previousDirection = track.PreviousDirection.ToString(),
            reversalCount = track.ReversalCount,
            reversalKappas = track.ReversalKappas != null ? new List<float>(track.ReversalKappas) : new List<float>(),
            trialCount = track.TrackTrialIndex,
            trackState = track.TrackState.ToString(),
            finishReason = track.FinishReason.ToString(),
            isFinished = track.IsFinished,
            trackPSEKappa = track.TrackPSEKappa,
            trackPSERDisplayMm = track.TrackPSERDisplayMm,
        };

        if (track.ReversalKappas != null)
        {
            for (var i = 0; i < track.ReversalKappas.Count; i++)
            {
                snapshot.reversalRDisplayMm.Add(
                    Experiment1CurvatureDoubleStaircaseCondition.KappaToRadiusMm(track.ReversalKappas[i]));
            }
        }

        return snapshot;
    }

    private Experiment1CurvatureDoubleStaircaseCondition RestoreCondition(ConditionSnapshot snapshot)
    {
        var condition = new Experiment1CurvatureDoubleStaircaseCondition(
            snapshot.canonicalConditionIndex,
            snapshot.stimulusWidthMm,
            snapshot.thetaMaxDeg,
            snapshot.conditionSeed)
        {
            ConditionId = snapshot.conditionId,
            ConditionOrderIndex = snapshot.conditionOrderIndex,
            ThetaMaxRad = snapshot.thetaMaxRad,
            LowHighPresentationHistory = snapshot.lowHighPresentationHistory != null
                ? new List<string>(snapshot.lowHighPresentationHistory)
                : new List<string>(),
        };

        condition.LowTrack = RestoreTrack(snapshot.lowTrack, "Low", Experiment1StartType.LowStart, "Ascending");
        condition.HighTrack = RestoreTrack(snapshot.highTrack, "High", Experiment1StartType.HighStart, "Descending");
        return condition;
    }

    private Experiment1CurvatureDoubleStaircaseTrack RestoreTrack(
        TrackSnapshot snapshot,
        string fallbackLabel,
        Experiment1StartType fallbackStartType,
        string fallbackDirectionProfile)
    {
        if (snapshot == null)
        {
            return new Experiment1CurvatureDoubleStaircaseTrack(
                fallbackLabel,
                fallbackStartType,
                fallbackDirectionProfile,
                fallbackStartType == Experiment1StartType.LowStart
                    ? Experiment1CurvatureDoubleStaircaseDefaults.LowStartKappa
                    : Experiment1CurvatureDoubleStaircaseDefaults.HighStartKappa);
        }

        var track = new Experiment1CurvatureDoubleStaircaseTrack(
            string.IsNullOrEmpty(snapshot.trackLabel) ? fallbackLabel : snapshot.trackLabel,
            ParseStartType(snapshot.startType, fallbackStartType),
            string.IsNullOrEmpty(snapshot.directionProfile) ? fallbackDirectionProfile : snapshot.directionProfile,
            snapshot.currentKappa)
        {
            CurrentKappa = snapshot.currentKappa,
            PreviousDirection = ParseCurvatureDirection(snapshot.previousDirection),
            ReversalCount = snapshot.reversalCount,
            ReversalKappas = snapshot.reversalKappas != null ? new List<float>(snapshot.reversalKappas) : new List<float>(),
            TrackTrialIndex = snapshot.trialCount,
            TrackState = ParseTrackState(snapshot.trackState),
            FinishReason = ParseFinishReason(snapshot.finishReason),
            TrackPSEKappa = snapshot.trackPSEKappa,
            TrackPSERDisplayMm = snapshot.trackPSERDisplayMm,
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

    private static bool IsCompatibleResumeSnapshot(ResumeSnapshotData snapshot)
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

        return "Participant: " + snapshot.participantId + "\n"
            + "Session: " + snapshot.sessionId + "\n"
            + "Last completed trial: " + snapshot.lastCompletedTrialIndex.ToString(CultureInfo.InvariantCulture) + "\n"
            + "Condition: " + snapshot.currentConditionOrderIndex.ToString(CultureInfo.InvariantCulture) + " / 8\n"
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

    private static Experiment1CurvatureDoubleStaircaseTrack FindTrackByStartType(
        Experiment1CurvatureDoubleStaircaseCondition condition,
        string startType)
    {
        if (condition == null || string.IsNullOrEmpty(startType))
        {
            return null;
        }

        if (startType == Experiment1StartType.LowStart.ToString())
        {
            return condition.LowTrack;
        }

        if (startType == Experiment1StartType.HighStart.ToString())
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
            return Mathf.Clamp(number, 1, 999);
        }

        return 1;
    }

    private static Experiment1StartType ParseStartType(string value, Experiment1StartType fallback)
    {
        try
        {
            return string.IsNullOrEmpty(value)
                ? fallback
                : (Experiment1StartType)Enum.Parse(typeof(Experiment1StartType), value);
        }
        catch (Exception)
        {
            return fallback;
        }
    }

    private static Experiment1CurvatureDirection ParseCurvatureDirection(string value)
    {
        try
        {
            return string.IsNullOrEmpty(value)
                ? Experiment1CurvatureDirection.None
                : (Experiment1CurvatureDirection)Enum.Parse(typeof(Experiment1CurvatureDirection), value);
        }
        catch (Exception)
        {
            return Experiment1CurvatureDirection.None;
        }
    }

    private static Experiment1CurvatureTrackState ParseTrackState(string value)
    {
        try
        {
            return string.IsNullOrEmpty(value)
                ? Experiment1CurvatureTrackState.Active
                : (Experiment1CurvatureTrackState)Enum.Parse(typeof(Experiment1CurvatureTrackState), value);
        }
        catch (Exception)
        {
            return Experiment1CurvatureTrackState.Active;
        }
    }

    private static Experiment1CurvatureFinishReason ParseFinishReason(string value)
    {
        try
        {
            return string.IsNullOrEmpty(value)
                ? Experiment1CurvatureFinishReason.None
                : (Experiment1CurvatureFinishReason)Enum.Parse(typeof(Experiment1CurvatureFinishReason), value);
        }
        catch (Exception)
        {
            return Experiment1CurvatureFinishReason.None;
        }
    }

    private void ApplySceneLayout()
    {
        SuppressLegacyRuntimeOverlays();

        if (sceneLayout == null)
        {
            return;
        }

        var practicePreviewActive =
            _state == Experiment1CurvatureDoubleStaircaseState.PracticeTrialReady &&
            _activePractice != null &&
            _activePractice.ShowVirtualFingerPreview;
        sceneLayout.SetRegistrationLayoutActive(false);
        sceneLayout.SetPracticeParticipantLayoutActive(practicePreviewActive);
        sceneLayout.SetViewMode(Experiment1ViewMode.Participant);
    }

    private bool PracticeReadyStartKeyDown()
    {
        if (_activePractice == null)
        {
            return false;
        }

        return _activePractice.ReadyUsesSpace ? Input.GetKeyDown(KeyCode.Space) : IsStartKeyDown();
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
        if (manager == null) manager = GetComponent<Experiment1Manager1C2D>() ?? FindObjectOfType<Experiment1Manager1C2D>();
        if (autdController == null) autdController = FindObjectOfType<AUTDController1C2D_Experiment1>();
        if (referenceView == null) referenceView = GetComponent<Experiment1CurvatureReferenceView>() ?? gameObject.AddComponent<Experiment1CurvatureReferenceView>();
        if (tempoGuide == null) tempoGuide = GetComponent<Experiment1CurvatureTempoGuideView>() ?? gameObject.AddComponent<Experiment1CurvatureTempoGuideView>();
        if (uiController == null) uiController = GetComponent<Experiment1CurvatureDoubleStaircaseUIController>() ?? gameObject.AddComponent<Experiment1CurvatureDoubleStaircaseUIController>();
        if (logger == null) logger = GetComponent<Experiment1CurvatureDoubleStaircaseLogger>() ?? gameObject.AddComponent<Experiment1CurvatureDoubleStaircaseLogger>();
        if (sceneLayout == null) sceneLayout = GetComponent<Experiment1SceneLayoutController>() ?? FindObjectOfType<Experiment1SceneLayoutController>();
    }

    private void DisableLegacyRuntimeComponents()
    {
        var oldTrialManager = GetComponent<Experiment1StaircaseTrialManager>();
        if (oldTrialManager != null) oldTrialManager.enabled = false;

        var oldUi = GetComponent<Experiment1StaircaseUIController>();
        if (oldUi != null) oldUi.enabled = false;

        var oldLogger = GetComponent<Experiment1StaircaseLogger>();
        if (oldLogger != null) oldLogger.enabled = false;

        var oldReference = GetComponent<Experiment1ReferenceCurveController>();
        if (oldReference != null)
        {
            oldReference.SetViewMode(Experiment1ViewMode.Participant);
            oldReference.SetVisible(false);
            oldReference.SetPracticeParticipantLayoutActive(false);
            oldReference.SetProjectedWidthMarker(false, 0.0f);
            oldReference.enabled = false;
        }
    }

    private void SuppressLegacyRuntimeOverlays()
    {
        var oldReference = GetComponent<Experiment1ReferenceCurveController>();
        if (oldReference != null)
        {
            oldReference.SetViewMode(Experiment1ViewMode.Participant);
            oldReference.SetVisible(false);
            oldReference.SetPracticeParticipantLayoutActive(false);
            oldReference.SetProjectedWidthMarker(false, 0.0f);
        }

        HideRuntimeObject("Experiment1StaircaseCanvas");
        HideRuntimeObject("Experiment1ReferenceCanvas");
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
