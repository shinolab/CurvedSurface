using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;

public class Experiment2ToHTrialManager : MonoBehaviour
{
    private const int FirstBreakCompletedStage = 0;
    private const int SecondBreakCompletedStage = 2;
    private const float FirstReversalExpectedTrials = 6.0f;
    private const float LaterReversalExpectedTrials = 3.0f;
    private const float MaxPartialReversalProgress = 0.8f;
    private const int ResumeSnapshotSchemaVersion = 2;
    private const string ThreeThetaDistanceProfile = "D0_64_MethodSpecificStarts_4_28_8_48";
    private const string PositionOnly4ThetaDistanceProfile = "D0_48_PositionOnlyStarts_0_24";
    private const string LegacyDistanceProfile = "Legacy4Theta_D0_56";

    [Header("Session")]
    [SerializeField] private string participantId = "P001";
    [SerializeField] private string sessionId = "S001";
    [SerializeField] private int randomSeed = 0;
    [SerializeField] private int startTrialIndex = 1;

    [Header("References")]
    [SerializeField] private Experiment2ToHManager2C2D manager;
    [SerializeField] private AUTDController2C2D_Experiment2ToH autdController;
    [SerializeField] private Experiment2ToHUIController uiController;
    [SerializeField] private Experiment2ToHLogger logger;
    [SerializeField] private Experiment2ToHSceneLayoutController sceneLayout;

    [Header("Staircase Core")]
    [SerializeField] private bool enableStaircaseCore = true;
    [SerializeField] private Experiment2ToHStaircaseProfile staircaseProfile = Experiment2ToHStaircaseProfile.Legacy4Theta;
    [SerializeField] private KeyCode responseOneKey = KeyCode.Alpha1;
    [SerializeField] private KeyCode responseOneAlternateKey = KeyCode.Keypad6;
    [SerializeField] private KeyCode responseTwoKey = KeyCode.Alpha2;
    [SerializeField] private KeyCode responseTwoAlternateKey = KeyCode.Keypad9;
    [SerializeField] private KeyCode confirmResponseKey = KeyCode.Return;
    [SerializeField] private KeyCode confirmResponseAlternateKey = KeyCode.KeypadEnter;

    [Header("Resume")]
    [SerializeField] private bool enableResumeFromSnapshot = false;
    [SerializeField] private string resumeSnapshotPath = "";

    [Header("Position Guide Flow")]
    [SerializeField] private bool enablePositionGuideFlow = false;
    [SerializeField] private Experiment1DisplayMmCalibrationHelper guideDisplayCalibration = new Experiment1DisplayMmCalibrationHelper();
    [SerializeField] private float countdownSec = 2.0f;
    [SerializeField] private float guideHalfRangeMm = 35.0f;
    [SerializeField] private float guideSpeedMmPerSec = 40.0f;
    [SerializeField] private float guideRoundTrips = 1.5f;
    [SerializeField] private float hapticFocusSec = 5.0f;
    [SerializeField] private float endpointPauseSec = 0.1f;
    [SerializeField] private float guideCircleRadiusMm = 4.0f;
    [SerializeField] private float touchFrameWidthM = 0.3465f;
    [SerializeField] private float guideGapM = -0.006f;
    [SerializeField] private float guideFingerRadiusM = 0.0078f;
    [SerializeField, Range(0.1f, 0.9f)] private float guideCenterYNormalized = 0.52f;
    [SerializeField] private bool showCountdownRing = true;
    [SerializeField] private bool showVirtualFingerDuringGuide = true;
    [SerializeField] private Color guideBackgroundColor = Color.white;
    [SerializeField] private Color guideColor = new Color(1.0f, 0.05f, 0.05f, 1.0f);
    [SerializeField] private Color virtualFingerColor = new Color(0.9137255f, 0.7960784f, 0.5294118f, 1.0f);
    [SerializeField] private Color guideBarColor = new Color(0.10f, 0.10f, 0.10f, 0.55f);
    [SerializeField] private Color guideTextColor = Color.black;

    private Experiment2ToHTrialState _state = Experiment2ToHTrialState.ParticipantRegistration;
    private Experiment2ToHCondition _condition;
    private string _latestStatus = "Manual WTheta ready";
    private readonly List<Experiment2ToHTrack> _tracks = new List<Experiment2ToHTrack>(16);
    private Experiment2ToHTrack _selectedTrack;
    private System.Random _random;
    private readonly Experiment2ToHRandomizationLoader _randomizationLoader = new Experiment2ToHRandomizationLoader();
    private Experiment2ToHRandomizationEntry _selectedRandomizationEntry;
    private bool _hasSelectedRandomizationEntry;
    private int _currentStage;
    private int _previousConditionId = -1;
    private int _stageCandidateCount;
    private bool _staircaseComplete;
    private int _nextGlobalTrialIndex;
    private Experiment2ToHResponse _selectedResponse = Experiment2ToHResponse.None;
    private string _responseSelectedAt = string.Empty;
    private readonly List<PracticeTrial> _practiceTrials = new List<PracticeTrial>(4);
    private PracticeTrial _activePracticeTrial;
    private int _practiceCursor = -1;
    private bool _mainExperimentStarted;
    private string _trialPhase = "Registration";
    private UndoSnapshot _undoSnapshot;
    private int _lastUndoTargetGlobalTrialIndex;
    private int _lastUndoTargetTrackId;
    private string _lastUndoAction = string.Empty;
    private readonly List<int> _completedBreakStages = new List<int>(2);
    private int _lastCompletedStageBeforeBreak = -1;
    private string _resumeSummaryText = string.Empty;
    private string _resumedFromCsvPath = string.Empty;
    private string _resumedFromSnapshotPath = string.Empty;
    private string _lastResumeSnapshotPath = string.Empty;
    private PositionGuideMotionState _guideMotionState = PositionGuideMotionState.Idle;
    private float _countdownStartRealtime;
    private float _movementGuideStartRealtime;
    private float _hapticFocusStartRealtime;
    private float _hapticFocusUntilRealtime;
    private float _responseStartRealtime;
    private float _guideLastUpdateRealtime;
    private float _guideTargetOffsetMm;
    private float _endpointPauseTimer;
    private int _completedGuideHalfTrips;
    private string _movementGuideStartedAt = string.Empty;
    private string _movementGuideEndedAt = string.Empty;
    private string _hapticFocusStartedAt = string.Empty;
    private string _hapticFocusEndedAt = string.Empty;
    private string _responseStartedAt = string.Empty;

    public Experiment2ToHTrialState State => _state;
    public Experiment2ToHCondition CurrentCondition => _condition;
    public string ParticipantId => participantId;
    public string SessionId => sessionId;
    public int RandomSeed => randomSeed;
    public int StartTrialIndex => startTrialIndex;

    private enum PositionGuideMotionState
    {
        Idle,
        MovingRight,
        PauseAtRight,
        MovingLeft,
        PauseAtLeft,
        Complete,
    }

    private struct FingerGuideSample
    {
        public float CalibratedFingerXM;
        public float FingerScreenX;
    }

    private sealed class PracticeTrial
    {
        public readonly int Index;
        public readonly Experiment2ToHCondition Condition;
        public readonly string ExpectedResponse;
        public readonly string InstructionText;

        public PracticeTrial(int index, Experiment2ToHCondition condition, string expectedResponse, string instructionText)
        {
            Index = index;
            Condition = condition;
            ExpectedResponse = expectedResponse;
            InstructionText = instructionText;
        }
    }

    private sealed class UndoSnapshot
    {
        public Experiment2ToHTrialState TrialState;
        public string TrialPhase;
        public int CurrentStage;
        public int PreviousConditionId;
        public int StageCandidateCount;
        public bool StaircaseComplete;
        public int NextGlobalTrialIndex;
        public int SelectedTrackId;
        public int TargetGlobalTrialIndex;
        public int TargetTrackId;
        public Experiment2ToHResponse SelectedResponse;
        public string ResponseSelectedAt;
        public Experiment2ToHRandomizationEntry SelectedRandomizationEntry;
        public bool HasSelectedRandomizationEntry;
        public readonly List<TrackSnapshot> Tracks = new List<TrackSnapshot>(16);
        public readonly List<int> CompletedBreakStages = new List<int>(2);
    }

    [System.Serializable]
    private sealed class TrackSnapshot
    {
        public int TrackId;
        public int TrackOrderId;
        public int ConditionId;
        public Experiment2ToHMethod Method;
        public Experiment2ToHStaircaseProfile Profile;
        public float ThetaMaxRad;
        public Experiment2ToHStartType StartType;
        public float CurrentDistanceMm;
        public float CurrentStepMm;
        public float LowStartMm;
        public float HighStartMm;
        public float DMinMm;
        public float DMaxMm;
        public string StepScheduleType;
        public Experiment2ToHResponse LastResponse;
        public Experiment2ToHDirection LastDirection;
        public Experiment2ToHDirection CurrentDirection;
        public int ReversalCount;
        public List<float> ReversalDistances;
        public int TrialCountInTrack;
        public int TrialCountInStage;
        public int TrialsSinceLastReversal;
        public int BoundaryWarningCount;
        public Experiment2ToHTrackState TrackState;
        public Experiment2ToHFinishReason FinishReason;
        public float TrackThresholdMm;
        public bool TrackThresholdMmWasNaN;
        public string TrackThresholdSourceReversals;

        public static TrackSnapshot Capture(Experiment2ToHTrack track)
        {
            return new TrackSnapshot
            {
                TrackId = track.TrackId,
                TrackOrderId = track.TrackOrderId,
                ConditionId = track.ConditionId,
                Method = track.Method,
                Profile = track.Profile,
                ThetaMaxRad = track.ThetaMaxRad,
                StartType = track.StartType,
                CurrentDistanceMm = track.CurrentDistanceMm,
                CurrentStepMm = track.CurrentStepMm,
                LowStartMm = track.LowStartMm,
                HighStartMm = track.HighStartMm,
                DMinMm = track.DMinMm,
                DMaxMm = track.DMaxMm,
                StepScheduleType = track.StepScheduleType,
                LastResponse = track.LastResponse,
                LastDirection = track.LastDirection,
                CurrentDirection = track.CurrentDirection,
                ReversalCount = track.ReversalCount,
                ReversalDistances = track.ReversalDistances != null
                    ? new List<float>(track.ReversalDistances)
                    : new List<float>(),
                TrialCountInTrack = track.TrialCountInTrack,
                TrialCountInStage = track.TrialCountInStage,
                TrialsSinceLastReversal = track.TrialsSinceLastReversal,
                BoundaryWarningCount = track.BoundaryWarningCount,
                TrackState = track.TrackState,
                FinishReason = track.FinishReason,
                TrackThresholdMm = float.IsNaN(track.TrackThresholdMm) ? 0.0f : track.TrackThresholdMm,
                TrackThresholdMmWasNaN = float.IsNaN(track.TrackThresholdMm),
                TrackThresholdSourceReversals = track.TrackThresholdSourceReversals,
            };
        }

        public Experiment2ToHTrack ToTrack()
        {
            var track = new Experiment2ToHTrack(
                TrackId,
                ConditionId,
                Method,
                ThetaMaxRad,
                StartType,
                DMinMm,
                DMaxMm,
                Profile,
                HighStartMm);

            track.TrackOrderId = TrackOrderId;
            track.CurrentDistanceMm = CurrentDistanceMm;
            track.CurrentStepMm = CurrentStepMm;
            track.LowStartMm = Mathf.Clamp(
                LowStartMm > 0.0f ? LowStartMm : Experiment2ToHTrack.LowStartForMethod(Method, Profile),
                track.DMinMm,
                track.DMaxMm);
            track.HighStartMm = HighStartMm;
            track.StepScheduleType = StepScheduleType;
            track.LastResponse = LastResponse;
            track.LastDirection = LastDirection;
            track.CurrentDirection = CurrentDirection;
            track.ReversalCount = ReversalCount;
            track.ReversalDistances = ReversalDistances != null
                ? new List<float>(ReversalDistances)
                : new List<float>();
            track.TrialCountInTrack = TrialCountInTrack;
            track.TrialCountInStage = TrialCountInStage;
            track.TrialsSinceLastReversal = TrialsSinceLastReversal;
            track.BoundaryWarningCount = BoundaryWarningCount;
            track.TrackState = TrackState;
            track.FinishReason = FinishReason;
            track.TrackThresholdMm = TrackThresholdMmWasNaN ? float.NaN : TrackThresholdMm;
            track.TrackThresholdSourceReversals = TrackThresholdSourceReversals;
            return track;
        }
    }

    [System.Serializable]
    private sealed class ResumeSnapshotData
    {
        public int SchemaVersion;
        public string DistanceProfile;
        public string ParticipantId;
        public string SessionId;
        public int RandomSeed;
        public int StartTrialIndex;
        public Experiment2ToHStaircaseProfile StaircaseProfile;
        public Experiment2ToHTrialState CurrentTrialState;
        public string TrialPhase;
        public int CurrentStage;
        public int GlobalTrialIndex;
        public int SelectedTrackId;
        public List<int> CompletedBreakStages = new List<int>();
        public string RandomizationCsvPath;
        public string RandomizationCsvIdentifier;
        public List<TrackSnapshot> Tracks = new List<TrackSnapshot>();
        public int StageOrderCursor;
        public int PreviousConditionId;
        public int StageCandidateCount;
        public bool StaircaseComplete;
        public Experiment2ToHRandomizationEntry SelectedRandomizationEntry;
        public bool HasSelectedRandomizationEntry;
        public float CompletedProgressUnits;
        public float TotalProgressUnits;
        public float ApproxProgressPercent;
        public string ResumedFromCsvPath;
        public string ResumedFromSnapshotPath;
        public string SnapshotReason;
        public string SavedAt;
        public bool GuideEnabled;
        public float CountdownSec;
        public float GuideHalfRangeMm;
        public float GuideSpeedMmPerSec;
        public float GuideRoundTrips;
        public float EndpointPauseSec;
        public float HapticFocusSec;
        public string MovementGuideStartedAt;
        public string MovementGuideEndedAt;
        public string HapticFocusStartedAt;
        public string HapticFocusEndedAt;
        public string ResponseStartedAt;
    }

    private void OnValidate()
    {
        ValidatePositionGuideSettings();
    }

    private void Awake()
    {
        EnsureReferences();
        ConfigureProfileDependencies();
        ValidatePositionGuideSettings();
    }

    private void Start()
    {
        EnsureReferences();
        ConfigureProfileDependencies();
        ValidatePositionGuideSettings();
        CreatePracticeTrials();
        _nextGlobalTrialIndex = Mathf.Max(1, startTrialIndex);

        if (uiController != null)
        {
            uiController.SetRegistrationInitialValues(participantId, sessionId, randomSeed);
        }

        EnterParticipantRegistration();
    }

    private void Update()
    {
        EnsureReferences();

        if (uiController != null && uiController.HandleViewModeToggleInput())
        {
            ApplyLayout();
            RefreshUi();
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            autdController?.SetStimulusActive(false);
            if (_mainExperimentStarted)
            {
                LogAbortedRow();
                WriteResumeSnapshot("Aborted", Experiment2ToHTrialState.Aborted);
            }

            logger?.Close();
            _latestStatus = "Stopped by Esc";
            SetState(Experiment2ToHTrialState.Aborted);
            return;
        }

        if (IsUndoKeyDown())
        {
            if (IsUndoEligibleState(_state))
            {
                TryUndoLastConfirmedTrial();
                return;
            }

            if (IsUnconfirmedPositionGuideTrialState(_state))
            {
                _latestStatus = "Undo disabled during unconfirmed guide trial";
                RefreshUi();
                return;
            }
        }

        switch (_state)
        {
            case Experiment2ToHTrialState.ParticipantRegistration:
                if (IsRegistrationConfirmKeyDown())
                {
                    ConfirmRegistrationAndEnterPractice();
                }
                break;
            case Experiment2ToHTrialState.PracticeInstruction:
                if (IsBeginKeyDown())
                {
                    StartPracticeStimulus();
                }
                break;
            case Experiment2ToHTrialState.PracticeStimulus:
                HandleResponseSelectionInput();
                HandleResponseConfirmationInput();
                break;
            case Experiment2ToHTrialState.PracticeFinished:
                if (IsBeginKeyDown())
                {
                    EnterHeadphoneInstruction();
                }
                break;
            case Experiment2ToHTrialState.HeadphoneInstruction:
                if (IsBeginKeyDown())
                {
                    EnterMainExperimentInstruction();
                }
                break;
            case Experiment2ToHTrialState.MainExperimentInstruction:
                if (IsBeginKeyDown())
                {
                    StartMainExperiment();
                }
                break;
            case Experiment2ToHTrialState.ResumeConfirmation:
                if (IsSpaceKeyDownOnly())
                {
                    ConfirmResumeAndContinue();
                }
                break;
            case Experiment2ToHTrialState.TrialReady:
                if (IsBeginKeyDown())
                {
                    StartCurrentMainTrial();
                }
                break;
            case Experiment2ToHTrialState.Countdown:
                UpdateCountdownState();
                break;
            case Experiment2ToHTrialState.MovementGuide:
                UpdateMovementGuideState();
                break;
            case Experiment2ToHTrialState.HapticFocus:
                UpdateHapticFocusState();
                break;
            case Experiment2ToHTrialState.Response:
                HandleResponseSelectionInput();
                HandleResponseConfirmationInput();
                break;
            case Experiment2ToHTrialState.StimulusActive:
                HandleResponseSelectionInput();
                HandleResponseConfirmationInput();
                break;
            case Experiment2ToHTrialState.BreakInstruction:
                if (IsSpaceKeyDownOnly())
                {
                    _latestStatus = "Break resume key detected.";
                    ResumeAfterBreak();
                }
                break;
        }

        RefreshUi();
    }

    private void OnGUI()
    {
        if (!UsesPositionGuideFlow())
        {
            return;
        }

        switch (_state)
        {
            case Experiment2ToHTrialState.Countdown:
                DrawCountdownOverlay();
                break;
            case Experiment2ToHTrialState.MovementGuide:
                DrawMovementGuideOverlay();
                break;
            case Experiment2ToHTrialState.HapticFocus:
                DrawHapticFocusGuideOverlay();
                break;
            case Experiment2ToHTrialState.Response:
                if (!IsPositionOnlyPracticeOneSpecialFlow())
                {
                    DrawResponseGuideOverlay();
                }
                break;
        }
    }

    private void SetState(Experiment2ToHTrialState nextState)
    {
        _state = nextState;
        UpdateTrialPhaseForState(nextState);
        ApplyLayout();
        RefreshUi();
    }

    private void ApplyLayout()
    {
        if (sceneLayout != null && uiController != null)
        {
            var participantView = uiController.ViewMode == Experiment2ToHViewMode.Participant;
            var practiceParticipantMode = participantView
                && !UsesPositionGuideFlow()
                && IsPracticeState(_state)
                && _activePracticeTrial != null;
            var practiceSingleVisualMode = participantView
                && _state == Experiment2ToHTrialState.PracticeInstruction
                && IsPositionOnlyPracticeOneSpecialFlow();
            sceneLayout.SetRegistrationLayoutActive(_state == Experiment2ToHTrialState.ParticipantRegistration);
            sceneLayout.SetPracticeParticipantLayoutActive(practiceParticipantMode);
            sceneLayout.SetPracticeParticipantSingleVisualActive(practiceSingleVisualMode);
            sceneLayout.SetViewMode(uiController.ViewMode);
        }
    }

    private void RefreshUi()
    {
        if (uiController == null) return;

        if (IsPracticeState(_state) && _activePracticeTrial != null)
        {
            _condition = _activePracticeTrial.Condition;
        }
        else if (enableStaircaseCore && _mainExperimentStarted && _selectedTrack != null)
        {
            _condition = _selectedTrack.ToCondition();
        }
        else if (manager != null)
        {
            _condition = manager.CreateCurrentCondition(1);
        }

        if (IsPracticeState(_state) && _activePracticeTrial != null)
        {
            var useLegacyPracticeTwoView = !UsesPositionGuideFlow();
            uiController.SetPracticePresentation(
                _activePracticeTrial.Index,
                _practiceTrials.Count,
                _activePracticeTrial.InstructionText,
                _activePracticeTrial.ExpectedResponse,
                useLegacyPracticeTwoView);
        }
        else
        {
            uiController.SetPracticePresentation(0, Mathf.Max(1, _practiceTrials.Count), string.Empty, string.Empty, false);
        }

        if (UsesMethodSpecificRuntimeProfile(staircaseProfile))
        {
            var completedProgressUnits = CompletedProgressUnits();
            var totalProgressUnits = TotalProgressUnits();
            uiController.SetTrialPresentation(
                CompletedStageCount(),
                Experiment2ToHStaircaseDefaults.StageCount,
                ApproxProgressPercent(completedProgressUnits, totalProgressUnits),
                completedProgressUnits,
                totalProgressUnits,
                _selectedResponse);
        }
        else
        {
            uiController.SetTrialPresentation(CompletedStageCount(), Experiment2ToHStaircaseDefaults.StageCount, _selectedResponse);
        }

        uiController.SetResumePresentation(_resumeSummaryText, _state == Experiment2ToHTrialState.ResumeConfirmation);
        uiController.SetStateText(_state, _condition);
        uiController.SetDebugText(BuildDebugText());
    }

    private int CompletedStageCount()
    {
        if (_state == Experiment2ToHTrialState.Finished || _staircaseComplete)
        {
            return Experiment2ToHStaircaseDefaults.StageCount;
        }

        return Mathf.Clamp(_currentStage, 0, Experiment2ToHStaircaseDefaults.StageCount);
    }

    private float CompletedProgressUnits()
    {
        if (_state == Experiment2ToHTrialState.Finished || _staircaseComplete)
        {
            return TotalProgressUnits();
        }

        var completed = 0.0f;
        for (var i = 0; i < _tracks.Count; i++)
        {
            completed += TrackProgressUnits(_tracks[i]);
        }

        return Mathf.Clamp(completed, 0.0f, TotalProgressUnits());
    }

    private float TotalProgressUnits()
    {
        var trackCount = _tracks.Count > 0
            ? _tracks.Count
            : Experiment2ToHStaircaseDefaults.TrackCountForProfile(staircaseProfile);
        return Mathf.Max(1, trackCount) * Experiment2ToHStaircaseDefaults.TargetReversals;
    }

    private static float ApproxProgressPercent(float completedProgressUnits, float totalProgressUnits)
    {
        return totalProgressUnits > 0.0f
            ? Mathf.Clamp01(completedProgressUnits / totalProgressUnits)
            : 0.0f;
    }

    private float ApproxProgressPercent()
    {
        return ApproxProgressPercent(CompletedProgressUnits(), TotalProgressUnits());
    }

    private static float TrackProgressUnits(Experiment2ToHTrack track)
    {
        if (track == null)
        {
            return 0.0f;
        }

        var target = Experiment2ToHStaircaseDefaults.TargetReversals;
        if (track.TrackState == Experiment2ToHTrackState.NormalFinished
            || track.TrackState == Experiment2ToHTrackState.CensoredLow
            || track.TrackState == Experiment2ToHTrackState.CensoredHigh)
        {
            return target;
        }

        var completedReversals = Mathf.Clamp(track.ReversalCount, 0, target);
        if (completedReversals >= target)
        {
            return target;
        }

        var expectedTrials = track.ReversalCount == 0
            ? FirstReversalExpectedTrials
            : LaterReversalExpectedTrials;
        var partialProgress = Mathf.Min(
            MaxPartialReversalProgress,
            Mathf.Max(0, track.TrialsSinceLastReversal) / expectedTrials);

        return Mathf.Clamp(completedReversals + partialProgress, 0.0f, target);
    }

    private bool IsRegistrationConfirmKeyDown()
    {
        return Input.GetKeyDown(KeyCode.Space);
    }

    private bool IsBeginKeyDown()
    {
        return Input.GetKeyDown(KeyCode.S)
            || Input.GetKeyDown(KeyCode.Space)
            || Input.GetKeyDown(KeyCode.Keypad0);
    }

    private bool IsSpaceKeyDownOnly()
    {
        return Input.GetKeyDown(KeyCode.Space);
    }

    private void CreatePracticeTrials()
    {
        _practiceTrials.Clear();

        if (staircaseProfile == Experiment2ToHStaircaseProfile.PositionOnly4Theta)
        {
            CreatePositionOnly4ThetaPracticeTrials();
            return;
        }

        if (staircaseProfile != Experiment2ToHStaircaseProfile.ThreeThetaMethodSpecific)
        {
            CreateLegacyPracticeTrials();
            return;
        }

        const float practiceThetaRad = 3.0f * Mathf.PI / 8.0f;

        _practiceTrials.Add(new PracticeTrial(
            1,
            new Experiment2ToHCondition(-201, Experiment2ToHMethod.Position, 10.0f, practiceThetaRad, 28.0f),
            "Two",
            "In this experiment, one or two bumps will appear.\n\nThis is a practice trial.\nPress [S] to start."));
        _practiceTrials.Add(new PracticeTrial(
            2,
            new Experiment2ToHCondition(-202, Experiment2ToHMethod.Position, 10.0f, practiceThetaRad, 0.0f),
            "One",
            "The distance between the bumps will change.\n\nSometimes the bumps overlap like this.\nPress [S] to start."));
        _practiceTrials.Add(new PracticeTrial(
            3,
            new Experiment2ToHCondition(-203, Experiment2ToHMethod.Position, 10.0f, practiceThetaRad, 9.0f),
            "ambiguous / depends on perception",
            "Sometimes the bumps may overlap slightly.\n\nEven if they overlap, if you feel two bumps, choose [2].\nPress [S] to start."));
        _practiceTrials.Add(new PracticeTrial(
            4,
            new Experiment2ToHCondition(-204, Experiment2ToHMethod.Strength, 10.0f, practiceThetaRad, 56.0f),
            "Two",
            "Different tactile bumps may also appear in the main experiment.\n\n"
            + "They may also be presented far apart like this.\n"
            + "Please move your finger far enough to the left and right to explore both sides.\n\n"
            + "Press [S] to start."));
    }

    private void CreatePositionOnly4ThetaPracticeTrials()
    {
        const float practiceThetaRad = 85.0f * Mathf.Deg2Rad;

        _practiceTrials.Add(new PracticeTrial(
            1,
            new Experiment2ToHCondition(-201, Experiment2ToHMethod.Position, 10.0f, practiceThetaRad, 24.0f),
            "Two",
            "In this experiment, you will report the number of convex surfaces you feel.\n\n"
            + "Please confirm that you can feel tactile feedback linked with the visual display.\n\n"
            + "Press [S] to answer."));
        _practiceTrials.Add(new PracticeTrial(
            2,
            new Experiment2ToHCondition(-202, Experiment2ToHMethod.Position, 10.0f, practiceThetaRad, 0.0f),
            "One",
            "In the actual trials, the visual display you just saw will not be shown.\n\n"
            + "Instead, you will use the finger-speed guide.\n\n"
            + "Press [S] to continue."));
        _practiceTrials.Add(new PracticeTrial(
            3,
            new Experiment2ToHCondition(-203, Experiment2ToHMethod.Position, 10.0f, practiceThetaRad, 9.0f),
            "ambiguous / depends on perception",
            "Let's practice one more time.\n\n"
            + "Press [S] to continue."));
    }

    private void CreateLegacyPracticeTrials()
    {
        _practiceTrials.Add(new PracticeTrial(
            1,
            new Experiment2ToHCondition(-201, Experiment2ToHMethod.Position, 15.0f, Mathf.PI / 4.0f, 56.0f),
            "Two",
            "In this experiment, one or two bumps will appear.\n\nThis is a practice trial.\nPress [S] to start."));
        _practiceTrials.Add(new PracticeTrial(
            2,
            new Experiment2ToHCondition(-202, Experiment2ToHMethod.Position, 15.0f, Mathf.PI / 4.0f, 0.0f),
            "One",
            "The distance between the bumps will change.\n\nSometimes the bumps overlap like this.\nPress [S] to start."));
        _practiceTrials.Add(new PracticeTrial(
            3,
            new Experiment2ToHCondition(-203, Experiment2ToHMethod.Position, 15.0f, Mathf.PI / 4.0f, 12.0f),
            "ambiguous / depends on perception",
            "Sometimes the bumps may overlap slightly.\n\nEven if they overlap, if you feel two bumps, choose [2].\nPress [S] to start."));
    }

    private void EnterParticipantRegistration()
    {
        _mainExperimentStarted = false;
        _activePracticeTrial = null;
        _practiceCursor = -1;
        _tracks.Clear();
        _selectedTrack = null;
        _randomizationLoader.Clear();
        _hasSelectedRandomizationEntry = false;
        _undoSnapshot = null;
        _lastUndoTargetGlobalTrialIndex = 0;
        _lastUndoTargetTrackId = 0;
        _lastUndoAction = string.Empty;
        _completedBreakStages.Clear();
        _lastCompletedStageBeforeBreak = -1;
        _resumeSummaryText = string.Empty;
        _resumedFromCsvPath = string.Empty;
        _resumedFromSnapshotPath = string.Empty;
        _lastResumeSnapshotPath = string.Empty;
        ResetPositionGuideRuntime(true);
        _staircaseComplete = false;
        _currentStage = 0;
        _stageCandidateCount = 0;
        _previousConditionId = -1;
        _nextGlobalTrialIndex = Mathf.Max(1, startTrialIndex);
        ClearSelectedResponse();
        autdController?.SetStimulusActive(false);
        _latestStatus = "Waiting for participant registration";

        if (uiController != null)
        {
            uiController.SetRegistrationError(string.Empty);
        }

        SetState(Experiment2ToHTrialState.ParticipantRegistration);
    }

    private void ConfirmRegistrationAndEnterPractice()
    {
        if (uiController == null)
        {
            _latestStatus = "Registration UI is not available.";
            RefreshUi();
            return;
        }

        if (!uiController.TryGetRegistrationValues(out var enteredParticipantId, out var enteredSessionId, out var enteredRandomSeed, out var registrationError))
        {
            _latestStatus = string.IsNullOrEmpty(registrationError)
                ? "Please enter valid registration values."
                : registrationError;
            uiController.SetRegistrationError(_latestStatus);
            RefreshUi();
            return;
        }

        participantId = enteredParticipantId;
        sessionId = enteredSessionId;
        randomSeed = enteredRandomSeed;
        _nextGlobalTrialIndex = Mathf.Max(1, startTrialIndex);
        uiController.SetRegistrationError(string.Empty);
        ClearEventSystemSelection();

        if (enableResumeFromSnapshot && !string.IsNullOrWhiteSpace(resumeSnapshotPath))
        {
            if (!TryRestoreResumeSnapshot(resumeSnapshotPath, out var resumeError))
            {
                _latestStatus = resumeError;
                uiController.SetRegistrationError(resumeError);
                Debug.LogError(resumeError);
                autdController?.SetStimulusActive(false);
                RefreshUi();
                return;
            }

            PrepareLoggerForNewRun("resume");
            LogResumeRow();
            WriteResumeSnapshot("ResumeRow", Experiment2ToHTrialState.ResumeConfirmation);
            SetState(Experiment2ToHTrialState.ResumeConfirmation);
            return;
        }

        PrepareLoggerIfNeeded();
        EnterPracticeInstruction(0);
    }

    private void EnterPracticeInstruction(int practiceIndex)
    {
        if (_practiceTrials.Count == 0)
        {
            CreatePracticeTrials();
        }

        if (practiceIndex < 0 || practiceIndex >= _practiceTrials.Count)
        {
            EnterPracticeFinished();
            return;
        }

        _practiceCursor = practiceIndex;
        _activePracticeTrial = _practiceTrials[practiceIndex];
        _condition = _activePracticeTrial.Condition;
        manager?.ApplyCondition(_condition);
        ClearSelectedResponse();
        ResetPositionGuideRuntime(true);
        var tactileActive = IsPositionOnlyPracticeOneSpecialFlow();
        autdController?.SetStimulusActive(tactileActive);
        _latestStatus = tactileActive
            ? $"Practice {_activePracticeTrial.Index}/{_practiceTrials.Count} explanation tactile ON"
            : $"Practice {_activePracticeTrial.Index}/{_practiceTrials.Count} ready";
        SetState(Experiment2ToHTrialState.PracticeInstruction);
    }

    private void StartPracticeStimulus()
    {
        if (_activePracticeTrial == null)
        {
            EnterPracticeInstruction(Mathf.Max(0, _practiceCursor));
            return;
        }

        _condition = _activePracticeTrial.Condition;
        manager?.ApplyCondition(_condition);
        ClearSelectedResponse();
        ResetPositionGuideRuntime(true);
        if (IsPositionOnlyPracticeOneSpecialFlow())
        {
            _latestStatus = $"Practice {_activePracticeTrial.Index}/{_practiceTrials.Count} response";
            BeginResponseState();
            return;
        }

        if (UsesPositionGuideFlow())
        {
            autdController?.SetStimulusActive(false);
            _latestStatus = $"Practice {_activePracticeTrial.Index}/{_practiceTrials.Count} countdown";
            BeginCountdownState();
            return;
        }

        autdController?.SetStimulusActive(true);
        _latestStatus = $"Practice {_activePracticeTrial.Index}/{_practiceTrials.Count} stimulus ON";
        SetState(Experiment2ToHTrialState.PracticeStimulus);
    }

    private void EnterPracticeFinished()
    {
        _activePracticeTrial = null;
        _practiceCursor = _practiceTrials.Count;
        ClearSelectedResponse();
        ResetPositionGuideRuntime(true);
        autdController?.SetStimulusActive(false);
        _latestStatus = "Practice finished";
        SetState(Experiment2ToHTrialState.PracticeFinished);
    }

    private void EnterHeadphoneInstruction()
    {
        _activePracticeTrial = null;
        ClearSelectedResponse();
        ResetPositionGuideRuntime(true);
        autdController?.SetStimulusActive(false);
        _latestStatus = "Headphone instruction";
        SetState(Experiment2ToHTrialState.HeadphoneInstruction);
    }

    private void EnterMainExperimentInstruction()
    {
        _activePracticeTrial = null;
        ClearSelectedResponse();
        ResetPositionGuideRuntime(true);
        autdController?.SetStimulusActive(false);
        _latestStatus = "Main experiment instruction";
        SetState(Experiment2ToHTrialState.MainExperimentInstruction);
    }

    private void StartMainExperiment()
    {
        _activePracticeTrial = null;
        ClearSelectedResponse();
        ResetPositionGuideRuntime(true);
        autdController?.SetStimulusActive(false);
        InitializeStaircaseCore();

        if (!LoadRandomizationForMainExperiment())
        {
            _mainExperimentStarted = false;
            _selectedTrack = null;
            _hasSelectedRandomizationEntry = false;
            SetState(Experiment2ToHTrialState.MainExperimentInstruction);
            return;
        }

        PrepareLoggerIfNeeded();
        _mainExperimentStarted = true;

        if (!SelectNextTrackAndApply("Main experiment initialized"))
        {
            FinishExperiment("Staircase complete at main start");
            return;
        }

        SetState(Experiment2ToHTrialState.TrialReady);
    }

    private void StartCurrentMainTrial()
    {
        if (!enableStaircaseCore || _staircaseComplete)
        {
            return;
        }

        if (_selectedTrack == null && !SelectNextTrackAndApply("Selected next track"))
        {
            FinishExperiment("No active track available");
            return;
        }

        ApplySelectedTrackToManager();
        ClearSelectedResponse();
        ResetPositionGuideRuntime(true);
        if (UsesPositionGuideFlow())
        {
            autdController?.SetStimulusActive(false);
            _latestStatus = "Main countdown";
            BeginCountdownState();
            return;
        }

        autdController?.SetStimulusActive(true);
        _latestStatus = "Main stimulus ON";
        SetState(Experiment2ToHTrialState.StimulusActive);
    }

    private void BeginCountdownState()
    {
        autdController?.SetStimulusActive(false);
        ResetMovementGuideMotion();
        _countdownStartRealtime = Time.realtimeSinceStartup;
        _latestStatus = "Countdown";
        SetState(Experiment2ToHTrialState.Countdown);

        if (countdownSec <= 0.0001f)
        {
            BeginMovementGuideState();
        }
    }

    private void UpdateCountdownState()
    {
        if (Time.realtimeSinceStartup - _countdownStartRealtime >= countdownSec)
        {
            BeginMovementGuideState();
        }
    }

    private void BeginMovementGuideState()
    {
        autdController?.SetStimulusActive(false);
        ResetMovementGuideMotion();
        _guideMotionState = PositionGuideMotionState.MovingRight;
        _movementGuideStartRealtime = Time.realtimeSinceStartup;
        _guideLastUpdateRealtime = _movementGuideStartRealtime;
        _movementGuideStartedAt = Experiment2ToHTime.TimestampForCsv();
        _latestStatus = "Movement guide";
        SetState(Experiment2ToHTrialState.MovementGuide);
    }

    private void UpdateMovementGuideState()
    {
        var now = Time.realtimeSinceStartup;
        var deltaTime = _guideLastUpdateRealtime > 0.0f
            ? Mathf.Max(0.0f, now - _guideLastUpdateRealtime)
            : Time.deltaTime;
        _guideLastUpdateRealtime = now;

        UpdateGuideMotion(deltaTime);
        if (_guideMotionState == PositionGuideMotionState.Complete)
        {
            if (string.IsNullOrEmpty(_movementGuideEndedAt))
            {
                _movementGuideEndedAt = Experiment2ToHTime.TimestampForCsv();
            }

            BeginHapticFocusState();
        }
    }

    private void BeginHapticFocusState()
    {
        autdController?.SetStimulusActive(true);
        var focusDurationSec = ResolveHapticFocusDurationSec();
        _hapticFocusStartRealtime = Time.realtimeSinceStartup;
        _hapticFocusUntilRealtime = _hapticFocusStartRealtime + focusDurationSec;
        _hapticFocusStartedAt = Experiment2ToHTime.TimestampForCsv();
        _latestStatus = "Haptic focus";
        SetState(Experiment2ToHTrialState.HapticFocus);

        if (focusDurationSec <= 0.0001f)
        {
            _hapticFocusEndedAt = Experiment2ToHTime.TimestampForCsv();
            BeginResponseState();
        }
    }

    private void UpdateHapticFocusState()
    {
        if (Time.realtimeSinceStartup >= _hapticFocusUntilRealtime)
        {
            if (string.IsNullOrEmpty(_hapticFocusEndedAt))
            {
                _hapticFocusEndedAt = Experiment2ToHTime.TimestampForCsv();
            }

            BeginResponseState();
        }
    }

    private void BeginResponseState()
    {
        autdController?.SetStimulusActive(true);
        ClearSelectedResponse();
        _responseStartRealtime = Time.realtimeSinceStartup;
        _responseStartedAt = Experiment2ToHTime.TimestampForCsv();
        _latestStatus = _activePracticeTrial != null
            ? $"Practice {_activePracticeTrial.Index}/{_practiceTrials.Count} response"
            : "Response";
        SetState(Experiment2ToHTrialState.Response);
    }

    private void ResetPositionGuideRuntime(bool clearTimestamps)
    {
        _countdownStartRealtime = 0.0f;
        _movementGuideStartRealtime = 0.0f;
        _hapticFocusStartRealtime = 0.0f;
        _hapticFocusUntilRealtime = 0.0f;
        _responseStartRealtime = 0.0f;
        ResetMovementGuideMotion();

        if (!clearTimestamps)
        {
            return;
        }

        _movementGuideStartedAt = string.Empty;
        _movementGuideEndedAt = string.Empty;
        _hapticFocusStartedAt = string.Empty;
        _hapticFocusEndedAt = string.Empty;
        _responseStartedAt = string.Empty;
    }

    private void ResetMovementGuideMotion()
    {
        _guideTargetOffsetMm = guideHalfRangeMm > 0.0001f ? -guideHalfRangeMm : 0.0f;
        _endpointPauseTimer = 0.0f;
        _completedGuideHalfTrips = 0;
        _guideMotionState = PositionGuideMotionState.Idle;
        _guideLastUpdateRealtime = 0.0f;
    }

    private void UpdateGuideMotion(float deltaTime)
    {
        if (guideSpeedMmPerSec <= 0.0001f || guideHalfRangeMm <= 0.0001f)
        {
            _guideTargetOffsetMm = 0.0f;
            _guideMotionState = PositionGuideMotionState.Complete;
            return;
        }

        switch (_guideMotionState)
        {
            case PositionGuideMotionState.MovingRight:
                MoveGuideRight(deltaTime);
                break;
            case PositionGuideMotionState.PauseAtRight:
                UpdateEndpointPause(deltaTime, ResolveStateAfterEndpointPause(PositionGuideMotionState.PauseAtRight));
                break;
            case PositionGuideMotionState.MovingLeft:
                MoveGuideLeft(deltaTime);
                break;
            case PositionGuideMotionState.PauseAtLeft:
                UpdateEndpointPause(deltaTime, ResolveStateAfterEndpointPause(PositionGuideMotionState.PauseAtLeft));
                break;
            case PositionGuideMotionState.Idle:
                _guideMotionState = PositionGuideMotionState.MovingRight;
                break;
        }
    }

    private void MoveGuideRight(float deltaTime)
    {
        _guideTargetOffsetMm += guideSpeedMmPerSec * Mathf.Max(0.0f, deltaTime);
        if (_guideTargetOffsetMm < guideHalfRangeMm)
        {
            return;
        }

        _guideTargetOffsetMm = guideHalfRangeMm;
        _completedGuideHalfTrips++;
        BeginEndpointPause(PositionGuideMotionState.PauseAtRight);
    }

    private void MoveGuideLeft(float deltaTime)
    {
        _guideTargetOffsetMm -= guideSpeedMmPerSec * Mathf.Max(0.0f, deltaTime);
        if (_guideTargetOffsetMm > -guideHalfRangeMm)
        {
            return;
        }

        _guideTargetOffsetMm = -guideHalfRangeMm;
        _completedGuideHalfTrips++;
        BeginEndpointPause(PositionGuideMotionState.PauseAtLeft);
    }

    private void BeginEndpointPause(PositionGuideMotionState pauseState)
    {
        _endpointPauseTimer = Mathf.Max(0.0f, endpointPauseSec);
        _guideMotionState = pauseState;
        if (_endpointPauseTimer <= 0.0001f)
        {
            _guideMotionState = ResolveStateAfterEndpointPause(pauseState);
        }
    }

    private PositionGuideMotionState ResolveStateAfterEndpointPause(PositionGuideMotionState pauseState)
    {
        if (HasCompletedTargetGuideMotion())
        {
            return PositionGuideMotionState.Complete;
        }

        return pauseState == PositionGuideMotionState.PauseAtRight
            ? PositionGuideMotionState.MovingLeft
            : PositionGuideMotionState.MovingRight;
    }

    private bool HasCompletedTargetGuideMotion()
    {
        return _completedGuideHalfTrips >= ResolveTargetGuideHalfTrips();
    }

    private int ResolveTargetGuideHalfTrips()
    {
        return Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(0.5f, guideRoundTrips) * 2.0f));
    }

    private void UpdateEndpointPause(float deltaTime, PositionGuideMotionState nextState)
    {
        _endpointPauseTimer -= Mathf.Max(0.0f, deltaTime);
        if (_endpointPauseTimer <= 0.0f)
        {
            _endpointPauseTimer = 0.0f;
            _guideMotionState = nextState;
        }
    }

    private float ResolveHapticFocusDurationSec()
    {
        return Mathf.Max(0.0f, hapticFocusSec);
    }

    private void DrawCountdownOverlay()
    {
        var elapsed = Mathf.Max(0.0f, Time.realtimeSinceStartup - _countdownStartRealtime);
        var remaining = Mathf.Max(0.0f, countdownSec - elapsed);
        var pxPerMm = GuidePxPerMm();
        var guideOrigin = GuideOrigin();
        var leftGuideX = guideOrigin.x - guideHalfRangeMm * pxPerMm;

        DrawGuideBandBackground(guideOrigin, pxPerMm);
        DrawGuideBar(guideOrigin, pxPerMm);
        DrawVirtualFinger(guideOrigin, pxPerMm);
        DrawGuideCircle(leftGuideX, guideOrigin.y, pxPerMm);

        var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.34f);
        var ringRadius = Mathf.Max(58.0f, Screen.height * 0.07f);
        var progress = countdownSec <= 0.0001f ? 1.0f : Mathf.Clamp01(elapsed / countdownSec);

        if (showCountdownRing)
        {
            Experiment1TuningGuiDraw.Circle(center, ringRadius, new Color(0.15f, 0.15f, 0.15f, 0.22f), 7.0f, 128);
            Experiment1TuningGuiDraw.Arc(center, ringRadius, -90.0f, -90.0f + 360.0f * progress, guideColor, 7.0f, 128);
        }

        var number = Mathf.Clamp(
            Mathf.CeilToInt(Mathf.Max(0.001f, remaining)),
            1,
            Mathf.Max(1, Mathf.CeilToInt(countdownSec)));
        DrawCenteredGuideText(number.ToString(System.Globalization.CultureInfo.InvariantCulture), center.y - 80.0f, 96, 160.0f);
    }

    private void DrawMovementGuideOverlay()
    {
        var pxPerMm = GuidePxPerMm();
        var origin = GuideOrigin();
        var guideX = origin.x + _guideTargetOffsetMm * pxPerMm;

        DrawGuideBandBackground(origin, pxPerMm);
        DrawGuideBar(origin, pxPerMm);
        DrawVirtualFinger(origin, pxPerMm);
        DrawGuideCircle(guideX, origin.y, pxPerMm);
    }

    private void DrawHapticFocusGuideOverlay()
    {
        var pxPerMm = GuidePxPerMm();
        var origin = GuideOrigin();

        DrawGuideBandBackground(origin, pxPerMm);
        DrawGuideBar(origin, pxPerMm);
        DrawVirtualFinger(origin, pxPerMm);
    }

    private void DrawResponseGuideOverlay()
    {
        var pxPerMm = GuidePxPerMm();
        var origin = GuideOrigin();

        DrawGuideBandBackground(origin, pxPerMm);
        DrawGuideBar(origin, pxPerMm);
        DrawVirtualFinger(origin, pxPerMm);
    }

    private void DrawGuideBandBackground(Vector2 origin, float pxPerMm)
    {
        var guideRadiusPx = Mathf.Max(3.0f, guideCircleRadiusMm * pxPerMm);
        var fingerRadiusPx = Mathf.Max(4.0f, ResolveGuideFingerRadiusM() * 1000.0f * pxPerMm);
        var height = Mathf.Max(118.0f, Mathf.Max(guideRadiusPx, fingerRadiusPx) * 2.0f + 72.0f);
        var color = guideBackgroundColor;
        color.a = Mathf.Clamp01(color.a * 0.92f);
        Experiment1TuningGuiDraw.Rect(
            new Rect(0.0f, origin.y - height * 0.5f, Screen.width, height),
            color);
    }

    private void DrawGuideBar(Vector2 origin, float pxPerMm)
    {
        var halfRangePx = guideHalfRangeMm * pxPerMm;
        var left = new Vector2(origin.x - halfRangePx, origin.y);
        var right = new Vector2(origin.x + halfRangePx, origin.y);
        var tickHeight = Mathf.Max(24.0f, guideCircleRadiusMm * pxPerMm * 4.0f);

        Experiment1TuningGuiDraw.Line(left, right, guideBarColor, 4.0f);
        DrawGuideTick(left.x, origin.y, tickHeight, guideBarColor, 3.0f);
        DrawGuideTick(right.x, origin.y, tickHeight, guideBarColor, 3.0f);
    }

    private void DrawVirtualFinger(Vector2 origin, float pxPerMm)
    {
        if (!showVirtualFingerDuringGuide)
        {
            return;
        }

        var fingerSample = SampleFingerGuide(origin.x);
        var fingerRadiusPx = Mathf.Max(4.0f, ResolveGuideFingerRadiusM() * 1000.0f * pxPerMm);
        Experiment1TuningGuiDraw.FilledCircle(
            new Vector2(fingerSample.FingerScreenX, origin.y),
            fingerRadiusPx,
            virtualFingerColor);
    }

    private void DrawGuideCircle(float x, float y, float pxPerMm)
    {
        var guideRadiusPx = Mathf.Max(3.0f, guideCircleRadiusMm * pxPerMm);
        Experiment1TuningGuiDraw.FilledCircle(new Vector2(x, y), guideRadiusPx, guideColor);
    }

    private void DrawGuideTick(float x, float y, float heightPx, Color color, float thicknessPx)
    {
        Experiment1TuningGuiDraw.Line(
            new Vector2(x, y - heightPx * 0.5f),
            new Vector2(x, y + heightPx * 0.5f),
            color,
            thicknessPx);
    }

    private void DrawCenteredGuideText(string text, float y, int fontSize, float height)
    {
        var style = Experiment1TuningGuiDraw.MakeLabelStyle(fontSize, guideTextColor, FontStyle.Bold);
        style.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(0.0f, y, Screen.width, height), text, style);
    }

    private FingerGuideSample SampleFingerGuide(float originX)
    {
        var screenWidth = Mathf.Max(1.0f, Screen.width);
        var rawNormalizedX = Input.mousePosition.x / screenWidth;
        var rawFingerXM = (rawNormalizedX - 0.5f) * touchFrameWidthM;
        var calibratedFingerXM = rawFingerXM + ResolveGuideGapM();

        return new FingerGuideSample
        {
            CalibratedFingerXM = calibratedFingerXM,
            FingerScreenX = originX + (guideDisplayCalibration != null
                ? guideDisplayCalibration.MToPx(calibratedFingerXM)
                : calibratedFingerXM * 1000.0f)
        };
    }

    private Vector2 GuideOrigin()
    {
        return new Vector2(Screen.width * 0.5f, Screen.height * guideCenterYNormalized);
    }

    private float GuidePxPerMm()
    {
        return guideDisplayCalibration != null ? guideDisplayCalibration.PxPerMm : 1.0f;
    }

    private float ResolveGuideGapM()
    {
        return manager != null ? manager.Gap : guideGapM;
    }

    private float ResolveGuideFingerRadiusM()
    {
        return manager != null ? manager.FingerRadius : guideFingerRadiusM;
    }

    private void FinishExperiment(string status)
    {
        autdController?.SetStimulusActive(false);
        logger?.Close();
        _latestStatus = status;
        SetState(Experiment2ToHTrialState.Finished);
    }

    private bool ShouldEnterBreakAfterStage(int completedStage)
    {
        if (staircaseProfile == Experiment2ToHStaircaseProfile.PositionOnly4Theta)
        {
            return completedStage == FirstBreakCompletedStage
                && !_completedBreakStages.Contains(completedStage);
        }

        if (staircaseProfile == Experiment2ToHStaircaseProfile.ThreeThetaMethodSpecific)
        {
            if (completedStage != FirstBreakCompletedStage && completedStage != SecondBreakCompletedStage)
            {
                return false;
            }

            return !_completedBreakStages.Contains(completedStage);
        }

        return false;
    }

    private void EnterBreakInstruction(int completedStage)
    {
        autdController?.SetStimulusActive(false);
        ClearSelectedResponse();
        ResetPositionGuideRuntime(true);
        ClearEventSystemSelection();

        if (!_completedBreakStages.Contains(completedStage))
        {
            _completedBreakStages.Add(completedStage);
        }

        _lastCompletedStageBeforeBreak = completedStage;
        _latestStatus = $"Short break after Stage {completedStage}";
        LogBreakRow(completedStage);
        WriteResumeSnapshot($"BreakAfterStage{completedStage}", Experiment2ToHTrialState.BreakInstruction);
        SetState(Experiment2ToHTrialState.BreakInstruction);
    }

    private void ResumeAfterBreak()
    {
        autdController?.SetStimulusActive(false);
        ClearSelectedResponse();
        ResetPositionGuideRuntime(true);
        _lastCompletedStageBeforeBreak = -1;

        if (_selectedTrack == null && !SelectNextTrackAndApply("Resumed after break"))
        {
            FinishExperiment("Staircase core complete after break");
            return;
        }

        _latestStatus = "Break finished. State -> TrialReady.";
        SetState(Experiment2ToHTrialState.TrialReady);
    }

    private void ConfirmResumeAndContinue()
    {
        autdController?.SetStimulusActive(false);
        ClearSelectedResponse();
        ResetPositionGuideRuntime(true);
        ClearEventSystemSelection();

        if (_selectedTrack == null && !SelectNextTrackAndApply("Resume confirmed"))
        {
            FinishExperiment("Staircase core complete after resume");
            return;
        }

        _latestStatus = "Resume confirmed";
        SetState(Experiment2ToHTrialState.TrialReady);
    }

    private void UpdateTrialPhaseForState(Experiment2ToHTrialState state)
    {
        switch (state)
        {
            case Experiment2ToHTrialState.ParticipantRegistration:
                _trialPhase = "Registration";
                break;
            case Experiment2ToHTrialState.PracticeInstruction:
            case Experiment2ToHTrialState.PracticeStimulus:
            case Experiment2ToHTrialState.PracticeFinished:
                _trialPhase = "Practice";
                break;
            case Experiment2ToHTrialState.Countdown:
                _trialPhase = "Countdown";
                break;
            case Experiment2ToHTrialState.MovementGuide:
                _trialPhase = "MovementGuide";
                break;
            case Experiment2ToHTrialState.HapticFocus:
                _trialPhase = "HapticFocus";
                break;
            case Experiment2ToHTrialState.Response:
                _trialPhase = "Response";
                break;
            case Experiment2ToHTrialState.HeadphoneInstruction:
                _trialPhase = "HeadphoneInstruction";
                break;
            case Experiment2ToHTrialState.MainExperimentInstruction:
                _trialPhase = "MainInstruction";
                break;
            case Experiment2ToHTrialState.BreakInstruction:
                _trialPhase = "MainBreak";
                break;
            case Experiment2ToHTrialState.ResumeConfirmation:
                _trialPhase = "Resume";
                break;
            case Experiment2ToHTrialState.Finished:
                _trialPhase = "Finished";
                break;
            case Experiment2ToHTrialState.Aborted:
                _trialPhase = "Aborted";
                break;
            case Experiment2ToHTrialState.TrialReady:
                _trialPhase = "TrialReady";
                break;
            case Experiment2ToHTrialState.InterTrial:
                _trialPhase = "InterTrial";
                break;
            case Experiment2ToHTrialState.StimulusActive:
            default:
                _trialPhase = "Main";
                break;
        }
    }

    private void InitializeStaircaseCore()
    {
        ConfigureProfileDependencies();
        _tracks.Clear();
        _tracks.AddRange(Experiment2ToHStaircaseDefaults.CreateDefaultTracks(staircaseProfile));
        _random = new System.Random(NormalizedRandomSeed());
        _currentStage = 0;
        _previousConditionId = -1;
        _stageCandidateCount = 0;
        _staircaseComplete = false;
        _selectedTrack = null;
        _hasSelectedRandomizationEntry = false;
        _undoSnapshot = null;
        _lastUndoTargetGlobalTrialIndex = 0;
        _lastUndoTargetTrackId = 0;
        _lastUndoAction = string.Empty;
        _completedBreakStages.Clear();
        _lastCompletedStageBeforeBreak = -1;
        _nextGlobalTrialIndex = Mathf.Max(_nextGlobalTrialIndex, Mathf.Max(1, startTrialIndex));
        _latestStatus = $"Staircase core initialized ({_tracks.Count} tracks)";
    }

    private bool LoadRandomizationForMainExperiment()
    {
        ConfigureProfileDependencies();
        if (_randomizationLoader.LoadForParticipant(participantId))
        {
            _latestStatus = $"Randomization loaded for {participantId}";
            return true;
        }

        _latestStatus = _randomizationLoader.Error;
        return false;
    }

    private int NormalizedRandomSeed()
    {
        return randomSeed == int.MinValue ? int.MaxValue : Mathf.Abs(randomSeed);
    }

    private void HandleResponseSelectionInput()
    {
        if (!IsResponseActiveState(_state))
        {
            return;
        }

        if (_state == Experiment2ToHTrialState.StimulusActive && (!enableStaircaseCore || _staircaseComplete))
        {
            return;
        }

        if (IsResponseOneKeyDown())
        {
            SelectResponse(Experiment2ToHResponse.One);
            return;
        }

        if (IsResponseTwoKeyDown())
        {
            SelectResponse(Experiment2ToHResponse.Two);
        }
    }

    private bool IsResponseOneKeyDown()
    {
        return IsKeyDown(responseOneKey) || IsKeyDown(responseOneAlternateKey);
    }

    private bool IsResponseTwoKeyDown()
    {
        return IsKeyDown(responseTwoKey) || IsKeyDown(responseTwoAlternateKey);
    }

    private static bool IsKeyDown(KeyCode key)
    {
        return key != KeyCode.None && Input.GetKeyDown(key);
    }

    private static void ClearEventSystemSelection()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private static bool IsUndoKeyDown()
    {
        return Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.U);
    }

    private static bool IsUndoEligibleState(Experiment2ToHTrialState state)
    {
        return state == Experiment2ToHTrialState.TrialReady
            || state == Experiment2ToHTrialState.StimulusActive
            || state == Experiment2ToHTrialState.Finished;
    }

    private static bool IsUnconfirmedPositionGuideTrialState(Experiment2ToHTrialState state)
    {
        return state == Experiment2ToHTrialState.Countdown
            || state == Experiment2ToHTrialState.MovementGuide
            || state == Experiment2ToHTrialState.HapticFocus
            || state == Experiment2ToHTrialState.Response;
    }

    private void SelectResponse(Experiment2ToHResponse response)
    {
        _selectedResponse = response;
        _responseSelectedAt = Experiment2ToHTime.TimestampForCsv();
        _latestStatus = $"Selected response: {response}";
    }

    private void ClearSelectedResponse()
    {
        _selectedResponse = Experiment2ToHResponse.None;
        _responseSelectedAt = string.Empty;
    }

    private void HandleResponseConfirmationInput()
    {
        if (!IsResponseActiveState(_state))
        {
            return;
        }

        if (_state == Experiment2ToHTrialState.StimulusActive && (!enableStaircaseCore || _staircaseComplete))
        {
            return;
        }

        var confirmedByKey = GetConfirmKeyDown();
        if (string.IsNullOrEmpty(confirmedByKey))
        {
            return;
        }

        if (_selectedResponse == Experiment2ToHResponse.None)
        {
            _latestStatus = "Select [1] or [2] before pressing Enter";
            return;
        }

        if (_state == Experiment2ToHTrialState.PracticeStimulus ||
            (_state == Experiment2ToHTrialState.Response && _activePracticeTrial != null))
        {
            ConfirmPracticeResponse(confirmedByKey);
            return;
        }

        ConfirmSelectedResponse(confirmedByKey);
    }

    private static bool IsResponseActiveState(Experiment2ToHTrialState state)
    {
        return state == Experiment2ToHTrialState.PracticeStimulus
            || state == Experiment2ToHTrialState.StimulusActive
            || state == Experiment2ToHTrialState.Response;
    }

    private static bool IsPracticeState(Experiment2ToHTrialState state)
    {
        return state == Experiment2ToHTrialState.PracticeInstruction
            || state == Experiment2ToHTrialState.PracticeStimulus
            || state == Experiment2ToHTrialState.Countdown
            || state == Experiment2ToHTrialState.MovementGuide
            || state == Experiment2ToHTrialState.HapticFocus
            || state == Experiment2ToHTrialState.Response;
    }

    private bool IsPositionOnlyPracticeOneSpecialFlow()
    {
        return UsesPositionGuideFlow()
            && _activePracticeTrial != null
            && _activePracticeTrial.Index == 1;
    }

    private string GetConfirmKeyDown()
    {
        if (IsKeyDown(confirmResponseKey)) return confirmResponseKey.ToString();
        if (IsKeyDown(confirmResponseAlternateKey)) return confirmResponseAlternateKey.ToString();
        return string.Empty;
    }

    private void ConfirmPracticeResponse(string confirmedByKey)
    {
        if (_activePracticeTrial == null)
        {
            _latestStatus = "Practice response ignored: no active practice trial";
            ClearSelectedResponse();
            EnterPracticeInstruction(Mathf.Max(0, _practiceCursor));
            return;
        }

        var trial = _activePracticeTrial;
        var response = _selectedResponse;
        var stateBeforeConfirm = _state;
        var selectedResponseBeforeConfirm = _selectedResponse;
        var responseSelectedAt = _responseSelectedAt;
        var responseConfirmedAt = Experiment2ToHTime.TimestampForCsv();
        var nextPracticeIndex = _practiceCursor + 1;
        var stateAfterConfirm = nextPracticeIndex >= _practiceTrials.Count
            ? Experiment2ToHTrialState.PracticeFinished
            : Experiment2ToHTrialState.PracticeInstruction;

        autdController?.SetStimulusActive(false);
        LogPracticeResponse(
            trial,
            response,
            stateBeforeConfirm,
            stateAfterConfirm,
            selectedResponseBeforeConfirm,
            confirmedByKey,
            responseSelectedAt,
            responseConfirmedAt);

        _latestStatus = $"Practice {trial.Index}/{_practiceTrials.Count} response {response}";
        ClearSelectedResponse();

        if (nextPracticeIndex >= _practiceTrials.Count)
        {
            EnterPracticeFinished();
            return;
        }

        EnterPracticeInstruction(nextPracticeIndex);
    }

    private void ConfirmSelectedResponse(string confirmedByKey)
    {
        if (_selectedTrack == null || !_selectedTrack.IsActive)
        {
            SelectNextTrackAndApply($"Ignored {_selectedResponse}: no active selected track");
            ClearSelectedResponse();
            RefreshUi();
            return;
        }

        var track = _selectedTrack;
        var response = _selectedResponse;
        var stateBeforeConfirm = _state;
        var selectedResponseBeforeConfirm = _selectedResponse;
        var responseSelectedAt = _responseSelectedAt;
        var responseConfirmedAt = Experiment2ToHTime.TimestampForCsv();
        var beforeDistance = track.CurrentDistanceMm;
        var beforeStep = track.CurrentStepMm;
        var beforeReversals = track.ReversalCount;
        var beforeWarnings = track.BoundaryWarningCount;
        var directionBefore = track.LastDirection;
        var randomizationEntryBeforeConfirm = _selectedRandomizationEntry;
        var hasRandomizationEntryBeforeConfirm = _hasSelectedRandomizationEntry;

        SaveUndoSnapshotBeforeConfirm();
        autdController?.SetStimulusActive(false);
        track.ApplyResponse(response);

        var status = new StringBuilder(256);
        status.Append($"Response {response} on track {track.TrackId}: ");
        status.Append($"d {beforeDistance:F1}->{track.CurrentDistanceMm:F1} mm, ");
        status.Append($"reversals {beforeReversals}->{track.ReversalCount}");

        if (track.ReversalCount > beforeReversals)
        {
            status.Append(", reversal");
        }

        if (track.BoundaryWarningCount > beforeWarnings && track.IsActive)
        {
            status.Append(", boundary warning");
        }

        if (!track.IsActive)
        {
            status.Append($", finished {track.FinishReason}");
        }

        var stageBeforeSelect = _currentStage;
        var hasNextTrack = SelectNextTrackAndApply(status.ToString());
        var completedStageForBreak = _currentStage > stageBeforeSelect ? stageBeforeSelect : -1;
        var willFinish = !hasNextTrack || _staircaseComplete || AreAllTracksFinishedOrCensored();
        var shouldEnterBreak = !willFinish && ShouldEnterBreakAfterStage(completedStageForBreak);
        var stateAfterConfirm = willFinish
            ? Experiment2ToHTrialState.Finished
            : (shouldEnterBreak
                ? Experiment2ToHTrialState.BreakInstruction
                : Experiment2ToHTrialState.TrialReady);

        LogStaircaseResponse(
            track,
            response,
            beforeDistance,
            beforeStep,
            beforeReversals,
            directionBefore,
            stateBeforeConfirm,
            stateAfterConfirm,
            selectedResponseBeforeConfirm,
            confirmedByKey,
            responseSelectedAt,
            responseConfirmedAt,
            randomizationEntryBeforeConfirm,
            hasRandomizationEntryBeforeConfirm);

        ClearSelectedResponse();

        if (stateAfterConfirm == Experiment2ToHTrialState.Finished)
        {
            WriteResumeSnapshot("TrialConfirmedFinished", Experiment2ToHTrialState.Finished);
            FinishExperiment("Staircase core complete");
            return;
        }

        WriteResumeSnapshot("TrialConfirmed", stateAfterConfirm);

        if (shouldEnterBreak)
        {
            EnterBreakInstruction(completedStageForBreak);
            return;
        }

        SetState(Experiment2ToHTrialState.TrialReady);
        RefreshUi();
    }

    private void SaveUndoSnapshotBeforeConfirm()
    {
        if (!enableStaircaseCore || _selectedTrack == null)
        {
            _undoSnapshot = null;
            return;
        }

        var snapshot = new UndoSnapshot
        {
            TrialState = _state,
            TrialPhase = _trialPhase,
            CurrentStage = _currentStage,
            PreviousConditionId = _previousConditionId,
            StageCandidateCount = _stageCandidateCount,
            StaircaseComplete = _staircaseComplete,
            NextGlobalTrialIndex = _nextGlobalTrialIndex,
            SelectedTrackId = _selectedTrack.TrackId,
            TargetGlobalTrialIndex = _nextGlobalTrialIndex,
            TargetTrackId = _selectedTrack.TrackId,
            SelectedResponse = _selectedResponse,
            ResponseSelectedAt = _responseSelectedAt,
            SelectedRandomizationEntry = _selectedRandomizationEntry,
            HasSelectedRandomizationEntry = _hasSelectedRandomizationEntry,
        };

        for (var i = 0; i < _tracks.Count; i++)
        {
            snapshot.Tracks.Add(TrackSnapshot.Capture(_tracks[i]));
        }

        snapshot.CompletedBreakStages.AddRange(_completedBreakStages);
        _undoSnapshot = snapshot;
    }

    private bool CanUndoLastConfirmedTrial()
    {
        return _undoSnapshot != null
            && _mainExperimentStarted
            && IsUndoEligibleState(_state);
    }

    private string UndoTargetTrialIndexForDebug()
    {
        if (_undoSnapshot != null)
        {
            return _undoSnapshot.TargetGlobalTrialIndex.ToString();
        }

        return _lastUndoTargetGlobalTrialIndex > 0 ? _lastUndoTargetGlobalTrialIndex.ToString() : "none";
    }

    private string UndoTargetTrackIdForDebug()
    {
        if (_undoSnapshot != null)
        {
            return _undoSnapshot.TargetTrackId.ToString();
        }

        return _lastUndoTargetTrackId > 0 ? _lastUndoTargetTrackId.ToString() : "none";
    }

    private void TryUndoLastConfirmedTrial()
    {
        if (!CanUndoLastConfirmedTrial())
        {
            _latestStatus = "Undo unavailable";
            RefreshUi();
            return;
        }

        var snapshot = _undoSnapshot;
        var stateBeforeUndo = _state;

        autdController?.SetStimulusActive(false);
        RestoreUndoSnapshot(snapshot);
        ClearSelectedResponse();
        LogUndoRow(snapshot, stateBeforeUndo);

        _lastUndoTargetGlobalTrialIndex = snapshot.TargetGlobalTrialIndex;
        _lastUndoTargetTrackId = snapshot.TargetTrackId;
        _lastUndoAction = $"Undo trial {snapshot.TargetGlobalTrialIndex}, track {snapshot.TargetTrackId}";
        _undoSnapshot = null;
        WriteResumeSnapshot("Undo", Experiment2ToHTrialState.TrialReady);
        _latestStatus = _lastUndoAction;
        SetState(Experiment2ToHTrialState.TrialReady);
        RefreshUi();
    }

    private void RestoreUndoSnapshot(UndoSnapshot snapshot)
    {
        _tracks.Clear();
        for (var i = 0; i < snapshot.Tracks.Count; i++)
        {
            _tracks.Add(snapshot.Tracks[i].ToTrack());
        }

        _currentStage = snapshot.CurrentStage;
        _previousConditionId = snapshot.PreviousConditionId;
        _stageCandidateCount = snapshot.StageCandidateCount;
        _staircaseComplete = snapshot.StaircaseComplete;
        _nextGlobalTrialIndex = snapshot.NextGlobalTrialIndex;
        _selectedRandomizationEntry = snapshot.SelectedRandomizationEntry;
        _hasSelectedRandomizationEntry = snapshot.HasSelectedRandomizationEntry;
        _completedBreakStages.Clear();
        _completedBreakStages.AddRange(snapshot.CompletedBreakStages);
        _lastCompletedStageBeforeBreak = -1;
        _mainExperimentStarted = true;
        _trialPhase = "Main";
        _selectedTrack = FindTrackById(snapshot.SelectedTrackId);
        ApplySelectedTrackToManager();
    }

    private Experiment2ToHTrack FindTrackById(int trackId)
    {
        for (var i = 0; i < _tracks.Count; i++)
        {
            if (_tracks[i].TrackId == trackId)
            {
                return _tracks[i];
            }
        }

        return null;
    }

    private bool SelectNextTrackAndApply(string statusPrefix)
    {
        if (!enableStaircaseCore)
        {
            return false;
        }

        if (_tracks.Count == 0)
        {
            InitializeStaircaseCore();
        }

        while (_currentStage < Experiment2ToHStaircaseDefaults.StageCount)
        {
            var candidates = CollectStageCandidates();
            _stageCandidateCount = candidates.Count;

            if (candidates.Count > 0)
            {
                _selectedTrack = ChooseTrack(candidates);
                if (_selectedTrack == null)
                {
                    _hasSelectedRandomizationEntry = false;
                    _latestStatus = string.IsNullOrEmpty(_randomizationLoader.Error)
                        ? $"{statusPrefix}; randomization selection failed"
                        : _randomizationLoader.Error;
                    return false;
                }

                _previousConditionId = _selectedTrack.ConditionId;
                ApplySelectedTrackToManager();
                _latestStatus = $"{statusPrefix}; selected track {_selectedTrack.TrackId} order {_selectedRandomizationEntry.StageOrderIndex}";
                return true;
            }

            _currentStage++;
            ResetStageTrialCounts();
        }

        _staircaseComplete = true;
        _selectedTrack = null;
        _hasSelectedRandomizationEntry = false;
        _stageCandidateCount = 0;
        _latestStatus = $"{statusPrefix}; staircase core complete";
        return false;
    }

    private List<Experiment2ToHTrack> CollectStageCandidates()
    {
        var candidates = new List<Experiment2ToHTrack>();
        var targetReversal = StageTargetReversal();

        for (var i = 0; i < _tracks.Count; i++)
        {
            var track = _tracks[i];
            if (track.IsActive && track.ReversalCount < targetReversal)
            {
                candidates.Add(track);
            }
        }

        return candidates;
    }

    private Experiment2ToHTrack ChooseTrack(List<Experiment2ToHTrack> candidates)
    {
        if (candidates == null || candidates.Count == 0)
        {
            _hasSelectedRandomizationEntry = false;
            return null;
        }

        if (_randomizationLoader.TrySelectTrack(_currentStage, candidates, out var selectedTrack, out var selectedEntry))
        {
            _selectedRandomizationEntry = selectedEntry;
            _hasSelectedRandomizationEntry = true;
            return selectedTrack;
        }

        _hasSelectedRandomizationEntry = false;
        return null;
    }

    private void ApplySelectedTrackToManager()
    {
        if (_selectedTrack == null)
        {
            return;
        }

        _condition = _selectedTrack.ToCondition();
        manager?.ApplyCondition(_condition);
    }

    private int StageTargetReversal()
    {
        return Mathf.Clamp(_currentStage + 1, 1, Experiment2ToHStaircaseDefaults.TargetReversals);
    }

    private void ResetStageTrialCounts()
    {
        for (var i = 0; i < _tracks.Count; i++)
        {
            _tracks[i].ResetStageTrialCount();
        }
    }

    private int ActiveTrackCount()
    {
        var count = 0;
        for (var i = 0; i < _tracks.Count; i++)
        {
            if (_tracks[i].IsActive) count++;
        }

        return count;
    }

    private int NormalFinishedTrackCount()
    {
        var count = 0;
        for (var i = 0; i < _tracks.Count; i++)
        {
            if (_tracks[i].TrackState == Experiment2ToHTrackState.NormalFinished) count++;
        }

        return count;
    }

    private int CensoredTrackCount()
    {
        var count = 0;
        for (var i = 0; i < _tracks.Count; i++)
        {
            if (_tracks[i].TrackState == Experiment2ToHTrackState.CensoredLow
                || _tracks[i].TrackState == Experiment2ToHTrackState.CensoredHigh)
            {
                count++;
            }
        }

        return count;
    }

    private int CensoredLowTrackCount()
    {
        var count = 0;
        for (var i = 0; i < _tracks.Count; i++)
        {
            if (_tracks[i].TrackState == Experiment2ToHTrackState.CensoredLow) count++;
        }

        return count;
    }

    private int CensoredHighTrackCount()
    {
        var count = 0;
        for (var i = 0; i < _tracks.Count; i++)
        {
            if (_tracks[i].TrackState == Experiment2ToHTrackState.CensoredHigh) count++;
        }

        return count;
    }

    private bool AreAllTracksFinishedOrCensored()
    {
        if (_tracks.Count == 0)
        {
            return false;
        }

        for (var i = 0; i < _tracks.Count; i++)
        {
            var state = _tracks[i].TrackState;
            if (state != Experiment2ToHTrackState.NormalFinished
                && state != Experiment2ToHTrackState.CensoredLow
                && state != Experiment2ToHTrackState.CensoredHigh)
            {
                return false;
            }
        }

        return true;
    }

    private void PrepareLoggerIfNeeded(string runTag = "")
    {
        ConfigureProfileDependencies();

        if (logger == null || !string.IsNullOrEmpty(logger.LastLogPath))
        {
            return;
        }

        logger.Prepare(participantId, sessionId, runTag);
    }

    private void PrepareLoggerForNewRun(string runTag = "")
    {
        ConfigureProfileDependencies();

        if (logger == null)
        {
            return;
        }

        logger.Prepare(participantId, sessionId, runTag);
    }

    private void WriteResumeSnapshot(string reason)
    {
        WriteResumeSnapshot(reason, _state);
    }

    private void WriteResumeSnapshot(string reason, Experiment2ToHTrialState snapshotState)
    {
        if (!UsesMethodSpecificRuntimeProfile(staircaseProfile)
            || logger == null
            || string.IsNullOrEmpty(logger.LastLogPath)
            || !_mainExperimentStarted)
        {
            return;
        }

        var snapshotPath = ResumeSnapshotPath();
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

            var snapshot = CaptureResumeSnapshot(reason, snapshotState);
            File.WriteAllText(snapshotPath, JsonUtility.ToJson(snapshot, true), Encoding.UTF8);
            _lastResumeSnapshotPath = snapshotPath;
        }
        catch (System.Exception ex)
        {
            _latestStatus = $"Resume snapshot write failed: {ex.Message}";
        }
    }

    private ResumeSnapshotData CaptureResumeSnapshot(string reason, Experiment2ToHTrialState snapshotState)
    {
        var safeSnapshotState = ResumeSafeSnapshotState(snapshotState);
        var completedProgressUnits = CompletedProgressUnits();
        var totalProgressUnits = TotalProgressUnits();
        var snapshot = new ResumeSnapshotData
        {
            SchemaVersion = ResumeSnapshotSchemaVersion,
            DistanceProfile = DistanceProfileForProfile(staircaseProfile),
            ParticipantId = participantId,
            SessionId = sessionId,
            RandomSeed = randomSeed,
            StartTrialIndex = startTrialIndex,
            StaircaseProfile = staircaseProfile,
            CurrentTrialState = safeSnapshotState,
            TrialPhase = TrialPhaseForState(safeSnapshotState),
            CurrentStage = _currentStage,
            GlobalTrialIndex = _nextGlobalTrialIndex,
            SelectedTrackId = _selectedTrack != null ? _selectedTrack.TrackId : 0,
            RandomizationCsvPath = _randomizationLoader.CsvPath,
            RandomizationCsvIdentifier = RandomizationCsvIdentifier(_randomizationLoader.CsvPath),
            StageOrderCursor = _hasSelectedRandomizationEntry ? _selectedRandomizationEntry.StageOrderIndex : 0,
            PreviousConditionId = _previousConditionId,
            StageCandidateCount = _stageCandidateCount,
            StaircaseComplete = _staircaseComplete,
            SelectedRandomizationEntry = _selectedRandomizationEntry,
            HasSelectedRandomizationEntry = _hasSelectedRandomizationEntry,
            CompletedProgressUnits = completedProgressUnits,
            TotalProgressUnits = totalProgressUnits,
            ApproxProgressPercent = ApproxProgressPercent(completedProgressUnits, totalProgressUnits),
            ResumedFromCsvPath = _resumedFromCsvPath,
            ResumedFromSnapshotPath = _resumedFromSnapshotPath,
            SnapshotReason = reason,
            SavedAt = Experiment2ToHTime.TimestampForCsv(),
            GuideEnabled = UsesPositionGuideFlow(),
            CountdownSec = countdownSec,
            GuideHalfRangeMm = guideHalfRangeMm,
            GuideSpeedMmPerSec = guideSpeedMmPerSec,
            GuideRoundTrips = guideRoundTrips,
            EndpointPauseSec = endpointPauseSec,
            HapticFocusSec = ResolveHapticFocusDurationSec(),
            MovementGuideStartedAt = _movementGuideStartedAt,
            MovementGuideEndedAt = _movementGuideEndedAt,
            HapticFocusStartedAt = _hapticFocusStartedAt,
            HapticFocusEndedAt = _hapticFocusEndedAt,
            ResponseStartedAt = _responseStartedAt,
        };

        snapshot.CompletedBreakStages.AddRange(_completedBreakStages);
        for (var i = 0; i < _tracks.Count; i++)
        {
            snapshot.Tracks.Add(TrackSnapshot.Capture(_tracks[i]));
        }

        return snapshot;
    }

    private Experiment2ToHTrialState ResumeSafeSnapshotState(Experiment2ToHTrialState requestedState)
    {
        if (UsesPositionGuideFlow() &&
            (IsUnconfirmedPositionGuideTrialState(_state) ||
             IsUnconfirmedPositionGuideTrialState(requestedState)))
        {
            return Experiment2ToHTrialState.TrialReady;
        }

        return requestedState;
    }

    private bool TryRestoreResumeSnapshot(string snapshotPathValue, out string error)
    {
        error = string.Empty;
        if (!TryResolveProjectRelativePath(snapshotPathValue, out var resolvedPath, out error))
        {
            return false;
        }

        if (string.IsNullOrEmpty(resolvedPath) || !SafeFileExists(resolvedPath))
        {
            error = $"Resume failed: snapshot file not found. path={resolvedPath}";
            return false;
        }

        ResumeSnapshotData snapshot;
        try
        {
            snapshot = JsonUtility.FromJson<ResumeSnapshotData>(File.ReadAllText(resolvedPath, Encoding.UTF8));
        }
        catch (System.Exception ex)
        {
            error = $"Resume failed: JSON parse error. {ex.Message}";
            return false;
        }

        if (snapshot == null)
        {
            error = "Resume failed: snapshot is empty or invalid.";
            return false;
        }

        if (!string.Equals(snapshot.ParticipantId, participantId, System.StringComparison.OrdinalIgnoreCase))
        {
            error = $"Resume failed: participantId mismatch. snapshot={snapshot.ParticipantId}, registration={participantId}.";
            return false;
        }

        if (!string.Equals(snapshot.SessionId, sessionId, System.StringComparison.OrdinalIgnoreCase))
        {
            error = $"Resume failed: sessionId mismatch. snapshot={snapshot.SessionId}, registration={sessionId}.";
            return false;
        }

        if (snapshot.StaircaseProfile != staircaseProfile)
        {
            error = $"Resume failed: staircaseProfile mismatch. snapshot={snapshot.StaircaseProfile}, scene={staircaseProfile}.";
            return false;
        }

        if (snapshot.Tracks == null || snapshot.Tracks.Count == 0)
        {
            error = "Resume failed: snapshot does not contain track state.";
            return false;
        }

        if (!IsResumeDistanceProfileCompatible(snapshot))
        {
            error = "Resume failed: distance profile mismatch.";
            return false;
        }

        if (!TryResolveRandomizationCsvPath(snapshot, out var csvPath, out error))
        {
            return false;
        }

        var currentCsvIdentifier = RandomizationCsvIdentifier(csvPath);
        if (!string.IsNullOrEmpty(snapshot.RandomizationCsvIdentifier)
            && !string.Equals(snapshot.RandomizationCsvIdentifier, currentCsvIdentifier, System.StringComparison.Ordinal))
        {
            error = "Resume failed: randomization CSV identifier mismatch.";
            return false;
        }

        ConfigureProfileDependencies();
        if (!_randomizationLoader.LoadForParticipant(participantId, csvPath))
        {
            error = $"Resume failed: {_randomizationLoader.Error}";
            return false;
        }

        randomSeed = snapshot.RandomSeed;
        _tracks.Clear();
        for (var i = 0; i < snapshot.Tracks.Count; i++)
        {
            _tracks.Add(snapshot.Tracks[i].ToTrack());
        }

        startTrialIndex = Mathf.Max(1, snapshot.StartTrialIndex);
        _currentStage = Mathf.Clamp(snapshot.CurrentStage, 0, Experiment2ToHStaircaseDefaults.StageCount);
        _previousConditionId = snapshot.PreviousConditionId;
        _stageCandidateCount = snapshot.StageCandidateCount;
        _staircaseComplete = snapshot.StaircaseComplete;
        _nextGlobalTrialIndex = Mathf.Max(1, snapshot.GlobalTrialIndex);
        _selectedRandomizationEntry = snapshot.SelectedRandomizationEntry;
        _hasSelectedRandomizationEntry = snapshot.HasSelectedRandomizationEntry;
        _completedBreakStages.Clear();
        if (snapshot.CompletedBreakStages != null)
        {
            _completedBreakStages.AddRange(snapshot.CompletedBreakStages);
        }

        _selectedTrack = FindTrackById(snapshot.SelectedTrackId);
        if (_selectedTrack != null && !_hasSelectedRandomizationEntry
            && _randomizationLoader.TryGetEntry(_currentStage, _selectedTrack.TrackOrderId, out var selectedEntry))
        {
            _selectedRandomizationEntry = selectedEntry;
            _hasSelectedRandomizationEntry = true;
        }

        _activePracticeTrial = null;
        _practiceCursor = _practiceTrials.Count;
        _undoSnapshot = null;
        _mainExperimentStarted = true;
        _lastCompletedStageBeforeBreak = -1;
        _resumedFromCsvPath = !string.IsNullOrWhiteSpace(snapshot.ResumedFromCsvPath)
            ? snapshot.ResumedFromCsvPath
            : RuntimeCsvPathForResumeSnapshot(resolvedPath);
        _resumedFromSnapshotPath = resolvedPath;
        _lastResumeSnapshotPath = resolvedPath;

        if (_selectedTrack == null && !_staircaseComplete)
        {
            SelectNextTrackAndApply("Resume selected next track");
        }
        else
        {
            ApplySelectedTrackToManager();
        }

        _resumeSummaryText = BuildResumeSummaryText(snapshot, resolvedPath, _resumedFromCsvPath);
        _latestStatus = $"Resume snapshot loaded from {resolvedPath}";
        return true;
    }

    private static string DistanceProfileForProfile(Experiment2ToHStaircaseProfile profile)
    {
        switch (profile)
        {
            case Experiment2ToHStaircaseProfile.ThreeThetaMethodSpecific:
                return ThreeThetaDistanceProfile;
            case Experiment2ToHStaircaseProfile.PositionOnly4Theta:
                return PositionOnly4ThetaDistanceProfile;
            case Experiment2ToHStaircaseProfile.Legacy4Theta:
            default:
                return LegacyDistanceProfile;
        }
    }

    private bool IsResumeDistanceProfileCompatible(ResumeSnapshotData snapshot)
    {
        if (!UsesMethodSpecificRuntimeProfile(staircaseProfile))
        {
            return true;
        }

        if (snapshot == null)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(snapshot.DistanceProfile))
        {
            return string.Equals(
                snapshot.DistanceProfile,
                DistanceProfileForProfile(staircaseProfile),
                System.StringComparison.Ordinal);
        }

        return SnapshotTracksMatchCurrentDistanceProfile(snapshot.Tracks);
    }

    private bool SnapshotTracksMatchCurrentDistanceProfile(List<TrackSnapshot> tracks)
    {
        if (tracks == null || tracks.Count != Experiment2ToHStaircaseDefaults.TrackCountForProfile(staircaseProfile))
        {
            return false;
        }

        var expectedDMinMm = Experiment2ToHStaircaseDefaults.DistanceMinMm;
        var expectedDMaxMm = Experiment2ToHStaircaseDefaults.DistanceMaxMmForProfile(staircaseProfile);

        for (var i = 0; i < tracks.Count; i++)
        {
            var track = tracks[i];
            if (track.Profile != staircaseProfile)
            {
                return false;
            }

            if (!NearlyEqual(track.DMinMm, expectedDMinMm) || !NearlyEqual(track.DMaxMm, expectedDMaxMm))
            {
                return false;
            }

            var expectedHighStartMm = Experiment2ToHTrack.HighStartForMethod(track.Method, staircaseProfile);
            if (!NearlyEqual(track.HighStartMm, expectedHighStartMm))
            {
                return false;
            }

            var expectedStepScheduleType = Experiment2ToHTrack.StepScheduleTypeFor(track.Method, staircaseProfile);
            if (!string.Equals(track.StepScheduleType, expectedStepScheduleType, System.StringComparison.Ordinal))
            {
                return false;
            }

            if (track.CurrentDistanceMm < expectedDMinMm - 0.001f || track.CurrentDistanceMm > expectedDMaxMm + 0.001f)
            {
                return false;
            }

            if (track.TrialCountInTrack == 0 && track.ReversalCount == 0)
            {
                var expectedStartMm = track.StartType == Experiment2ToHStartType.LowStart
                    ? Experiment2ToHTrack.LowStartForMethod(track.Method, staircaseProfile)
                    : expectedHighStartMm;
                if (!NearlyEqual(track.CurrentDistanceMm, expectedStartMm))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool NearlyEqual(float left, float right)
    {
        return Mathf.Abs(left - right) <= 0.001f;
    }

    private string BuildResumeSummaryText(ResumeSnapshotData snapshot, string snapshotPath, string previousCsvPath)
    {
        var progressPercent = Mathf.RoundToInt(Mathf.Clamp01(snapshot.ApproxProgressPercent) * 100.0f);
        return "Resume detected\n\n"
            + $"Participant: {snapshot.ParticipantId}\n"
            + $"Session: {snapshot.SessionId}\n"
            + $"Current stage: {Mathf.Clamp(snapshot.CurrentStage, 0, Experiment2ToHStaircaseDefaults.StageCount)} / {Experiment2ToHStaircaseDefaults.StageCount}\n"
            + $"Global trial index: {snapshot.GlobalTrialIndex}\n"
            + $"Approx progress: {progressPercent}%\n"
            + $"Snapshot path: {snapshotPath}\n"
            + $"Previous CSV path: {previousCsvPath}\n\n"
            + "Press [Space] to resume.\n"
            + "Press [Esc] to cancel.";
    }

    private string ResumeSnapshotPath()
    {
        if (logger == null || string.IsNullOrEmpty(logger.LastLogPath))
        {
            return string.Empty;
        }

        var directory = Path.GetDirectoryName(logger.LastLogPath);
        var csvBaseName = Path.GetFileNameWithoutExtension(logger.LastLogPath);
        return string.IsNullOrEmpty(directory) || string.IsNullOrEmpty(csvBaseName)
            ? string.Empty
            : Path.Combine(directory, $"{csvBaseName}.resume.json");
    }

    private static bool TryResolveProjectRelativePath(string pathValue, out string resolvedPath, out string error)
    {
        resolvedPath = string.Empty;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(pathValue))
        {
            error = "Resume failed: snapshot path is empty.";
            return false;
        }

        try
        {
            var sanitized = SanitizeInspectorPath(pathValue);
            if (string.IsNullOrWhiteSpace(sanitized))
            {
                error = "Resume failed: snapshot path is empty after sanitization.";
                return false;
            }

            resolvedPath = Path.IsPathRooted(sanitized)
                ? sanitized
                : Path.Combine(ProjectRootPath(), sanitized);
            return true;
        }
        catch (System.Exception ex)
        {
            resolvedPath = string.Empty;
            error = $"Resume failed: invalid snapshot path. {ex.Message}";
            return false;
        }
    }

    private static string SanitizeInspectorPath(string value)
    {
        var sanitized = (value ?? string.Empty).Trim();

        if (sanitized.StartsWith("file:///", System.StringComparison.OrdinalIgnoreCase))
        {
            sanitized = sanitized.Substring("file:///".Length);
        }
        else if (sanitized.StartsWith("file://", System.StringComparison.OrdinalIgnoreCase))
        {
            sanitized = sanitized.Substring("file://".Length);
        }

        sanitized = sanitized.Trim();
        if (sanitized.Length >= 3
            && sanitized[0] == '/'
            && char.IsLetter(sanitized[1])
            && sanitized[2] == ':')
        {
            sanitized = sanitized.Substring(1);
        }

        while (sanitized.Length >= 2
            && ((sanitized[0] == '"' && sanitized[sanitized.Length - 1] == '"')
                || (sanitized[0] == '\'' && sanitized[sanitized.Length - 1] == '\'')
                || (sanitized[0] == '`' && sanitized[sanitized.Length - 1] == '`')))
        {
            sanitized = sanitized.Substring(1, sanitized.Length - 2).Trim();
        }

        sanitized = sanitized
            .Replace("\r", string.Empty)
            .Replace("\n", string.Empty)
            .Replace("\t", string.Empty)
            .Replace("\uFEFF", string.Empty)
            .Replace("\u202A", string.Empty)
            .Replace("\u202B", string.Empty)
            .Replace("\u202C", string.Empty)
            .Replace("\u202D", string.Empty)
            .Replace("\u202E", string.Empty)
            .Replace("\u2066", string.Empty)
            .Replace("\u2067", string.Empty)
            .Replace("\u2068", string.Empty)
            .Replace("\u2069", string.Empty);

        return sanitized.Trim();
    }

    private bool TryResolveRandomizationCsvPath(ResumeSnapshotData snapshot, out string csvPath, out string error)
    {
        csvPath = string.Empty;
        error = string.Empty;

        var defaultCsvPath = Experiment2ToHRandomizationLoader.DefaultCsvPath(staircaseProfile);
        var snapshotCsvPath = string.Empty;
        if (snapshot != null && !string.IsNullOrWhiteSpace(snapshot.RandomizationCsvPath))
        {
            TryResolveProjectRelativePath(snapshot.RandomizationCsvPath, out snapshotCsvPath, out _);
        }

        if (!string.IsNullOrWhiteSpace(snapshotCsvPath) && SafeFileExists(snapshotCsvPath))
        {
            csvPath = snapshotCsvPath;
            return true;
        }

        if (SafeFileExists(defaultCsvPath))
        {
            csvPath = defaultCsvPath;
            return true;
        }

        error = $"Resume failed: randomization CSV not found. path={snapshotCsvPath}; fallback={defaultCsvPath}";
        return false;
    }

    private static bool SafeFileExists(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        try
        {
            return File.Exists(path);
        }
        catch
        {
            return false;
        }
    }

    private static string RuntimeCsvPathForResumeSnapshot(string snapshotPath)
    {
        if (string.IsNullOrWhiteSpace(snapshotPath))
        {
            return string.Empty;
        }

        var directory = Path.GetDirectoryName(snapshotPath);
        var name = Path.GetFileNameWithoutExtension(snapshotPath);
        if (name.EndsWith(".resume", System.StringComparison.OrdinalIgnoreCase))
        {
            name = name.Substring(0, name.Length - ".resume".Length);
        }

        return string.IsNullOrEmpty(directory) || string.IsNullOrEmpty(name)
            ? string.Empty
            : Path.Combine(directory, $"{name}.csv");
    }

    private static string ProjectRootPath()
    {
        var parent = Directory.GetParent(Application.dataPath);
        return parent != null ? parent.FullName : Application.dataPath;
    }

    private static string RandomizationCsvIdentifier(string csvPath)
    {
        if (string.IsNullOrEmpty(csvPath) || !SafeFileExists(csvPath))
        {
            return string.Empty;
        }

        var info = new FileInfo(csvPath);
        return $"{info.Length}:{info.LastWriteTimeUtc.Ticks}";
    }

    private static string TrialPhaseForState(Experiment2ToHTrialState state)
    {
        switch (state)
        {
            case Experiment2ToHTrialState.ParticipantRegistration:
                return "Registration";
            case Experiment2ToHTrialState.PracticeInstruction:
            case Experiment2ToHTrialState.PracticeStimulus:
            case Experiment2ToHTrialState.PracticeFinished:
                return "Practice";
            case Experiment2ToHTrialState.Countdown:
                return "Countdown";
            case Experiment2ToHTrialState.MovementGuide:
                return "MovementGuide";
            case Experiment2ToHTrialState.HapticFocus:
                return "HapticFocus";
            case Experiment2ToHTrialState.Response:
                return "Response";
            case Experiment2ToHTrialState.HeadphoneInstruction:
                return "HeadphoneInstruction";
            case Experiment2ToHTrialState.MainExperimentInstruction:
                return "MainInstruction";
            case Experiment2ToHTrialState.BreakInstruction:
                return "MainBreak";
            case Experiment2ToHTrialState.ResumeConfirmation:
                return "Resume";
            case Experiment2ToHTrialState.Finished:
                return "Finished";
            case Experiment2ToHTrialState.Aborted:
                return "Aborted";
            case Experiment2ToHTrialState.TrialReady:
                return "TrialReady";
            case Experiment2ToHTrialState.InterTrial:
                return "InterTrial";
            case Experiment2ToHTrialState.StimulusActive:
            default:
                return "Main";
        }
    }

    private void LogBreakRow(int completedStage)
    {
        LogMarkerRow(
            "Break",
            "MainBreak",
            completedStage,
            Mathf.Clamp(completedStage + 1, 1, Experiment2ToHStaircaseDefaults.TargetReversals),
            $"StageBreakAfterStage={completedStage}",
            Experiment2ToHTrialState.BreakInstruction,
            Experiment2ToHTrialState.BreakInstruction,
            _selectedTrack);
    }

    private void LogResumeRow()
    {
        var reason = $"resumedFromCsvPath={_resumedFromCsvPath};resumedFromSnapshotPath={_resumedFromSnapshotPath}";
        LogMarkerRow(
            "Resume",
            "Resume",
            _currentStage,
            StageTargetReversal(),
            reason,
            Experiment2ToHTrialState.ResumeConfirmation,
            Experiment2ToHTrialState.TrialReady,
            _selectedTrack);
    }

    private void LogAbortedRow()
    {
        LogMarkerRow(
            "Aborted",
            "Aborted",
            _currentStage,
            StageTargetReversal(),
            "StoppedByEsc",
            _state,
            Experiment2ToHTrialState.Aborted,
            _selectedTrack);
    }

    private float LoggerFingerRadiusMm()
    {
        return manager != null ? manager.FingerRadius * 1000.0f : float.NaN;
    }

    private float LoggerGapMm()
    {
        return manager != null ? manager.Gap * 1000.0f : float.NaN;
    }

    private float LoggerPlaneY()
    {
        return manager != null ? manager.PlaneYZ.y : float.NaN;
    }

    private float LoggerPlaneZ()
    {
        return manager != null ? manager.PlaneYZ.z : float.NaN;
    }

    private void LogMarkerRow(
        string rowType,
        string trialPhase,
        int currentStage,
        int stageTargetReversal,
        string markerReason,
        Experiment2ToHTrialState stateBefore,
        Experiment2ToHTrialState stateAfter,
        Experiment2ToHTrack track)
    {
        if (logger == null)
        {
            return;
        }

        PrepareLoggerIfNeeded();

        var hasTrack = track != null;
        logger.LogStaircaseTrial(new Experiment2ToHStaircaseCsvRow
        {
            ParticipantId = participantId,
            SessionId = sessionId,
            RandomSeed = randomSeed,
            PracticeMode = false,
            TrialPhase = trialPhase,
            PracticeIndex = 0,
            PracticeExpectedResponse = string.Empty,
            RowType = rowType,
            IsUndoRow = false,
            UndoTargetGlobalTrialIndex = 0,
            UndoTargetTrackId = 0,
            UndoReason = markerReason,
            Timestamp = Experiment2ToHTime.TimestampForCsv(),
            GlobalTrialIndex = _nextGlobalTrialIndex,
            CurrentStage = currentStage,
            StageTargetReversal = stageTargetReversal,
            StageCandidateCount = _stageCandidateCount,
            RandomizationCsvPath = _randomizationLoader.CsvPath,
            RandomizationLoaded = _randomizationLoader.IsLoaded,
            RandomizationStageIndex = -1,
            StageOrderIndex = 0,
            TrackOrderId = hasTrack ? track.TrackOrderId : 0,
            StageOrderCycle = 0,
            TrialStateBeforeConfirm = stateBefore.ToString(),
            TrialStateAfterConfirm = stateAfter.ToString(),
            SelectedResponseBeforeConfirm = string.Empty,
            ConfirmedByKey = string.Empty,
            ResponseSelectedAt = string.Empty,
            ResponseConfirmedAt = string.Empty,
            GuideEnabled = UsesPositionGuideFlow(),
            CountdownSec = countdownSec,
            GuideHalfRangeMm = guideHalfRangeMm,
            GuideSpeedMmPerSec = guideSpeedMmPerSec,
            GuideRoundTrips = guideRoundTrips,
            EndpointPauseSec = endpointPauseSec,
            HapticFocusSec = ResolveHapticFocusDurationSec(),
            MovementGuideStartedAt = _movementGuideStartedAt,
            MovementGuideEndedAt = _movementGuideEndedAt,
            HapticFocusStartedAt = _hapticFocusStartedAt,
            HapticFocusEndedAt = _hapticFocusEndedAt,
            ResponseStartedAt = _responseStartedAt,
            SelectedTrackId = hasTrack ? track.TrackId : 0,
            ConditionId = hasTrack ? track.ConditionId : 0,
            Method = hasTrack ? track.Method.ToString() : string.Empty,
            ThetaMaxDeg = hasTrack ? track.ThetaMaxDeg : float.NaN,
            ThetaMaxRad = hasTrack ? track.ThetaMaxRad : float.NaN,
            StartType = hasTrack ? track.StartType.ToString() : string.Empty,
            HighStartMm = hasTrack ? track.HighStartMm : float.NaN,
            StepScheduleType = hasTrack ? track.StepScheduleType : string.Empty,
            StimulusWidthMm = hasTrack ? track.StimulusWidthMm : float.NaN,
            DerivedRadiusMm = hasTrack ? track.DerivedRadiusMm : float.NaN,
            DerivedHeightMm = hasTrack ? track.DerivedHeightMm : float.NaN,
            DerivedCurvature = hasTrack ? track.DerivedCurvaturePerMm : float.NaN,
            FingerRadiusMm = LoggerFingerRadiusMm(),
            GapMm = LoggerGapMm(),
            PlaneY = LoggerPlaneY(),
            PlaneZ = LoggerPlaneZ(),
            DistanceBeforeResponseMm = hasTrack ? track.CurrentDistanceMm : float.NaN,
            CurrentStepMm = hasTrack ? track.CurrentStepMm : float.NaN,
            DMinMm = hasTrack ? track.DMinMm : float.NaN,
            DMaxMm = hasTrack ? track.DMaxMm : float.NaN,
            Response = string.Empty,
            ResponseCode = 0,
            DirectionBeforeResponse = hasTrack ? track.LastDirection.ToString() : string.Empty,
            DirectionAfterResponse = hasTrack ? track.CurrentDirection.ToString() : string.Empty,
            DistanceAfterResponseMm = hasTrack ? track.CurrentDistanceMm : float.NaN,
            IsReversal = false,
            ReversalCount = hasTrack ? track.ReversalCount : 0,
            ReversalIndex = 0,
            ReversalDistanceMm = float.NaN,
            ReversalDistancesSoFar = hasTrack ? track.ReversalDistancesText() : string.Empty,
            TrialCountInTrack = hasTrack ? track.TrialCountInTrack : 0,
            TrialCountInStage = hasTrack ? track.TrialCountInStage : 0,
            BoundaryWarningCount = hasTrack ? track.BoundaryWarningCount : 0,
            TrackState = hasTrack ? track.TrackState.ToString() : string.Empty,
            FinishReason = hasTrack ? track.FinishReason.ToString() : string.Empty,
            TrackThresholdMm = hasTrack ? track.TrackThresholdMm : float.NaN,
            TrackThresholdSourceReversals = hasTrack ? track.TrackThresholdSourceReversals : string.Empty,
            ActiveTrackCount = ActiveTrackCount(),
            NormalFinishedTrackCount = NormalFinishedTrackCount(),
            CensoredLowCount = CensoredLowTrackCount(),
            CensoredHighCount = CensoredHighTrackCount(),
            CensoredTrackCount = CensoredTrackCount(),
            ActualLoopRate = autdController != null ? autdController.ActualLoopRate : 0.0f,
            ActualEnqueueRate = autdController != null ? autdController.ActualEnqueueRate : 0.0f,
            EffectiveLmFrequencyHz = autdController != null ? autdController.EffectiveLmFrequencyHz : 0.0f,
            QueuedFocusSends = autdController != null ? autdController.QueuedFocusSends : 0,
            FaultedFocusSends = autdController != null ? autdController.FaultedFocusSends : 0,
            StimulusActive = autdController != null && autdController.IsStimulusActive,
        });
    }

    private void LogStaircaseResponse(
        Experiment2ToHTrack track,
        Experiment2ToHResponse response,
        float distanceBeforeResponseMm,
        float stepBeforeResponseMm,
        int reversalCountBeforeResponse,
        Experiment2ToHDirection directionBeforeResponse,
        Experiment2ToHTrialState trialStateBeforeConfirm,
        Experiment2ToHTrialState trialStateAfterConfirm,
        Experiment2ToHResponse selectedResponseBeforeConfirm,
        string confirmedByKey,
        string responseSelectedAt,
        string responseConfirmedAt,
        Experiment2ToHRandomizationEntry randomizationEntry,
        bool hasRandomizationEntry)
    {
        if (logger == null || track == null)
        {
            return;
        }

        PrepareLoggerIfNeeded();

        var isReversal = track.ReversalCount > reversalCountBeforeResponse;
        var reversalDistance = isReversal && track.ReversalDistances.Count > 0
            ? track.ReversalDistances[track.ReversalDistances.Count - 1]
            : float.NaN;

        logger.LogStaircaseTrial(new Experiment2ToHStaircaseCsvRow
        {
            ParticipantId = participantId,
            SessionId = sessionId,
            RandomSeed = randomSeed,
            PracticeMode = false,
            TrialPhase = TrialPhaseForState(trialStateBeforeConfirm),
            PracticeIndex = 0,
            PracticeExpectedResponse = string.Empty,
            RowType = "Trial",
            IsUndoRow = false,
            UndoTargetGlobalTrialIndex = 0,
            UndoTargetTrackId = 0,
            UndoReason = string.Empty,
            Timestamp = Experiment2ToHTime.TimestampForCsv(),
            GlobalTrialIndex = _nextGlobalTrialIndex++,
            CurrentStage = _currentStage,
            StageTargetReversal = StageTargetReversal(),
            StageCandidateCount = _stageCandidateCount,
            RandomizationCsvPath = _randomizationLoader.CsvPath,
            RandomizationLoaded = _randomizationLoader.IsLoaded,
            RandomizationStageIndex = hasRandomizationEntry ? randomizationEntry.StageIndex : -1,
            StageOrderIndex = hasRandomizationEntry ? randomizationEntry.StageOrderIndex : 0,
            TrackOrderId = hasRandomizationEntry ? randomizationEntry.TrackOrderId : track.TrackOrderId,
            StageOrderCycle = hasRandomizationEntry ? randomizationEntry.StageOrderCycle : 0,
            TrialStateBeforeConfirm = trialStateBeforeConfirm.ToString(),
            TrialStateAfterConfirm = trialStateAfterConfirm.ToString(),
            SelectedResponseBeforeConfirm = selectedResponseBeforeConfirm.ToString(),
            ConfirmedByKey = confirmedByKey,
            ResponseSelectedAt = responseSelectedAt,
            ResponseConfirmedAt = responseConfirmedAt,
            GuideEnabled = UsesPositionGuideFlow(),
            CountdownSec = countdownSec,
            GuideHalfRangeMm = guideHalfRangeMm,
            GuideSpeedMmPerSec = guideSpeedMmPerSec,
            GuideRoundTrips = guideRoundTrips,
            EndpointPauseSec = endpointPauseSec,
            HapticFocusSec = ResolveHapticFocusDurationSec(),
            MovementGuideStartedAt = _movementGuideStartedAt,
            MovementGuideEndedAt = _movementGuideEndedAt,
            HapticFocusStartedAt = _hapticFocusStartedAt,
            HapticFocusEndedAt = _hapticFocusEndedAt,
            ResponseStartedAt = _responseStartedAt,
            SelectedTrackId = track.TrackId,
            ConditionId = track.ConditionId,
            Method = track.Method.ToString(),
            ThetaMaxDeg = track.ThetaMaxDeg,
            ThetaMaxRad = track.ThetaMaxRad,
            StartType = track.StartType.ToString(),
            HighStartMm = track.HighStartMm,
            StepScheduleType = track.StepScheduleType,
            StimulusWidthMm = track.StimulusWidthMm,
            DerivedRadiusMm = track.DerivedRadiusMm,
            DerivedHeightMm = track.DerivedHeightMm,
            DerivedCurvature = track.DerivedCurvaturePerMm,
            FingerRadiusMm = LoggerFingerRadiusMm(),
            GapMm = LoggerGapMm(),
            PlaneY = LoggerPlaneY(),
            PlaneZ = LoggerPlaneZ(),
            DistanceBeforeResponseMm = distanceBeforeResponseMm,
            CurrentStepMm = stepBeforeResponseMm,
            DMinMm = track.DMinMm,
            DMaxMm = track.DMaxMm,
            Response = response.ToString(),
            ResponseCode = (int)response,
            DirectionBeforeResponse = directionBeforeResponse.ToString(),
            DirectionAfterResponse = track.CurrentDirection.ToString(),
            DistanceAfterResponseMm = track.CurrentDistanceMm,
            IsReversal = isReversal,
            ReversalCount = track.ReversalCount,
            ReversalIndex = isReversal ? track.ReversalCount : 0,
            ReversalDistanceMm = reversalDistance,
            ReversalDistancesSoFar = track.ReversalDistancesText(),
            TrialCountInTrack = track.TrialCountInTrack,
            TrialCountInStage = track.TrialCountInStage,
            BoundaryWarningCount = track.BoundaryWarningCount,
            TrackState = track.TrackState.ToString(),
            FinishReason = track.FinishReason.ToString(),
            TrackThresholdMm = track.TrackThresholdMm,
            TrackThresholdSourceReversals = track.TrackThresholdSourceReversals,
            ActiveTrackCount = ActiveTrackCount(),
            NormalFinishedTrackCount = NormalFinishedTrackCount(),
            CensoredLowCount = CensoredLowTrackCount(),
            CensoredHighCount = CensoredHighTrackCount(),
            CensoredTrackCount = CensoredTrackCount(),
            ActualLoopRate = autdController != null ? autdController.ActualLoopRate : 0.0f,
            ActualEnqueueRate = autdController != null ? autdController.ActualEnqueueRate : 0.0f,
            EffectiveLmFrequencyHz = autdController != null ? autdController.EffectiveLmFrequencyHz : 0.0f,
            QueuedFocusSends = autdController != null ? autdController.QueuedFocusSends : 0,
            FaultedFocusSends = autdController != null ? autdController.FaultedFocusSends : 0,
            StimulusActive = autdController != null && autdController.IsStimulusActive,
        });
    }

    private void LogUndoRow(UndoSnapshot snapshot, Experiment2ToHTrialState stateBeforeUndo)
    {
        if (logger == null || snapshot == null)
        {
            return;
        }

        PrepareLoggerIfNeeded();

        var track = _selectedTrack ?? FindTrackById(snapshot.TargetTrackId);
        if (track == null)
        {
            return;
        }

        var hasRandomizationEntry = snapshot.HasSelectedRandomizationEntry;
        var randomizationEntry = snapshot.SelectedRandomizationEntry;

        logger.LogStaircaseTrial(new Experiment2ToHStaircaseCsvRow
        {
            ParticipantId = participantId,
            SessionId = sessionId,
            RandomSeed = randomSeed,
            PracticeMode = false,
            TrialPhase = "Undo",
            PracticeIndex = 0,
            PracticeExpectedResponse = string.Empty,
            RowType = "Undo",
            IsUndoRow = true,
            UndoTargetGlobalTrialIndex = snapshot.TargetGlobalTrialIndex,
            UndoTargetTrackId = snapshot.TargetTrackId,
            UndoReason = "ManualUndo",
            Timestamp = Experiment2ToHTime.TimestampForCsv(),
            GlobalTrialIndex = snapshot.TargetGlobalTrialIndex,
            CurrentStage = _currentStage,
            StageTargetReversal = StageTargetReversal(),
            StageCandidateCount = _stageCandidateCount,
            RandomizationCsvPath = _randomizationLoader.CsvPath,
            RandomizationLoaded = _randomizationLoader.IsLoaded,
            RandomizationStageIndex = hasRandomizationEntry ? randomizationEntry.StageIndex : -1,
            StageOrderIndex = hasRandomizationEntry ? randomizationEntry.StageOrderIndex : 0,
            TrackOrderId = hasRandomizationEntry ? randomizationEntry.TrackOrderId : track.TrackOrderId,
            StageOrderCycle = hasRandomizationEntry ? randomizationEntry.StageOrderCycle : 0,
            TrialStateBeforeConfirm = stateBeforeUndo.ToString(),
            TrialStateAfterConfirm = Experiment2ToHTrialState.TrialReady.ToString(),
            SelectedResponseBeforeConfirm = snapshot.SelectedResponse.ToString(),
            ConfirmedByKey = "Backspace/U",
            ResponseSelectedAt = snapshot.ResponseSelectedAt,
            ResponseConfirmedAt = string.Empty,
            GuideEnabled = UsesPositionGuideFlow(),
            CountdownSec = countdownSec,
            GuideHalfRangeMm = guideHalfRangeMm,
            GuideSpeedMmPerSec = guideSpeedMmPerSec,
            GuideRoundTrips = guideRoundTrips,
            EndpointPauseSec = endpointPauseSec,
            HapticFocusSec = ResolveHapticFocusDurationSec(),
            MovementGuideStartedAt = _movementGuideStartedAt,
            MovementGuideEndedAt = _movementGuideEndedAt,
            HapticFocusStartedAt = _hapticFocusStartedAt,
            HapticFocusEndedAt = _hapticFocusEndedAt,
            ResponseStartedAt = _responseStartedAt,
            SelectedTrackId = track.TrackId,
            ConditionId = track.ConditionId,
            Method = track.Method.ToString(),
            ThetaMaxDeg = track.ThetaMaxDeg,
            ThetaMaxRad = track.ThetaMaxRad,
            StartType = track.StartType.ToString(),
            HighStartMm = track.HighStartMm,
            StepScheduleType = track.StepScheduleType,
            StimulusWidthMm = track.StimulusWidthMm,
            DerivedRadiusMm = track.DerivedRadiusMm,
            DerivedHeightMm = track.DerivedHeightMm,
            DerivedCurvature = track.DerivedCurvaturePerMm,
            FingerRadiusMm = LoggerFingerRadiusMm(),
            GapMm = LoggerGapMm(),
            PlaneY = LoggerPlaneY(),
            PlaneZ = LoggerPlaneZ(),
            DistanceBeforeResponseMm = track.CurrentDistanceMm,
            CurrentStepMm = track.CurrentStepMm,
            DMinMm = track.DMinMm,
            DMaxMm = track.DMaxMm,
            Response = string.Empty,
            ResponseCode = 0,
            DirectionBeforeResponse = track.LastDirection.ToString(),
            DirectionAfterResponse = track.CurrentDirection.ToString(),
            DistanceAfterResponseMm = track.CurrentDistanceMm,
            IsReversal = false,
            ReversalCount = track.ReversalCount,
            ReversalIndex = 0,
            ReversalDistanceMm = float.NaN,
            ReversalDistancesSoFar = track.ReversalDistancesText(),
            TrialCountInTrack = track.TrialCountInTrack,
            TrialCountInStage = track.TrialCountInStage,
            BoundaryWarningCount = track.BoundaryWarningCount,
            TrackState = track.TrackState.ToString(),
            FinishReason = track.FinishReason.ToString(),
            TrackThresholdMm = track.TrackThresholdMm,
            TrackThresholdSourceReversals = track.TrackThresholdSourceReversals,
            ActiveTrackCount = ActiveTrackCount(),
            NormalFinishedTrackCount = NormalFinishedTrackCount(),
            CensoredLowCount = CensoredLowTrackCount(),
            CensoredHighCount = CensoredHighTrackCount(),
            CensoredTrackCount = CensoredTrackCount(),
            ActualLoopRate = autdController != null ? autdController.ActualLoopRate : 0.0f,
            ActualEnqueueRate = autdController != null ? autdController.ActualEnqueueRate : 0.0f,
            EffectiveLmFrequencyHz = autdController != null ? autdController.EffectiveLmFrequencyHz : 0.0f,
            QueuedFocusSends = autdController != null ? autdController.QueuedFocusSends : 0,
            FaultedFocusSends = autdController != null ? autdController.FaultedFocusSends : 0,
            StimulusActive = autdController != null && autdController.IsStimulusActive,
        });
    }

    private void LogPracticeResponse(
        PracticeTrial trial,
        Experiment2ToHResponse response,
        Experiment2ToHTrialState trialStateBeforeConfirm,
        Experiment2ToHTrialState trialStateAfterConfirm,
        Experiment2ToHResponse selectedResponseBeforeConfirm,
        string confirmedByKey,
        string responseSelectedAt,
        string responseConfirmedAt)
    {
        if (logger == null || trial == null || trial.Condition == null)
        {
            return;
        }

        PrepareLoggerIfNeeded();

        var condition = trial.Condition;
        logger.LogStaircaseTrial(new Experiment2ToHStaircaseCsvRow
        {
            ParticipantId = participantId,
            SessionId = sessionId,
            RandomSeed = randomSeed,
            PracticeMode = true,
            TrialPhase = TrialPhaseForState(trialStateBeforeConfirm),
            PracticeIndex = trial.Index,
            PracticeExpectedResponse = trial.ExpectedResponse,
            RowType = "Trial",
            IsUndoRow = false,
            UndoTargetGlobalTrialIndex = 0,
            UndoTargetTrackId = 0,
            UndoReason = string.Empty,
            Timestamp = Experiment2ToHTime.TimestampForCsv(),
            GlobalTrialIndex = _nextGlobalTrialIndex++,
            CurrentStage = 0,
            StageTargetReversal = 0,
            StageCandidateCount = 0,
            RandomizationCsvPath = _randomizationLoader.CsvPath,
            RandomizationLoaded = _randomizationLoader.IsLoaded,
            RandomizationStageIndex = -1,
            StageOrderIndex = 0,
            TrackOrderId = 0,
            StageOrderCycle = 0,
            TrialStateBeforeConfirm = trialStateBeforeConfirm.ToString(),
            TrialStateAfterConfirm = trialStateAfterConfirm.ToString(),
            SelectedResponseBeforeConfirm = selectedResponseBeforeConfirm.ToString(),
            ConfirmedByKey = confirmedByKey,
            ResponseSelectedAt = responseSelectedAt,
            ResponseConfirmedAt = responseConfirmedAt,
            GuideEnabled = UsesPositionGuideFlow(),
            CountdownSec = countdownSec,
            GuideHalfRangeMm = guideHalfRangeMm,
            GuideSpeedMmPerSec = guideSpeedMmPerSec,
            GuideRoundTrips = guideRoundTrips,
            EndpointPauseSec = endpointPauseSec,
            HapticFocusSec = ResolveHapticFocusDurationSec(),
            MovementGuideStartedAt = _movementGuideStartedAt,
            MovementGuideEndedAt = _movementGuideEndedAt,
            HapticFocusStartedAt = _hapticFocusStartedAt,
            HapticFocusEndedAt = _hapticFocusEndedAt,
            ResponseStartedAt = _responseStartedAt,
            SelectedTrackId = 0,
            ConditionId = condition.ConditionId,
            Method = condition.Method.ToString(),
            ThetaMaxDeg = condition.ThetaMaxDeg,
            ThetaMaxRad = condition.ThetaMaxRad,
            StartType = "Practice",
            HighStartMm = float.NaN,
            StepScheduleType = string.Empty,
            StimulusWidthMm = condition.StimulusWidthMm,
            DerivedRadiusMm = condition.DerivedRadiusMm,
            DerivedHeightMm = condition.DerivedHeightMm,
            DerivedCurvature = condition.DerivedCurvaturePerMm,
            FingerRadiusMm = LoggerFingerRadiusMm(),
            GapMm = LoggerGapMm(),
            PlaneY = LoggerPlaneY(),
            PlaneZ = LoggerPlaneZ(),
            DistanceBeforeResponseMm = condition.DistanceMm,
            CurrentStepMm = float.NaN,
            DMinMm = float.NaN,
            DMaxMm = float.NaN,
            Response = response.ToString(),
            ResponseCode = (int)response,
            DirectionBeforeResponse = string.Empty,
            DirectionAfterResponse = string.Empty,
            DistanceAfterResponseMm = condition.DistanceMm,
            IsReversal = false,
            ReversalCount = 0,
            ReversalIndex = 0,
            ReversalDistanceMm = float.NaN,
            ReversalDistancesSoFar = string.Empty,
            TrialCountInTrack = 0,
            TrialCountInStage = 0,
            BoundaryWarningCount = 0,
            TrackState = string.Empty,
            FinishReason = string.Empty,
            TrackThresholdMm = float.NaN,
            TrackThresholdSourceReversals = string.Empty,
            ActiveTrackCount = ActiveTrackCount(),
            NormalFinishedTrackCount = NormalFinishedTrackCount(),
            CensoredLowCount = CensoredLowTrackCount(),
            CensoredHighCount = CensoredHighTrackCount(),
            CensoredTrackCount = CensoredTrackCount(),
            ActualLoopRate = autdController != null ? autdController.ActualLoopRate : 0.0f,
            ActualEnqueueRate = autdController != null ? autdController.ActualEnqueueRate : 0.0f,
            EffectiveLmFrequencyHz = autdController != null ? autdController.EffectiveLmFrequencyHz : 0.0f,
            QueuedFocusSends = autdController != null ? autdController.QueuedFocusSends : 0,
            FaultedFocusSends = autdController != null ? autdController.FaultedFocusSends : 0,
            StimulusActive = autdController != null && autdController.IsStimulusActive,
        });
    }

    private static string FormatMm(float value)
    {
        return float.IsNaN(value) ? "NaN" : value.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
    }

    private string CompletedBreakStagesText()
    {
        if (_completedBreakStages.Count == 0)
        {
            return "none";
        }

        var parts = new string[_completedBreakStages.Count];
        for (var i = 0; i < _completedBreakStages.Count; i++)
        {
            parts[i] = _completedBreakStages[i].ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return string.Join(", ", parts);
    }

    private string BuildDebugText()
    {
        var builder = new StringBuilder(4096);
        builder.AppendLine("Experiment2_ToH registration / practice / staircase");
        builder.AppendLine($"participantId: {participantId}");
        builder.AppendLine($"sessionId: {sessionId}");
            builder.AppendLine($"randomSeed: {randomSeed}");
            builder.AppendLine($"startTrialIndex: {startTrialIndex}");
            builder.AppendLine($"staircaseProfile: {staircaseProfile}");
            builder.AppendLine($"TrialState: {_state}");
        builder.AppendLine($"trialPhase: {_trialPhase}");
        builder.AppendLine($"globalTrialIndex: {_nextGlobalTrialIndex}");
        builder.AppendLine($"latestStatus: {_latestStatus}");
        builder.AppendLine($"SelectedResponse: {_selectedResponse}");
        builder.AppendLine($"responseSelectedAt: {_responseSelectedAt}");
        builder.AppendLine($"guideEnabled: {UsesPositionGuideFlow()}");
        builder.AppendLine($"guidePhaseTimer: countdownRemaining={CountdownRemainingSec():F2}s, movementElapsed={MovementGuideElapsedSec():F2}s, hapticRemaining={HapticFocusRemainingSec():F2}s, responseElapsed={ResponseElapsedSec():F2}s");
        builder.AppendLine($"guideHalfRangeMm: {guideHalfRangeMm:F3}");
        builder.AppendLine($"guideSpeedMmPerSec: {guideSpeedMmPerSec:F3}");
        builder.AppendLine($"guideRoundTrips: {guideRoundTrips:F3}");
        builder.AppendLine($"endpointPauseSec: {endpointPauseSec:F3}");
        builder.AppendLine($"hapticFocusSec: {ResolveHapticFocusDurationSec():F3}");
        builder.AppendLine($"guideTargetOffsetMm: {_guideTargetOffsetMm:F3}");
        builder.AppendLine($"guideMotionState: {_guideMotionState}");
        builder.AppendLine($"movementGuideStartedAt: {(!string.IsNullOrEmpty(_movementGuideStartedAt) ? _movementGuideStartedAt : "none")}");
        builder.AppendLine($"movementGuideEndedAt: {(!string.IsNullOrEmpty(_movementGuideEndedAt) ? _movementGuideEndedAt : "none")}");
        builder.AppendLine($"hapticFocusStartedAt: {(!string.IsNullOrEmpty(_hapticFocusStartedAt) ? _hapticFocusStartedAt : "none")}");
        builder.AppendLine($"hapticFocusEndedAt: {(!string.IsNullOrEmpty(_hapticFocusEndedAt) ? _hapticFocusEndedAt : "none")}");
        builder.AppendLine($"responseStartedAt: {(!string.IsNullOrEmpty(_responseStartedAt) ? _responseStartedAt : "none")}");

        if (_activePracticeTrial != null)
        {
            builder.AppendLine();
            builder.AppendLine("Practice");
            builder.AppendLine($"practiceIndex: {_activePracticeTrial.Index} / {_practiceTrials.Count}");
            builder.AppendLine($"practiceCondition: {_activePracticeTrial.Condition}");
            builder.AppendLine($"practiceExpectedResponse: {_activePracticeTrial.ExpectedResponse}");
        }

        if (_condition != null)
        {
            builder.AppendLine($"condition: {_condition}");
            builder.AppendLine($"derivedRadiusMm: {_condition.DerivedRadiusMm:F3}");
            builder.AppendLine($"derivedHeightMm: {_condition.DerivedHeightMm:F3}");
            builder.AppendLine($"derivedCurvaturePerMm: {_condition.DerivedCurvaturePerMm:F5}");
        }

        if (enableStaircaseCore)
        {
            builder.AppendLine();
            builder.AppendLine("Staircase");
            builder.AppendLine($"trackCount: {_tracks.Count}");
            builder.AppendLine($"staircaseComplete: {_staircaseComplete}");
            builder.AppendLine($"AllTracksFinishedOrCensored: {AreAllTracksFinishedOrCensored()}");
            builder.AppendLine($"selectedTrackId: {(_selectedTrack != null ? _selectedTrack.TrackId.ToString() : "none")}");
            builder.AppendLine($"trackOrderId: {(_selectedTrack != null ? _selectedTrack.TrackOrderId.ToString() : "none")}");
            builder.AppendLine($"stageOrderIndex: {(_hasSelectedRandomizationEntry ? _selectedRandomizationEntry.StageOrderIndex.ToString() : "none")}");
            builder.AppendLine($"stageOrderCycle: {(_hasSelectedRandomizationEntry ? _selectedRandomizationEntry.StageOrderCycle.ToString() : "none")}");
            builder.AppendLine($"currentStage: {_currentStage}");
            builder.AppendLine($"stageTargetReversal: {StageTargetReversal()}");
            builder.AppendLine($"currentDistanceMm: {(_selectedTrack != null ? _selectedTrack.CurrentDistanceMm.ToString("F3") : "none")}");
            builder.AppendLine($"currentStepMm: {(_selectedTrack != null ? _selectedTrack.CurrentStepMm.ToString("F3") : "none")}");
            builder.AppendLine($"lowStartMm: {(_selectedTrack != null ? _selectedTrack.LowStartMm.ToString("F3") : "none")}");
            builder.AppendLine($"highStartMm: {(_selectedTrack != null ? _selectedTrack.HighStartMm.ToString("F3") : "none")}");
            builder.AppendLine($"dMinMm: {(_selectedTrack != null ? _selectedTrack.DMinMm.ToString("F3") : "none")}");
            builder.AppendLine($"dMaxMm: {(_selectedTrack != null ? _selectedTrack.DMaxMm.ToString("F3") : "none")}");
            builder.AppendLine($"stepScheduleType: {(_selectedTrack != null ? _selectedTrack.StepScheduleType : "none")}");
            builder.AppendLine($"startType: {(_selectedTrack != null ? _selectedTrack.StartType.ToString() : "none")}");
            builder.AppendLine($"lastResponse: {(_selectedTrack != null ? _selectedTrack.LastResponse.ToString() : "none")}");
            builder.AppendLine($"lastDirection: {(_selectedTrack != null ? _selectedTrack.LastDirection.ToString() : "none")}");
            builder.AppendLine($"reversalCount: {(_selectedTrack != null ? _selectedTrack.ReversalCount.ToString() : "none")}");
            builder.AppendLine($"trialsSinceLastReversal: {(_selectedTrack != null ? _selectedTrack.TrialsSinceLastReversal.ToString() : "none")}");
            builder.AppendLine($"reversalDistances: {(_selectedTrack != null ? _selectedTrack.ReversalDistancesText() : "none")}");
            builder.AppendLine($"boundaryWarningCount: {(_selectedTrack != null ? _selectedTrack.BoundaryWarningCount.ToString() : "none")}");
            builder.AppendLine($"trackState: {(_selectedTrack != null ? _selectedTrack.TrackState.ToString() : "none")}");
            builder.AppendLine($"finishReason: {(_selectedTrack != null ? _selectedTrack.FinishReason.ToString() : "none")}");
            builder.AppendLine($"Undo available: {CanUndoLastConfirmedTrial()}");
            builder.AppendLine($"Undo target globalTrialIndex: {UndoTargetTrialIndexForDebug()}");
            builder.AppendLine($"Undo target trackId: {UndoTargetTrackIdForDebug()}");
            builder.AppendLine($"Last action: {(!string.IsNullOrEmpty(_lastUndoAction) ? _lastUndoAction : "none")}");
            builder.AppendLine($"StageCandidateCount: {_stageCandidateCount}");
            builder.AppendLine($"CompletedStageCount: {CompletedStageCount()} / {Experiment2ToHStaircaseDefaults.StageCount}");
            builder.AppendLine($"approxProgressPercent: {ApproxProgressPercent() * 100.0f:F1}");
            builder.AppendLine($"completedProgressUnits: {CompletedProgressUnits():F2} / {TotalProgressUnits():F2}");
            builder.AppendLine($"completedBreakStages: {CompletedBreakStagesText()}");
            builder.AppendLine($"lastCompletedStageBeforeBreak: {(_lastCompletedStageBeforeBreak >= 0 ? _lastCompletedStageBeforeBreak.ToString() : "none")}");
            builder.AppendLine($"lastResumeSnapshotPath: {(!string.IsNullOrEmpty(_lastResumeSnapshotPath) ? _lastResumeSnapshotPath : "none")}");
            builder.AppendLine($"resumedFromCsvPath: {(!string.IsNullOrEmpty(_resumedFromCsvPath) ? _resumedFromCsvPath : "none")}");
            builder.AppendLine($"resumedFromSnapshotPath: {(!string.IsNullOrEmpty(_resumedFromSnapshotPath) ? _resumedFromSnapshotPath : "none")}");
            builder.AppendLine($"activeTrackCount: {ActiveTrackCount()}");
            builder.AppendLine($"normalFinishedTrackCount: {NormalFinishedTrackCount()}");
            builder.AppendLine($"censoredLowCount: {CensoredLowTrackCount()}");
            builder.AppendLine($"censoredHighCount: {CensoredHighTrackCount()}");
            builder.AppendLine($"censoredTrackCount: {CensoredTrackCount()}");
            builder.AppendLine($"randomizationLoaded: {_randomizationLoader.IsLoaded}");
            builder.AppendLine($"randomizationError: {_randomizationLoader.Error}");
            builder.AppendLine($"randomizationCsvPath: {_randomizationLoader.CsvPath}");
            builder.AppendLine($"debugResponseOneKey: {responseOneKey}");
            builder.AppendLine($"debugResponseOneAlternateKey: {responseOneAlternateKey}");
            builder.AppendLine($"debugResponseTwoKey: {responseTwoKey}");
            builder.AppendLine($"debugResponseTwoAlternateKey: {responseTwoAlternateKey}");

            if (_selectedTrack != null)
            {
                builder.AppendLine($"selectedTrackId: {_selectedTrack.TrackId}");
                builder.AppendLine($"selectedTrackOrderId: {_selectedTrack.TrackOrderId}");
                builder.AppendLine($"selectedConditionId: {_selectedTrack.ConditionId}");
                builder.AppendLine($"method: {_selectedTrack.Method}");
                builder.AppendLine($"thetaMaxDeg: {_selectedTrack.ThetaMaxDeg:F3}");
                builder.AppendLine($"thetaMaxRad: {_selectedTrack.ThetaMaxRad:F6}");
                builder.AppendLine($"startType: {_selectedTrack.StartType}");
                builder.AppendLine($"currentDistanceMm: {_selectedTrack.CurrentDistanceMm:F3}");
                builder.AppendLine($"currentStepMm: {_selectedTrack.CurrentStepMm:F3}");
                builder.AppendLine($"lowStartMm: {_selectedTrack.LowStartMm:F3}");
                builder.AppendLine($"highStartMm: {_selectedTrack.HighStartMm:F3}");
                builder.AppendLine($"dMinMm: {_selectedTrack.DMinMm:F3}");
                builder.AppendLine($"dMaxMm: {_selectedTrack.DMaxMm:F3}");
                builder.AppendLine($"stepScheduleType: {_selectedTrack.StepScheduleType}");
                builder.AppendLine($"lastResponse: {_selectedTrack.LastResponse}");
                builder.AppendLine($"lastDirection: {_selectedTrack.LastDirection}");
                builder.AppendLine($"currentDirection: {_selectedTrack.CurrentDirection}");
                builder.AppendLine($"reversalCount: {_selectedTrack.ReversalCount}");
                builder.AppendLine($"reversalDistances: {_selectedTrack.ReversalDistancesText()}");
                builder.AppendLine($"trialCountInTrack: {_selectedTrack.TrialCountInTrack}");
                builder.AppendLine($"trialCountInStage: {_selectedTrack.TrialCountInStage}");
                builder.AppendLine($"trialsSinceLastReversal: {_selectedTrack.TrialsSinceLastReversal}");
                builder.AppendLine($"boundaryWarningCount: {_selectedTrack.BoundaryWarningCount}");
                builder.AppendLine($"trackState: {_selectedTrack.TrackState}");
                builder.AppendLine($"finishReason: {_selectedTrack.FinishReason}");
                builder.AppendLine($"trackThresholdMm: {FormatMm(_selectedTrack.TrackThresholdMm)}");
                builder.AppendLine($"trackThresholdSourceReversals: {_selectedTrack.TrackThresholdSourceReversals}");
            }
            else
            {
                builder.AppendLine("selectedTrackId: none");
            }
        }

        if (manager != null)
        {
            builder.AppendLine();
            builder.AppendLine("Controls");
            builder.AppendLine("Registration: Space only = continue");
            builder.AppendLine("After registration: [S] / Space / Keypad0 = continue/start stimulus");
            builder.AppendLine("T = Toggle view");
            builder.AppendLine("1 / Keypad6 = Select One");
            builder.AppendLine("2 / Keypad9 = Select Two");
            builder.AppendLine("Enter / KeypadEnter = Confirm response");
            builder.AppendLine("Backspace / U = Undo last confirmed trial");
            builder.AppendLine($"Manual method/theta/distance controls: {(manager.ManualDebugControlsEnabled ? "enabled" : "disabled")}");
            builder.AppendLine($"M / 1-4 theta / A-D: {(manager.ManualDebugControlsEnabled ? "enabled" : "disabled")}");
            builder.AppendLine($"O manual AUTD open: {(autdController != null && autdController.KeyboardAutdOpenEnabled ? "enabled" : "disabled")}");
            builder.AppendLine();
            builder.AppendLine("Geometry");
            builder.AppendLine($"method: {manager.MethodLabel}");
            builder.AppendLine($"thetaPreset: {manager.ThetaPreset}");
            builder.AppendLine($"W: {manager.StimulusWidthMm:F1} mm");
            builder.AppendLine($"thetaMaxDeg: {manager.ThetaMaxDeg:F1}");
            builder.AppendLine($"thetaMaxRad: {manager.ThetaMax:F6}");
            builder.AppendLine($"distanceMm: {manager.CurveDistanceMm:F1}");
            builder.AppendLine($"derivedRadiusMm: {manager.CurveRadius * 1000.0f:F3}");
            builder.AppendLine($"derivedHeightMm: {manager.CurveHeightDepth * 1000.0f:F3}");
            builder.AppendLine($"derivedCurvature: {manager.KappaPerMm:F5} 1/mm");
            builder.AppendLine($"alpha: {manager.Delay:F4}");
            builder.AppendLine($"fingerRadiusM: {manager.FingerRadius:F6}");
            builder.AppendLine($"gapM: {manager.Gap:F6}");
            builder.AppendLine($"planeY: {manager.PlaneYZ.y:F6}");
            builder.AppendLine($"planeZ: {manager.PlaneYZ.z:F6}");
        }

        if (autdController != null)
        {
            builder.AppendLine();
            builder.AppendLine("AUTD / Focus");
            builder.AppendLine($"AUTDReady: {autdController.IsAutdReady}");
            builder.AppendLine($"openAutdOnStart: {autdController.OpenAutdOnStart}");
            builder.AppendLine($"lastAutdOpenError: {autdController.LastAutdOpenError}");
            builder.AppendLine($"stimulusActive: {autdController.IsStimulusActive}");
            builder.AppendLine($"FocusOutputActive: {autdController.IsFocusOutputActive}");
            builder.AppendLine($"sendMode: {autdController.SendModeRuntimeDescription}");
            builder.AppendLine($"matchBaseNoAwaitSendBehavior: {autdController.MatchBaseNoAwaitSendBehavior}");
            builder.AppendLine($"sendLockUsedInNoAwait: {autdController.SendLockUsedInNoAwait}");
            builder.AppendLine($"thetaMode: {autdController.ThetaModeName}");
            builder.AppendLine($"pointSpacingMode: {autdController.PointSpacingModeName}");
            builder.AppendLine($"requestedPointRate: {autdController.RequestedPointRate:F1} Hz");
            builder.AppendLine($"actualLoopRate: {autdController.ActualLoopRate:F1} Hz");
            builder.AppendLine($"actualEnqueueRate: {autdController.ActualEnqueueRate:F1} Hz");
            builder.AppendLine($"effectiveLmFrequencyHz: {autdController.EffectiveLmFrequencyHz:F3} Hz");
            builder.AppendLine($"leftCenterX: {autdController.CurrentLeftCenterX * 1000.0f:F3} mm");
            builder.AppendLine($"rightCenterX: {autdController.CurrentRightCenterX * 1000.0f:F3} mm");
            builder.AppendLine($"selectedBumpSide: {autdController.SelectedBumpSide}");
            builder.AppendLine($"fingerX: {autdController.CurrentFingerX * 1000.0f:F3} mm");
            builder.AppendLine($"localFingerX: {autdController.CurrentLocalFingerX * 1000.0f:F3} mm");
            builder.AppendLine($"localSurfaceX: {autdController.CurrentLocalSurfaceX * 1000.0f:F3} mm");
            builder.AppendLine($"virtualContactX: {autdController.CurrentVirtualContactX * 1000.0f:F3} mm");
            builder.AppendLine($"alpha: {autdController.CurrentAlpha:F4}");
            builder.AppendLine($"phi: {autdController.CurrentPhi:F6} rad ({autdController.CurrentPhi * Mathf.Rad2Deg:F2} deg)");
            builder.AppendLine($"pressureNorm: {autdController.CurrentPressureNorm:F3}");
            builder.AppendLine($"amp: {autdController.CurrentIntensity:F3}");
            builder.AppendLine($"focusX: {autdController.CurrentFocusX:F6} m");
            builder.AppendLine($"focusY: {autdController.CurrentFocusY:F6} m");
            builder.AppendLine($"focusZ: {autdController.CurrentFocusZ:F6} m");
            builder.AppendLine($"queuedFocusSends: {autdController.QueuedFocusSends}");
            builder.AppendLine($"completedFocusSends: {autdController.CompletedFocusSends}");
            builder.AppendLine($"droppedFocusSends: {autdController.DroppedFocusSends}");
            builder.AppendLine($"faultedFocusSends: {autdController.FaultedFocusSends}");
            builder.AppendLine($"latestEnqueuedSeq: {autdController.LatestEnqueuedSeq}");
            builder.AppendLine($"latestCompletedSeq: {autdController.LatestCompletedSeq}");
            builder.AppendLine($"maxQueuedFocusSends: {autdController.MaxQueuedFocusSends}");
        }

        if (logger != null)
        {
            builder.AppendLine($"loggerPath: {logger.LastLogPath}");
        }

        return builder.ToString();
    }

    private bool UsesPositionGuideFlow()
    {
        return enablePositionGuideFlow
            && staircaseProfile == Experiment2ToHStaircaseProfile.PositionOnly4Theta;
    }

    private void ValidatePositionGuideSettings()
    {
        if (guideDisplayCalibration != null)
        {
            guideDisplayCalibration.Validate();
        }

        countdownSec = Mathf.Max(0.0f, countdownSec);
        guideHalfRangeMm = Mathf.Max(0.0f, guideHalfRangeMm);
        guideSpeedMmPerSec = Mathf.Max(0.0f, guideSpeedMmPerSec);
        guideRoundTrips = Mathf.Max(0.5f, guideRoundTrips);
        hapticFocusSec = Mathf.Max(0.0f, hapticFocusSec);
        endpointPauseSec = Mathf.Max(0.0f, endpointPauseSec);
        guideCircleRadiusMm = Mathf.Max(0.1f, guideCircleRadiusMm);
        touchFrameWidthM = Mathf.Max(0.001f, touchFrameWidthM);
        guideFingerRadiusM = Mathf.Max(0.001f, guideFingerRadiusM);
        guideCenterYNormalized = Mathf.Clamp(guideCenterYNormalized, 0.1f, 0.9f);
    }

    private float CountdownRemainingSec()
    {
        return _state == Experiment2ToHTrialState.Countdown
            ? Mathf.Max(0.0f, countdownSec - (Time.realtimeSinceStartup - _countdownStartRealtime))
            : 0.0f;
    }

    private float MovementGuideElapsedSec()
    {
        return _state == Experiment2ToHTrialState.MovementGuide
            ? Mathf.Max(0.0f, Time.realtimeSinceStartup - _movementGuideStartRealtime)
            : 0.0f;
    }

    private float HapticFocusRemainingSec()
    {
        return _state == Experiment2ToHTrialState.HapticFocus
            ? Mathf.Max(0.0f, _hapticFocusUntilRealtime - Time.realtimeSinceStartup)
            : 0.0f;
    }

    private float ResponseElapsedSec()
    {
        return _state == Experiment2ToHTrialState.Response
            ? Mathf.Max(0.0f, Time.realtimeSinceStartup - _responseStartRealtime)
            : 0.0f;
    }

    private void ConfigureProfileDependencies()
    {
        _randomizationLoader.SetProfile(staircaseProfile);

        if (logger != null)
        {
            logger.IncludeMethodSpecificColumns =
                UsesMethodSpecificRuntimeProfile(staircaseProfile);
        }
    }

    private static bool UsesMethodSpecificRuntimeProfile(Experiment2ToHStaircaseProfile profile)
    {
        return profile == Experiment2ToHStaircaseProfile.ThreeThetaMethodSpecific
            || profile == Experiment2ToHStaircaseProfile.PositionOnly4Theta;
    }

    private void EnsureReferences()
    {
        if (manager == null) manager = GetComponent<Experiment2ToHManager2C2D>() ?? FindObjectOfType<Experiment2ToHManager2C2D>();
        if (autdController == null) autdController = FindObjectOfType<AUTDController2C2D_Experiment2ToH>();
        if (uiController == null) uiController = GetComponent<Experiment2ToHUIController>() ?? gameObject.AddComponent<Experiment2ToHUIController>();
        if (logger == null) logger = GetComponent<Experiment2ToHLogger>() ?? gameObject.AddComponent<Experiment2ToHLogger>();
        if (sceneLayout == null) sceneLayout = GetComponent<Experiment2ToHSceneLayoutController>() ?? gameObject.AddComponent<Experiment2ToHSceneLayoutController>();
    }
}
