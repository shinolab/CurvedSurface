using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

public sealed class Experiment1StaircaseTrialManager : MonoBehaviour
{
    [Header("Session")]
    [SerializeField] private string participantId = "P001";
    [SerializeField] private int participantNumber = 1;
    [SerializeField] private bool useParticipantNumber = true;
    [SerializeField] private string sessionId = "S001";
    [SerializeField] private int randomSeed = 0;
    [SerializeField] private bool generateSeedOnStart = true;

    [Header("Flow")]
    [SerializeField] private float interTrialDelaySec = 0.35f;
    [SerializeField] private bool showDebugOverlay = true;
    [SerializeField] private bool allowLegacyNumericResponseKeysForDebug = false;
    [SerializeField] private bool allowLegacySStartKeyForDebug = false;
    [SerializeField] private bool startWithParticipantRegistration = true;
    [SerializeField] private bool enablePracticeFlow = true;
    [SerializeField] private float firstReversalExpectedTrials = 5.0f;
    [SerializeField] private float laterReversalExpectedTrials = 3.0f;
    [SerializeField] private float maxPartialReversalProgress = 0.8f;

    [Header("Resume")]
    [SerializeField] private bool enableResumeFromSnapshot = false;
    [SerializeField] private string resumeSnapshotPath = "";

    [Header("Randomization")]
    [SerializeField] private bool useRandomizationMaster = true;
    [SerializeField] private string randomizationRelativePath = Experiment1StaircaseRandomization.DefaultRelativePath;
    [SerializeField] private bool allowFallbackRandomizationForDebug = false;

    [Header("References")]
    [SerializeField] private Experiment1Manager1C2D manager;
    [SerializeField] private AUTDController1C2D_Experiment1 autdController;
    [SerializeField] private Experiment1ReferenceCurveController referenceCurve;
    [SerializeField] private Experiment1StaircaseUIController uiController;
    [SerializeField] private Experiment1StaircaseLogger logger;
    [SerializeField] private Experiment1SceneLayoutController sceneLayout;

    private readonly List<Experiment1StaircaseTrack> _tracks = new List<Experiment1StaircaseTrack>(36);
    private Experiment1StaircaseTrialState _state = Experiment1StaircaseTrialState.TrialReady;
    private Experiment1StaircaseTrack _activeTrack;
    private Experiment1StaircaseResponse _selectedResponse = Experiment1StaircaseResponse.None;
    private string _selectedResponseCode = string.Empty;
    private string _selectedResponseKey = string.Empty;
    private Experiment1StaircaseRandomizationPlan _randomizationPlan;
    private PracticeSpec[] _practiceSpecs;
    private PracticeSpec _activePractice;
    private int _currentPracticeIndex;
    private int _currentStage;
    private int _stageCursor;
    private int _activeStageOrderIndex;
    private bool _mainExperimentStarted;
    private readonly List<int> _completedBreakStages = new List<int>(4);
    private int _breakCompletedStage = -1;
    private int _nextGlobalTrialIndex = 1;
    private float _interTrialUntilRealtime;
    private float _trialStartRealtime;
    private string _trialStartTime = string.Empty;
    private string _latestStatus = "Not started";
    private string _lastSaveStatus = string.Empty;
    private bool _sessionInitialized;
    private UndoSnapshot _undoSnapshot;
    private bool _undoAvailable;
    private int _lastConfirmedGlobalTrialIndex;
    private int _lastConfirmedTrackId;
    private Experiment1StaircaseTrialState _restoredSnapshotState = Experiment1StaircaseTrialState.TrialReady;
    private string _resumeSummaryText = string.Empty;
    private string _resumedFromCsvPath = string.Empty;
    private string _resumedFromSnapshotPath = string.Empty;
    private string _lastResumeSnapshotPath = string.Empty;
    private string _lastResponseCode = string.Empty;
    private string _lastDirectionBeforeResponse = string.Empty;
    private string _lastDirectionAfterResponse = string.Empty;

    public Experiment1StaircaseTrialState State => _state;
    public Experiment1StaircaseTrack ActiveTrack => _activeTrack;
    public int TrackCount => _tracks.Count;
    public int FinishedTrackCount => CountFinishedTracks();
    public int RandomSeed => randomSeed;

    private sealed class UndoSnapshot
    {
        public List<Experiment1StaircaseTrack> Tracks;
        public int ActiveTrackId;
        public int CurrentStage;
        public int StageCursor;
        public int ActiveStageOrderIndex;
        public int NextGlobalTrialIndex;
        public List<int> CompletedBreakStages;
    }

    private sealed class PracticeSpec
    {
        public int PracticeIndex;
        public string InstructionText;
        public Experiment1Condition Condition;
        public float VisualX;
    }

    private void Awake()
    {
        EnsureReferences();
    }

    private void OnValidate()
    {
        participantNumber = Mathf.Clamp(participantNumber, 1, 20);
        firstReversalExpectedTrials = Mathf.Max(0.001f, firstReversalExpectedTrials);
        laterReversalExpectedTrials = Mathf.Max(0.001f, laterReversalExpectedTrials);
        maxPartialReversalProgress = Mathf.Clamp(maxPartialReversalProgress, 0.0f, 0.99f);
    }

    private void Start()
    {
        EnsureReferences();
        CreatePracticeSpecs();
        if (enableResumeFromSnapshot && !string.IsNullOrWhiteSpace(resumeSnapshotPath))
        {
            if (TryPrepareResumeFromSnapshot(out var resumeError))
            {
                return;
            }

            _latestStatus = resumeError;
            Debug.LogError(resumeError);
            autdController?.SetStimulusActive(false);
            referenceCurve?.SetVisible(false);
            SetState(Experiment1StaircaseTrialState.Aborted);
            return;
        }

        if (startWithParticipantRegistration)
        {
            EnterParticipantRegistration();
        }
        else
        {
            InitializeMainSession();
            if (_state != Experiment1StaircaseTrialState.Aborted)
            {
                EnterPracticeOrMainInstructions();
            }
        }
    }

    private void Update()
    {
        EnsureReferences();

        if (uiController != null && uiController.HandleViewModeToggleInput())
        {
            ApplyLayout();
            RefreshUi();
        }

        if (_state != Experiment1StaircaseTrialState.Finished &&
            _state != Experiment1StaircaseTrialState.Aborted &&
            IsUndoKeyDown())
        {
            UndoLastResponse();
            return;
        }

        if (_state != Experiment1StaircaseTrialState.Finished &&
            _state != Experiment1StaircaseTrialState.Aborted &&
            Input.GetKeyDown(KeyCode.Escape))
        {
            AbortExperiment("Esc pressed");
            return;
        }

        switch (_state)
        {
            case Experiment1StaircaseTrialState.ParticipantRegistration:
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    ConfirmRegistration();
                }
                break;
            case Experiment1StaircaseTrialState.PracticeInstruction:
                if (IsPracticeBeginKeyDown())
                {
                    StartPracticeStimulus();
                }
                break;
            case Experiment1StaircaseTrialState.PracticeStimulus:
                HandleResponseSelectionInput();
                HandlePracticeConfirmationInput();
                break;
            case Experiment1StaircaseTrialState.PracticeFinished:
                EnterHeadphoneInstruction();
                break;
            case Experiment1StaircaseTrialState.HeadphoneInstruction:
                if (IsProgressionKeyDown())
                {
                    EnterMainExperimentInstruction();
                }
                break;
            case Experiment1StaircaseTrialState.MainExperimentInstruction:
                if (IsProgressionKeyDown())
                {
                    EnterMainExperiment();
                }
                break;
            case Experiment1StaircaseTrialState.ResumeConfirmation:
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    ConfirmResumeAndContinue();
                }
                break;
            case Experiment1StaircaseTrialState.BreakInstruction:
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    ResumeAfterBreak();
                }
                break;
            case Experiment1StaircaseTrialState.TrialReady:
                if (IsProgressionKeyDown())
                {
                    StartCurrentTrial();
                }
                break;
            case Experiment1StaircaseTrialState.StimulusActive:
                HandleResponseSelectionInput();
                HandleResponseConfirmationInput();
                break;
            case Experiment1StaircaseTrialState.InterTrial:
                if (Time.realtimeSinceStartup >= _interTrialUntilRealtime)
                {
                    SelectNextTrackAndEnterReady("Next track ready");
                }
                break;
        }

        RefreshUi();
    }

    private void InitializeMainSession()
    {
        if (_sessionInitialized)
        {
            return;
        }

        _sessionInitialized = true;
        participantId = ResolveParticipantId();
        _tracks.Clear();
        _randomizationPlan = null;

        if (useRandomizationMaster)
        {
            if (Experiment1StaircaseRandomization.LoadForParticipant(
                    participantId,
                    out _randomizationPlan,
                    out var randomizationMessage,
                    randomizationRelativePath))
            {
                randomSeed = _randomizationPlan.RandomSeed;
                _tracks.AddRange(_randomizationPlan.CreateTracks());
                _latestStatus = randomizationMessage;
            }
            else
            {
                _latestStatus = randomizationMessage;
                if (!allowFallbackRandomizationForDebug)
                {
                    autdController?.SetStimulusActive(false);
                    referenceCurve?.SetVisible(false);
                    SetState(Experiment1StaircaseTrialState.Aborted);
                    return;
                }
            }
        }

        if (_tracks.Count == 0)
        {
            randomSeed = ResolveRandomSeed();
            _tracks.AddRange(Experiment1StaircaseDefaults.CreateDefaultTracks(randomSeed));
            _latestStatus = $"Fallback debug randomization generated {_tracks.Count} tracks";
        }

        _currentStage = 0;
        _stageCursor = 0;
        _activeStageOrderIndex = 0;
        _nextGlobalTrialIndex = 1;
        _selectedResponse = Experiment1StaircaseResponse.None;
        _selectedResponseCode = string.Empty;
        _selectedResponseKey = string.Empty;
        _undoSnapshot = null;
        _undoAvailable = false;
        _lastConfirmedGlobalTrialIndex = 0;
        _lastConfirmedTrackId = 0;
        _lastSaveStatus = string.Empty;
        _mainExperimentStarted = false;
        _completedBreakStages.Clear();
        _breakCompletedStage = -1;
        _resumeSummaryText = string.Empty;
        _resumedFromCsvPath = string.Empty;
        _resumedFromSnapshotPath = string.Empty;
        _lastResumeSnapshotPath = string.Empty;
        _lastResponseCode = string.Empty;
        _lastDirectionBeforeResponse = string.Empty;
        _lastDirectionAfterResponse = string.Empty;

        autdController?.SetStimulusActive(false);
        referenceCurve?.SetVisible(false);
    }

    private void CreatePracticeSpecs()
    {
        var practice3X = Mathf.Log(70.0f / Experiment1StaircaseDefaults.DisplayRadiusMinMm) /
                         Mathf.Log(Experiment1StaircaseDefaults.DisplayRadiusMaxMm / Experiment1StaircaseDefaults.DisplayRadiusMinMm);

        _practiceSpecs = new[]
        {
            new PracticeSpec
            {
                PracticeIndex = 1,
                InstructionText = "In this experiment, you will compare the curvature of the bump you feel with the curvature shown on the screen.\n\nPress [S] to start.",
                Condition = new Experiment1Condition(-201, Experiment1Method.Position, 40.0f, Mathf.PI * 0.5f, Experiment1StartType.HighStart),
                VisualX = 0.0f,
            },
            new PracticeSpec
            {
                PracticeIndex = 2,
                InstructionText = "The width of the tactile bump may change, and the curvature shown on the screen may also change.\n\nPlease do not focus on the width. Focus only on the curvature when you answer.\n\nPress [S] to start.",
                Condition = new Experiment1Condition(-202, Experiment1Method.Position, 20.0f, Mathf.PI * 0.5f, Experiment1StartType.LowStart),
                VisualX = 1.0f,
            },
            new PracticeSpec
            {
                PracticeIndex = 3,
                InstructionText = "Different types of tactile bumps may appear, and some screen curvatures may be difficult to judge.\n\nPlease do not spend too long deciding. Choose the answer that feels closer.\n\nPress [S] to start.",
                Condition = new Experiment1Condition(-203, Experiment1Method.Strength, 20.0f, Mathf.PI * 0.5f, Experiment1StartType.HighStart),
                VisualX = practice3X,
            },
        };
    }

    private void EnterParticipantRegistration()
    {
        _sessionInitialized = false;
        _mainExperimentStarted = false;
        _activeTrack = null;
        _activePractice = null;
        _selectedResponse = Experiment1StaircaseResponse.None;
        _selectedResponseCode = string.Empty;
        _selectedResponseKey = string.Empty;
        _latestStatus = "Participant registration";
        autdController?.SetStimulusActive(false);
        referenceCurve?.SetVisible(false);
        uiController?.SetRegistrationInitialValue(participantNumber);
        uiController?.SetRegistrationError(string.Empty);
        SetState(Experiment1StaircaseTrialState.ParticipantRegistration);
    }

    private void ConfirmRegistration()
    {
        if (uiController != null &&
            !uiController.TryGetRegistrationParticipantNumber(out participantNumber, out var registrationError))
        {
            _latestStatus = registrationError;
            uiController.SetRegistrationError(registrationError);
            RefreshUi();
            return;
        }

        participantNumber = Mathf.Clamp(participantNumber, 1, 20);
        participantId = ResolveParticipantId();
        sessionId = "S001";
        uiController?.SetRegistrationError(string.Empty);
        InitializeMainSession();

        if (_state == Experiment1StaircaseTrialState.Aborted)
        {
            return;
        }

        EnterPracticeOrMainInstructions();
    }

    private void EnterPracticeOrMainInstructions()
    {
        if (enablePracticeFlow && _practiceSpecs != null && _practiceSpecs.Length > 0)
        {
            EnterPracticeInstruction(0);
            return;
        }

        EnterHeadphoneInstruction();
    }

    private void EnterPracticeInstruction(int practiceIndex)
    {
        if (_practiceSpecs == null || practiceIndex < 0 || practiceIndex >= _practiceSpecs.Length)
        {
            SetState(Experiment1StaircaseTrialState.PracticeFinished);
            return;
        }

        _currentPracticeIndex = practiceIndex;
        _activePractice = _practiceSpecs[practiceIndex];
        _activeTrack = null;
        _selectedResponse = Experiment1StaircaseResponse.None;
        _selectedResponseCode = string.Empty;
        _selectedResponseKey = string.Empty;
        ApplyPracticePresentation(true);
        autdController?.SetStimulusActive(false);
        _latestStatus = $"Practice {_activePractice.PracticeIndex} instruction";
        SetState(Experiment1StaircaseTrialState.PracticeInstruction);
    }

    private void StartPracticeStimulus()
    {
        if (_activePractice == null)
        {
            EnterPracticeInstruction(_currentPracticeIndex);
            return;
        }

        ApplyPracticePresentation(true);
        referenceCurve?.BeginResponse();
        _selectedResponse = Experiment1StaircaseResponse.None;
        _selectedResponseCode = string.Empty;
        _selectedResponseKey = string.Empty;
        autdController?.SetStimulusActive(true);
        _latestStatus = $"Practice {_activePractice.PracticeIndex} stimulus";
        SetState(Experiment1StaircaseTrialState.PracticeStimulus);
    }

    private void HandlePracticeConfirmationInput()
    {
        if (!Input.GetKeyDown(KeyCode.Return) && !Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            return;
        }

        if (_selectedResponse == Experiment1StaircaseResponse.None)
        {
            _latestStatus = "Select C/Keypad7 or F/Keypad4 before pressing Enter";
            return;
        }

        CompletePractice();
    }

    private void CompletePractice()
    {
        autdController?.SetStimulusActive(false);
        referenceCurve?.SetVisible(false);

        var nextPracticeIndex = _currentPracticeIndex + 1;
        if (_practiceSpecs != null && nextPracticeIndex < _practiceSpecs.Length)
        {
            EnterPracticeInstruction(nextPracticeIndex);
            return;
        }

        _activePractice = null;
        _selectedResponse = Experiment1StaircaseResponse.None;
        _selectedResponseCode = string.Empty;
        _selectedResponseKey = string.Empty;
        SetState(Experiment1StaircaseTrialState.PracticeFinished);
    }

    private void ApplyPracticePresentation(bool referenceVisible)
    {
        if (_activePractice == null)
        {
            return;
        }

        manager?.ApplyCondition(_activePractice.Condition);
        if (referenceCurve != null)
        {
            referenceCurve.SetNormalizedLogRadiusX(_activePractice.VisualX);
            referenceCurve.SetVisible(referenceVisible);
        }
    }

    private void EnterHeadphoneInstruction()
    {
        _activePractice = null;
        _activeTrack = null;
        _selectedResponse = Experiment1StaircaseResponse.None;
        _selectedResponseCode = string.Empty;
        _selectedResponseKey = string.Empty;
        autdController?.SetStimulusActive(false);
        referenceCurve?.SetVisible(false);
        _latestStatus = "Headphone instruction";
        SetState(Experiment1StaircaseTrialState.HeadphoneInstruction);
    }

    private void EnterMainExperimentInstruction()
    {
        autdController?.SetStimulusActive(false);
        referenceCurve?.SetVisible(false);
        _latestStatus = "Main experiment instruction";
        SetState(Experiment1StaircaseTrialState.MainExperimentInstruction);
    }

    private void EnterMainExperiment()
    {
        if (!_sessionInitialized)
        {
            InitializeMainSession();
        }

        if (_state == Experiment1StaircaseTrialState.Aborted)
        {
            return;
        }

        if (!_mainExperimentStarted)
        {
            _mainExperimentStarted = true;
            logger?.Open(participantId, sessionId);
            _lastSaveStatus = string.IsNullOrEmpty(logger?.LastLogPath) ? string.Empty : "Opened main CSV";
        }

        SelectNextTrackAndEnterReady("Main experiment started");
    }

    private bool TryPrepareResumeFromSnapshot(out string error)
    {
        error = string.Empty;
        participantId = ResolveParticipantId();
        sessionId = "S001";

        if (!TryRestoreResumeSnapshot(resumeSnapshotPath, out error))
        {
            return false;
        }

        if (logger != null)
        {
            logger.Open(participantId, sessionId, "resume");
            _lastSaveStatus = string.IsNullOrEmpty(logger.LastLogPath) ? string.Empty : "Opened resume CSV";
        }

        _mainExperimentStarted = true;
        LogResumeRow();
        WriteResumeSnapshot("ResumeRow", Experiment1StaircaseTrialState.ResumeConfirmation);
        autdController?.SetStimulusActive(false);
        referenceCurve?.SetVisible(false);
        SetState(Experiment1StaircaseTrialState.ResumeConfirmation);
        return true;
    }

    private void ConfirmResumeAndContinue()
    {
        autdController?.SetStimulusActive(false);
        _selectedResponse = Experiment1StaircaseResponse.None;
        _selectedResponseCode = string.Empty;
        _selectedResponseKey = string.Empty;
        _undoSnapshot = null;
        _undoAvailable = false;

        if (AreAllTracksFinished())
        {
            FinishExperiment();
            return;
        }

        if (ShouldReuseRestoredActiveTrack())
        {
            ApplyActiveTrackPresentation(true);
            _latestStatus = "Resume confirmed";
            SetState(Experiment1StaircaseTrialState.TrialReady);
            WriteResumeSnapshot("ResumeConfirmed", Experiment1StaircaseTrialState.TrialReady);
            return;
        }

        SelectNextTrackAndEnterReady("Resume confirmed");
        WriteResumeSnapshot("ResumeConfirmed", _state);
    }

    private bool ShouldReuseRestoredActiveTrack()
    {
        if (_activeTrack == null || !IsTrackEligibleForStage(_activeTrack, _currentStage))
        {
            return false;
        }

        return _restoredSnapshotState == Experiment1StaircaseTrialState.TrialReady ||
               _restoredSnapshotState == Experiment1StaircaseTrialState.StimulusActive ||
               _restoredSnapshotState == Experiment1StaircaseTrialState.Aborted;
    }

    private bool TryRestoreResumeSnapshot(string snapshotPathValue, out string error)
    {
        error = string.Empty;
        if (!TryResolveProjectRelativePath(snapshotPathValue, out var resolvedPath, out error))
        {
            return false;
        }

        if (string.IsNullOrEmpty(resolvedPath) || !File.Exists(resolvedPath))
        {
            error = $"Resume failed: snapshot file not found. path={resolvedPath}";
            return false;
        }

        Experiment1StaircaseResumeSnapshot snapshot;
        try
        {
            snapshot = JsonUtility.FromJson<Experiment1StaircaseResumeSnapshot>(
                File.ReadAllText(resolvedPath, new UTF8Encoding(false)));
        }
        catch (Exception ex)
        {
            error = $"Resume failed: JSON parse error. {ex.Message}";
            return false;
        }

        if (!ValidateResumeSnapshot(snapshot, resolvedPath, out error))
        {
            return false;
        }

        if (!Experiment1StaircaseRandomization.LoadForParticipant(
                snapshot.ParticipantId,
                out _randomizationPlan,
                out var randomizationMessage,
                randomizationRelativePath))
        {
            error = $"Resume failed: {randomizationMessage}";
            return false;
        }

        participantId = snapshot.ParticipantId;
        sessionId = snapshot.SessionId;
        randomSeed = snapshot.RandomSeed;
        _tracks.Clear();
        for (var i = 0; i < snapshot.Tracks.Count; i++)
        {
            _tracks.Add(snapshot.Tracks[i].ToTrack());
        }

        _currentStage = Mathf.Clamp(snapshot.CurrentStage, 0, Experiment1StaircaseDefaults.TargetReversals - 1);
        _stageCursor = Mathf.Max(0, snapshot.StageCursor);
        _activeStageOrderIndex = Mathf.Max(0, snapshot.StageOrderIndex);
        _nextGlobalTrialIndex = Mathf.Max(1, snapshot.GlobalTrialIndex);
        _completedBreakStages.Clear();
        if (snapshot.CompletedBreakStages != null)
        {
            for (var i = 0; i < snapshot.CompletedBreakStages.Count; i++)
            {
                var stage = snapshot.CompletedBreakStages[i];
                if (stage >= 0 && stage <= 3 && !_completedBreakStages.Contains(stage))
                {
                    _completedBreakStages.Add(stage);
                }
            }

            _completedBreakStages.Sort();
        }

        _activeTrack = FindTrackById(snapshot.ActiveTrackId);
        _activePractice = null;
        _currentPracticeIndex = 0;
        _selectedResponse = Experiment1StaircaseResponse.None;
        _selectedResponseCode = string.Empty;
        _selectedResponseKey = string.Empty;
        _undoSnapshot = null;
        _undoAvailable = false;
        _lastConfirmedGlobalTrialIndex = 0;
        _lastConfirmedTrackId = 0;
        _trialStartRealtime = 0.0f;
        _trialStartTime = string.Empty;
        _breakCompletedStage = -1;
        _sessionInitialized = true;
        _mainExperimentStarted = true;
        _restoredSnapshotState = snapshot.CurrentState;
        _resumedFromCsvPath = !string.IsNullOrWhiteSpace(snapshot.CurrentCsvPath)
            ? snapshot.CurrentCsvPath
            : RuntimeCsvPathForResumeSnapshot(resolvedPath);
        _resumedFromSnapshotPath = resolvedPath;
        _lastResumeSnapshotPath = resolvedPath;
        _resumeSummaryText = BuildResumeSummaryText(snapshot, resolvedPath, _resumedFromCsvPath);
        _latestStatus = $"Resume snapshot loaded from {resolvedPath}";
        return true;
    }

    private bool ValidateResumeSnapshot(Experiment1StaircaseResumeSnapshot snapshot, string resolvedPath, out string error)
    {
        error = string.Empty;
        if (snapshot == null)
        {
            error = "Resume failed: snapshot is empty or invalid.";
            return false;
        }

        if (snapshot.SchemaVersion != 2)
        {
            error = $"Resume failed: unsupported schemaVersion={snapshot.SchemaVersion}.";
            return false;
        }

        if (!string.Equals(snapshot.ExperimentName, "Experiment1_OneCurveCurvature_Staircase", StringComparison.Ordinal))
        {
            error = $"Resume failed: experimentName mismatch. snapshot={snapshot.ExperimentName}.";
            return false;
        }

        if (!string.Equals(snapshot.StaircaseProfileVersion, Experiment1StaircaseDefaults.StaircaseProfileVersion, StringComparison.Ordinal))
        {
            error = $"Resume failed: staircaseProfileVersion mismatch. snapshot={snapshot.StaircaseProfileVersion}.";
            return false;
        }

        if (!string.Equals(snapshot.VisualRangeProfile, Experiment1StaircaseDefaults.VisualRangeProfile, StringComparison.Ordinal))
        {
            error = $"Resume failed: visualRangeProfile mismatch. snapshot={snapshot.VisualRangeProfile}.";
            return false;
        }

        if (!Approximately(snapshot.RDisplayMinMm, Experiment1StaircaseDefaults.DisplayRadiusMinMm) ||
            !Approximately(snapshot.RDisplayMaxMm, Experiment1StaircaseDefaults.DisplayRadiusMaxMm) ||
            !Approximately(snapshot.LowStartRDisplayMm, Experiment1StaircaseDefaults.LowStartRDisplayMm))
        {
            error = "Resume failed: visual display range mismatch.";
            return false;
        }

        if (snapshot.EndpointCensorFinishThreshold != Experiment1StaircaseDefaults.EndpointCensorFinishThreshold)
        {
            error = $"Resume failed: endpointCensorFinishThreshold mismatch. snapshot={snapshot.EndpointCensorFinishThreshold}.";
            return false;
        }

        var expectedParticipantId = ResolveParticipantId();
        if (!string.Equals(snapshot.ParticipantId, expectedParticipantId, StringComparison.OrdinalIgnoreCase))
        {
            error = $"Resume failed: participantId mismatch. snapshot={snapshot.ParticipantId}, scene={expectedParticipantId}.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(snapshot.SessionId))
        {
            error = "Resume failed: sessionId is empty.";
            return false;
        }

        if (!string.Equals(snapshot.SessionId, sessionId, StringComparison.OrdinalIgnoreCase))
        {
            error = $"Resume failed: sessionId mismatch. snapshot={snapshot.SessionId}, scene={sessionId}.";
            return false;
        }

        var randomizationPath = RandomizationCsvPath();
        if (!File.Exists(randomizationPath))
        {
            error = $"Resume failed: randomization CSV not found. path={randomizationPath}";
            return false;
        }

        var currentIdentifier = RandomizationCsvIdentifier(randomizationPath);
        if (string.IsNullOrEmpty(snapshot.RandomizationCsvIdentifier) ||
            !string.Equals(snapshot.RandomizationCsvIdentifier, currentIdentifier, StringComparison.Ordinal))
        {
            error = "Resume failed: randomization CSV identifier mismatch.";
            return false;
        }

        if (snapshot.Tracks == null || snapshot.Tracks.Count != 36)
        {
            error = $"Resume failed: tracks count must be 36. path={resolvedPath}";
            return false;
        }

        var ids = new HashSet<int>();
        for (var i = 0; i < snapshot.Tracks.Count; i++)
        {
            var trackSnapshot = snapshot.Tracks[i];
            var trackId = trackSnapshot != null ? trackSnapshot.TrackId : 0;
            if (trackId <= 0 || !ids.Add(trackId))
            {
                error = $"Resume failed: track ids must be unique positive values. duplicateOrInvalid={trackId}.";
                return false;
            }

            if (!Approximately(trackSnapshot.RDisplayMinMm, Experiment1StaircaseDefaults.DisplayRadiusMinMm) ||
                !Approximately(trackSnapshot.RDisplayMaxMm, Experiment1StaircaseDefaults.DisplayRadiusMaxMm) ||
                !Approximately(trackSnapshot.LowStartRDisplayMm, Experiment1StaircaseDefaults.LowStartRDisplayMm))
            {
                error = $"Resume failed: track visual display range mismatch. trackId={trackId}.";
                return false;
            }
        }

        if (snapshot.CurrentStage < 0 || snapshot.CurrentStage >= Experiment1StaircaseDefaults.TargetReversals)
        {
            error = $"Resume failed: currentStage out of range. currentStage={snapshot.CurrentStage}.";
            return false;
        }

        if (snapshot.GlobalTrialIndex < 1)
        {
            error = $"Resume failed: globalTrialIndex is invalid. globalTrialIndex={snapshot.GlobalTrialIndex}.";
            return false;
        }

        return true;
    }

    private string BuildResumeSummaryText(Experiment1StaircaseResumeSnapshot snapshot, string snapshotPath, string previousCsvPath)
    {
        var progressPercent = Mathf.RoundToInt(Mathf.Clamp01(snapshot.ApproxProgressPercent) * 100.0f);
        return "Resume detected\n\n"
            + $"Participant: {snapshot.ParticipantId}\n"
            + $"Session: {snapshot.SessionId}\n"
            + $"Current stage: {snapshot.CurrentStage}\n"
            + $"Global trial index: {snapshot.GlobalTrialIndex}\n"
            + $"Progress: {progressPercent}%\n\n"
            + "Previous CSV:\n"
            + $"{previousCsvPath}\n\n"
            + "Snapshot:\n"
            + $"{snapshotPath}\n\n"
            + "Press [Space] to resume.\n"
            + "Press [Esc] to cancel.";
    }

    private string ResolveParticipantId()
    {
        if (useParticipantNumber)
        {
            participantNumber = Mathf.Clamp(participantNumber, 1, 20);
            return $"P{participantNumber:000}";
        }

        return string.IsNullOrWhiteSpace(participantId) ? "P001" : participantId.Trim();
    }

    private int ResolveRandomSeed()
    {
        if (!generateSeedOnStart || randomSeed != 0)
        {
            return randomSeed;
        }

        return (int)(DateTime.Now.Ticks & 0x7fffffff);
    }

    private bool SelectNextTrackAndEnterReady(string status)
    {
        autdController?.SetStimulusActive(false);

        if (AreAllTracksFinished())
        {
            FinishExperiment();
            return false;
        }

        if (_tracks.Count == 0)
        {
            _latestStatus = "No staircase tracks are available";
            SetState(Experiment1StaircaseTrialState.Aborted);
            return false;
        }

        if (ShouldEnterStageBreak())
        {
            EnterBreakInstruction(_currentStage);
            return false;
        }

        if (!EnsureStageHasEligibleTrack())
        {
            FinishExperiment();
            return false;
        }

        var stageRows = _randomizationPlan != null
            ? _randomizationPlan.GetStageRows(_currentStage)
            : null;
        var candidateCount = stageRows != null && stageRows.Count > 0 ? stageRows.Count : _tracks.Count;

        for (var i = 0; i < candidateCount; i++)
        {
            var index = _stageCursor % candidateCount;
            _stageCursor++;

            Experiment1StaircaseTrack candidate;
            var stageOrderIndex = index + 1;
            if (stageRows != null && stageRows.Count > 0)
            {
                var row = stageRows[index];
                candidate = FindTrackById(row.TrackId);
                stageOrderIndex = row.StageOrderIndex;
            }
            else
            {
                candidate = _tracks[index];
            }

            if (IsTrackEligibleForStage(candidate, _currentStage))
            {
                _activeTrack = candidate;
                _activeStageOrderIndex = stageOrderIndex;
                _selectedResponse = Experiment1StaircaseResponse.None;
                _selectedResponseCode = string.Empty;
                _selectedResponseKey = string.Empty;
                _trialStartRealtime = 0.0f;
                _trialStartTime = string.Empty;
                _latestStatus = $"{(status ?? "Trial ready")} Stage {_currentStage}, order {_activeStageOrderIndex}.";
                ApplyActiveTrackPresentation(true);
                SetState(Experiment1StaircaseTrialState.TrialReady);
                return true;
            }
        }

        FinishExperiment();
        return false;
    }

    private void ApplyActiveTrackPresentation(bool referenceVisible)
    {
        if (_activeTrack == null)
        {
            return;
        }

        manager?.ApplyCondition(_activeTrack.ToCondition());

        if (referenceCurve != null)
        {
            referenceCurve.SetNormalizedLogRadiusX(_activeTrack.CurrentX);
            referenceCurve.SetVisible(referenceVisible);
        }
    }

    private void StartCurrentTrial()
    {
        if (_activeTrack == null)
        {
            SelectNextTrackAndEnterReady("Selected track was missing");
            return;
        }

        ApplyActiveTrackPresentation(true);
        referenceCurve?.BeginResponse();
        _selectedResponse = Experiment1StaircaseResponse.None;
        _trialStartRealtime = Time.realtimeSinceStartup;
        _trialStartTime = TimestampForCsv();
        autdController?.SetStimulusActive(true);
        _latestStatus = "Stimulus active";
        SetState(Experiment1StaircaseTrialState.StimulusActive);
    }

    private void HandleResponseSelectionInput()
    {
        if (Input.GetKeyDown(KeyCode.Keypad4))
        {
            SetSelectedResponse(Experiment1StaircaseResponse.VisualFlatterThanTactile, "Keypad4");
        }
        else if (Input.GetKeyDown(KeyCode.Keypad7))
        {
            SetSelectedResponse(Experiment1StaircaseResponse.VisualMoreCurvedThanTactile, "Keypad7");
        }
        else if (Input.GetKeyDown(KeyCode.F))
        {
            SetSelectedResponse(Experiment1StaircaseResponse.VisualFlatterThanTactile, "F");
        }
        else if (Input.GetKeyDown(KeyCode.C))
        {
            SetSelectedResponse(Experiment1StaircaseResponse.VisualMoreCurvedThanTactile, "C");
        }
        else if (allowLegacyNumericResponseKeysForDebug &&
                 (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)))
        {
            SetSelectedResponse(Experiment1StaircaseResponse.VisualFlatterThanTactile, "Legacy1");
        }
        else if (allowLegacyNumericResponseKeysForDebug &&
                 (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)))
        {
            SetSelectedResponse(Experiment1StaircaseResponse.VisualMoreCurvedThanTactile, "Legacy2");
        }
    }

    private void SetSelectedResponse(Experiment1StaircaseResponse response, string responseKey)
    {
        _selectedResponse = response;
        _selectedResponseCode = Experiment1StaircaseTrack.ResponseCode(response);
        _selectedResponseKey = responseKey;
        _latestStatus = $"Selected response {_selectedResponseCode}";
    }

    private void HandleResponseConfirmationInput()
    {
        if (!Input.GetKeyDown(KeyCode.Return) && !Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            return;
        }

        if (_selectedResponse == Experiment1StaircaseResponse.None)
        {
            _latestStatus = "Select C/Keypad7 or F/Keypad4 before pressing Enter";
            return;
        }

        ConfirmSelectedResponse();
    }

    private void ConfirmSelectedResponse()
    {
        if (_activeTrack == null)
        {
            _latestStatus = "No active track at response confirmation";
            SelectNextTrackAndEnterReady(_latestStatus);
            return;
        }

        SetState(Experiment1StaircaseTrialState.ResponseConfirmed);
        var track = _activeTrack;
        var stageAtResponse = _currentStage;
        var stageOrderAtResponse = _activeStageOrderIndex;
        var responseCode = string.IsNullOrEmpty(_selectedResponseCode)
            ? Experiment1StaircaseTrack.ResponseCode(_selectedResponse)
            : _selectedResponseCode;
        var responseKey = string.IsNullOrEmpty(_selectedResponseKey) ? responseCode : _selectedResponseKey;
        var undoSnapshot = CaptureUndoSnapshot(track.TrackId);
        var trialStart = string.IsNullOrEmpty(_trialStartTime) ? TimestampForCsv() : _trialStartTime;
        var trialEnd = TimestampForCsv();
        var responseTimeSec = _trialStartRealtime > 0.0f
            ? Math.Max(0.0, Time.realtimeSinceStartup - _trialStartRealtime)
            : 0.0;

        var result = track.ApplyResponse(_selectedResponse);
        track.TotalResponseCountForTrack++;
        track.LastResponseCode = responseCode;
        track.LastDirectionAfterResponse = result.DirectionAfterResponse;
        track.LastUpdatedGlobalTrialIndex = _nextGlobalTrialIndex;
        _lastResponseCode = responseCode;
        _lastDirectionBeforeResponse = result.DirectionBeforeResponse.ToString();
        _lastDirectionAfterResponse = result.DirectionAfterResponse.ToString();
        autdController?.SetStimulusActive(false);
        referenceCurve?.SetVisible(false);

        logger?.AppendTrial(new Experiment1StaircaseCsvRow
        {
            RowType = "Trial",
            ParticipantId = participantId,
            SessionId = sessionId,
            RandomSeed = randomSeed,
            GlobalTrialIndex = _nextGlobalTrialIndex,
            CurrentStage = stageAtResponse,
            StageOrderIndex = stageOrderAtResponse,
            TrackOrderId = track.TrackOrderId,
            TrackId = track.TrackId,
            ConditionId = track.ConditionId,
            Method = track.Method.ToString(),
            StimulusWidthMm = track.StimulusWidthMm,
            ThetaMaxDeg = track.ThetaMaxDeg,
            ThetaMaxRad = track.ThetaMaxRad,
            StartType = track.StartType.ToString(),
            XBeforeResponse = result.XBeforeResponse,
            RDisplayBeforeResponseMm = result.RDisplayBeforeResponseMm,
            MatchedVisualCurvatureBeforeResponse = result.MatchedVisualCurvatureBeforeResponse,
            ResponseCode = responseCode,
            ResponseKey = responseKey,
            ResponseLabel = Experiment1StaircaseTrack.ResponseLabel(_selectedResponse),
            DirectionBeforeResponse = result.DirectionBeforeResponse.ToString(),
            DirectionAfterResponse = result.DirectionAfterResponse.ToString(),
            XAfterResponse = result.XAfterResponse,
            RDisplayAfterResponseMm = result.RDisplayAfterResponseMm,
            MatchedVisualCurvatureAfterResponse = result.MatchedVisualCurvatureAfterResponse,
            StepX = result.StepX,
            IsReversal = result.IsReversal,
            ReversalCount = result.ReversalCount,
            ReversalXsSoFar = result.ReversalXsSoFar,
            ReversalRDisplayMmSoFar = result.ReversalRDisplayMmSoFar,
            TrackState = result.TrackState.ToString(),
            FinishReason = result.FinishReason.ToString(),
            TrackPSEX = result.TrackPSEX,
            TrackPSERDisplayMm = result.TrackPSERDisplayMm,
            TrackPSEMatchedVisualCurvature = result.TrackPSEMatchedVisualCurvature,
            IsCensored = result.IsCensored,
            CensorType = result.CensorType,
            ConsecutiveEndpointClampCount = result.ConsecutiveEndpointClampCount,
            LastEndpointClampType = result.LastEndpointClampType,
            TrackPSEIsCensored = result.TrackPSEIsCensored,
            TrackPSECensorDirection = result.TrackPSECensorDirection,
            TrialStartTime = trialStart,
            TrialEndTime = trialEnd,
            ResponseTimeSec = responseTimeSec,
            Aborted = false,
            UndoTargetGlobalTrialIndex = 0,
            UndoTargetTrackId = 0,
            ActualLoopRate = autdController != null ? autdController.ActualLoopRate : 0.0f,
            ActualEnqueueRate = autdController != null ? autdController.ActualEnqueueRate : 0.0f,
            EffectiveLmFrequencyHz = autdController != null ? autdController.EffectiveLmFrequencyHz : 0.0f,
            QueuedFocusSends = autdController != null ? autdController.QueuedFocusSends : 0,
            FaultedFocusSends = autdController != null ? autdController.FaultedFocusSends : 0,
        });
        _lastSaveStatus = $"Saved Trial row {_nextGlobalTrialIndex}";

        _latestStatus = result.IsReversal
            ? $"Response recorded. Reversal {result.ReversalCount}/5."
            : "Response recorded.";
        _undoSnapshot = undoSnapshot;
        _undoAvailable = true;
        _lastConfirmedGlobalTrialIndex = _nextGlobalTrialIndex;
        _lastConfirmedTrackId = track.TrackId;
        _nextGlobalTrialIndex++;

        if (AreAllTracksFinished())
        {
            FinishExperiment();
            return;
        }

        _interTrialUntilRealtime = Time.realtimeSinceStartup + Mathf.Max(0.0f, interTrialDelaySec);
        SetState(Experiment1StaircaseTrialState.InterTrial);
        WriteResumeSnapshot("TrialConfirmed", Experiment1StaircaseTrialState.InterTrial);
    }

    private void FinishExperiment()
    {
        autdController?.SetStimulusActive(false);
        referenceCurve?.SetVisible(false);
        _selectedResponse = Experiment1StaircaseResponse.None;
        _latestStatus = "All staircase tracks finished";
        SetState(Experiment1StaircaseTrialState.Finished);
        WriteResumeSnapshot("Finished", Experiment1StaircaseTrialState.Finished);
    }

    private void AbortExperiment(string reason)
    {
        var trialEnd = TimestampForCsv();
        var responseTimeSec = _trialStartRealtime > 0.0f
            ? Math.Max(0.0, Time.realtimeSinceStartup - _trialStartRealtime)
            : 0.0;
        autdController?.SetStimulusActive(false);
        referenceCurve?.SetVisible(false);
        logger?.AppendTrial(CreateAbortRow(reason, trialEnd, responseTimeSec));
        _lastSaveStatus = "Saved Abort row";
        _latestStatus = $"Aborted: {reason}";
        SetState(Experiment1StaircaseTrialState.Aborted);
        WriteResumeSnapshot("Abort", Experiment1StaircaseTrialState.Aborted);
    }

    private void UndoLastResponse()
    {
        if (!_undoAvailable || _undoSnapshot == null)
        {
            _latestStatus = "No confirmed response available to undo";
            RefreshUi();
            return;
        }

        if (_state == Experiment1StaircaseTrialState.StimulusActive)
        {
            _latestStatus = "Stop or finish the active trial before undo";
            RefreshUi();
            return;
        }

        autdController?.SetStimulusActive(false);
        referenceCurve?.SetVisible(false);

        var undoTargetGlobalTrialIndex = _lastConfirmedGlobalTrialIndex;
        var undoTargetTrackId = _lastConfirmedTrackId;

        RestoreUndoSnapshot(_undoSnapshot);
        logger?.AppendTrial(CreateUndoRow(undoTargetGlobalTrialIndex, undoTargetTrackId));
        _lastSaveStatus = $"Saved Undo row for trial {undoTargetGlobalTrialIndex}";

        _undoAvailable = false;
        _undoSnapshot = null;
        _lastConfirmedGlobalTrialIndex = 0;
        _lastConfirmedTrackId = 0;
        _selectedResponse = Experiment1StaircaseResponse.None;
        _selectedResponseCode = string.Empty;
        _selectedResponseKey = string.Empty;
        _trialStartRealtime = 0.0f;
        _trialStartTime = string.Empty;
        _latestStatus = $"Undo completed. Redo trial {undoTargetGlobalTrialIndex}.";

        ApplyActiveTrackPresentation(true);
        SetState(Experiment1StaircaseTrialState.TrialReady);
        WriteResumeSnapshot("Undo", Experiment1StaircaseTrialState.TrialReady);
    }

    private void SetState(Experiment1StaircaseTrialState nextState)
    {
        _state = nextState;
        ApplyLayout();
        RefreshUi();
    }

    private void ApplyLayout()
    {
        if (uiController == null)
        {
            return;
        }

        var viewMode = uiController.ViewMode;
        var registrationActive = _state == Experiment1StaircaseTrialState.ParticipantRegistration;
        var practiceActive = IsPracticeState(_state);

        referenceCurve?.SetPracticeParticipantLayoutActive(practiceActive);
        referenceCurve?.SetViewMode(viewMode);

        if (sceneLayout != null)
        {
            sceneLayout.SetRegistrationLayoutActive(registrationActive);
            sceneLayout.SetPracticeParticipantLayoutActive(practiceActive);
            sceneLayout.SetViewMode(viewMode);
        }
    }

    private void RefreshUi()
    {
        if (uiController == null)
        {
            return;
        }

        CalculateProgress(out var completedProgressUnits, out var totalProgressUnits, out var progressPercent);
        uiController.SetDebugOverlayVisible(showDebugOverlay && uiController.ViewMode == Experiment1ViewMode.Experimenter);
        uiController.SetTrialPresentation(
            _state,
            _activeTrack,
            _nextGlobalTrialIndex,
            _currentStage,
            _activeStageOrderIndex,
            CountFinishedTracks(),
            _tracks.Count,
            _selectedResponse,
            _selectedResponseCode,
            _activePractice != null ? _activePractice.PracticeIndex : 0,
            _activePractice != null ? _activePractice.InstructionText : string.Empty,
            completedProgressUnits,
            totalProgressUnits,
            progressPercent,
            _resumeSummaryText,
            _latestStatus);
        uiController.SetDebugText(BuildDebugText());
    }

    private string BuildDebugText()
    {
        CalculateProgress(out var completedProgressUnits, out var totalProgressUnits, out var progressPercent);
        var builder = new StringBuilder(2048);
        builder.AppendLine("Experiment1 staircase 2AFC");
        builder.AppendLine($"participantId: {participantId}");
        builder.AppendLine($"sessionId: {sessionId}");
        builder.AppendLine($"randomSeed: {randomSeed}");
        builder.AppendLine($"state: {_state}");
        builder.AppendLine($"latestStatus: {_latestStatus}");
        builder.AppendLine($"lastSaveStatus: {_lastSaveStatus}");
        builder.AppendLine($"globalTrialIndex: {_nextGlobalTrialIndex}");
        builder.AppendLine($"currentStage: {_currentStage}");
        builder.AppendLine($"stageOrderIndex: {_activeStageOrderIndex}");
        builder.AppendLine($"trackOrderId: {(_activeTrack != null ? _activeTrack.TrackOrderId : 0)}");
        builder.AppendLine($"trackCount: {_tracks.Count}");
        builder.AppendLine($"finishedTracks: {CountFinishedTracks()}");
        builder.AppendLine($"approxProgressPercent: {progressPercent * 100.0f:F1}");
        builder.AppendLine($"completedProgressUnits / totalProgressUnits: {completedProgressUnits:F2} / {totalProgressUnits:F0}");
        builder.AppendLine($"selectedResponseCode: {_selectedResponseCode}");
        builder.AppendLine($"selectedResponseKey: {_selectedResponseKey}");
        builder.AppendLine($"selectedResponseLabel: {Experiment1StaircaseTrack.ResponseLabel(_selectedResponse)}");
        builder.AppendLine($"selectedDirection: {SelectedDirectionText()}");
        builder.AppendLine($"lastResponseCode: {EmptyAsDash(_lastResponseCode)}");
        builder.AppendLine($"lastDirectionAfterResponse: {EmptyAsDash(_lastDirectionAfterResponse)}");
        builder.AppendLine($"directionBeforeResponse: {EmptyAsDash(_lastDirectionBeforeResponse)}");
        builder.AppendLine($"directionAfterResponse: {EmptyAsDash(_lastDirectionAfterResponse)}");
        builder.AppendLine($"completedBreakStages: {CompletedBreakStagesText()}");
        builder.AppendLine($"lastResumeSnapshotPath: {EmptyAsDash(_lastResumeSnapshotPath)}");
        builder.AppendLine($"resumedFromCsvPath: {EmptyAsDash(_resumedFromCsvPath)}");
        builder.AppendLine($"resumedFromSnapshotPath: {EmptyAsDash(_resumedFromSnapshotPath)}");
        builder.AppendLine($"undoAvailable: {_undoAvailable}");
        builder.AppendLine();

        if (_activeTrack != null)
        {
            builder.AppendLine("Active track");
            builder.AppendLine($"trackId: {_activeTrack.TrackId}");
            builder.AppendLine($"conditionId: {_activeTrack.ConditionId}");
            builder.AppendLine($"method: {_activeTrack.Method}");
            builder.AppendLine($"W: {_activeTrack.StimulusWidthMm:F1} mm");
            builder.AppendLine($"thetaMaxDeg: {_activeTrack.ThetaMaxDeg:F1}");
            builder.AppendLine($"startType: {_activeTrack.StartType}");
            builder.AppendLine($"currentX: {_activeTrack.CurrentX:F6}");
            builder.AppendLine($"R_display_mm: {_activeTrack.RDisplayMm:F6}");
            builder.AppendLine($"matchedVisualCurvature: {_activeTrack.MatchedVisualCurvature:F9}");
            builder.AppendLine($"previousDirection: {_activeTrack.PreviousDirection}");
            builder.AppendLine($"currentDirection: {_activeTrack.PreviousDirection}");
            builder.AppendLine($"recommendedKey: {RecommendedKeyText(_activeTrack)}");
            builder.AppendLine($"recommendedReason: {RecommendedReasonText(_activeTrack)}");
            builder.AppendLine($"currentStepX: {_activeTrack.CurrentStepX:F6}");
            builder.AppendLine($"reversalCount: {_activeTrack.ReversalCount}");
            builder.AppendLine($"trialsSinceLastReversal: {_activeTrack.TrialsSinceLastReversal}");
            builder.AppendLine($"totalResponseCountForTrack: {_activeTrack.TotalResponseCountForTrack}");
            builder.AppendLine($"trackLastResponseCode: {EmptyAsDash(_activeTrack.LastResponseCode)}");
            builder.AppendLine($"trackLastDirectionAfterResponse: {_activeTrack.LastDirectionAfterResponse}");
            builder.AppendLine($"trackLastUpdatedGlobalTrialIndex: {_activeTrack.LastUpdatedGlobalTrialIndex}");
            builder.AppendLine($"reversalXs: {_activeTrack.ReversalXsText()}");
            builder.AppendLine($"trackState: {_activeTrack.TrackState}");
            builder.AppendLine($"finishReason: {_activeTrack.FinishReason}");
            builder.AppendLine($"trackPSEX: {FormatMaybeNaN(_activeTrack.TrackPSEX)}");
            builder.AppendLine($"trackPSERDisplayMm: {FormatMaybeNaN(_activeTrack.TrackPSERDisplayMm)}");
            builder.AppendLine($"trackPSEMatchedVisualCurvature: {FormatMaybeNaN(_activeTrack.TrackPSEMatchedVisualCurvature)}");
            builder.AppendLine($"isCensored: {_activeTrack.IsCensored}");
            builder.AppendLine($"censorType: {EmptyAsDash(_activeTrack.CensorType)}");
            builder.AppendLine($"consecutiveEndpointClampCount: {_activeTrack.ConsecutiveEndpointClampCount}");
            builder.AppendLine($"lastEndpointClampType: {EmptyAsDash(_activeTrack.LastEndpointClampType)}");
            builder.AppendLine($"trackPSEIsCensored: {_activeTrack.TrackPSEIsCensored}");
            builder.AppendLine($"trackPSECensorDirection: {EmptyAsDash(_activeTrack.TrackPSECensorDirection)}");
        }

        builder.AppendLine();
        builder.AppendLine("Controls");
        builder.AppendLine("Registration: Space = confirm participant number");
        builder.AppendLine("Practice/instruction/trial ready: Keypad0 = continue/start (participant label [S])");
        builder.AppendLine("Resume confirmation / break: Space = resume");
        builder.AppendLine($"legacy S start key enabled: {allowLegacySStartKeyForDebug}");
        builder.AppendLine("Keypad7 / C = C, visual more curved than tactile, IncreaseX");
        builder.AppendLine("Keypad4 / F = F, visual flatter than tactile, DecreaseX");
        builder.AppendLine("Enter = confirm selected response");
        builder.AppendLine("Backspace / U = undo last confirmed response");
        builder.AppendLine("Esc = abort and stop stimulus");
        builder.AppendLine($"legacy 1/2 keys enabled: {allowLegacyNumericResponseKeysForDebug}");
        builder.AppendLine("Up / Down are intentionally unused in the main staircase flow.");
        builder.AppendLine();

        if (autdController != null)
        {
            builder.AppendLine("AUTD");
            builder.AppendLine($"AUTDReady: {autdController.IsAutdReady}");
            builder.AppendLine($"stimulusActive: {autdController.IsStimulusActive}");
            builder.AppendLine($"preset: {autdController.PresetName}");
            builder.AppendLine($"sendMode: {autdController.SendModeName}");
            builder.AppendLine($"noAwaitBackend: {autdController.NoAwaitBackend}");
            builder.AppendLine($"requestedPointRate: {autdController.RequestedPointRate:F1} Hz");
            builder.AppendLine($"actualLoopRate: {autdController.ActualLoopRate:F1} Hz");
            builder.AppendLine($"actualEnqueueRate: {autdController.ActualEnqueueRate:F1} Hz");
            builder.AppendLine($"effectiveLmFrequencyHz: {autdController.EffectiveLmFrequencyHz:F3} Hz");
            builder.AppendLine($"queuedFocusSends: {autdController.QueuedFocusSends}");
            builder.AppendLine($"faultedFocusSends: {autdController.FaultedFocusSends}");
        }

        if (logger != null)
        {
            builder.AppendLine();
            builder.AppendLine($"loggerPath: {logger.LastLogPath}");
        }

        return builder.ToString();
    }

    private bool EnsureStageHasEligibleTrack()
    {
        while (_currentStage < Experiment1StaircaseDefaults.TargetReversals)
        {
            if (HasEligibleTrackForStage(_currentStage))
            {
                return true;
            }

            _currentStage++;
            _stageCursor = 0;
        }

        return false;
    }

    private bool ShouldEnterStageBreak()
    {
        if (_currentStage >= 0 &&
            _currentStage <= 3 &&
            !_completedBreakStages.Contains(_currentStage) &&
            !HasEligibleTrackForStage(_currentStage))
        {
            return true;
        }

        return false;
    }

    private void EnterBreakInstruction(int completedStage)
    {
        autdController?.SetStimulusActive(false);
        referenceCurve?.SetVisible(false);
        _breakCompletedStage = completedStage;
        if (!_completedBreakStages.Contains(completedStage))
        {
            _completedBreakStages.Add(completedStage);
            _completedBreakStages.Sort();
        }

        _latestStatus = $"Short break after Stage {completedStage}";
        LogBreakRow(completedStage);
        WriteResumeSnapshot($"BreakAfterStage{completedStage}", Experiment1StaircaseTrialState.BreakInstruction);
        SetState(Experiment1StaircaseTrialState.BreakInstruction);
    }

    private void ResumeAfterBreak()
    {
        autdController?.SetStimulusActive(false);
        referenceCurve?.SetVisible(false);
        _latestStatus = $"Resuming after Stage {_breakCompletedStage} break";
        _breakCompletedStage = -1;
        if (SelectNextTrackAndEnterReady(_latestStatus))
        {
            WriteResumeSnapshot("BreakResume", Experiment1StaircaseTrialState.TrialReady);
        }
    }

    private bool HasEligibleTrackForStage(int stageIndex)
    {
        for (var i = 0; i < _tracks.Count; i++)
        {
            if (IsTrackEligibleForStage(_tracks[i], stageIndex))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsTrackEligibleForStage(Experiment1StaircaseTrack track, int stageIndex)
    {
        return track != null &&
               !track.IsFinished &&
               track.ReversalCount < stageIndex + 1;
    }

    private void CalculateProgress(out float completedProgressUnits, out float totalProgressUnits, out float progressPercent)
    {
        totalProgressUnits = Mathf.Max(1, _tracks.Count * Experiment1StaircaseDefaults.TargetReversals);
        completedProgressUnits = 0.0f;

        for (var i = 0; i < _tracks.Count; i++)
        {
            var track = _tracks[i];
            if (track == null)
            {
                continue;
            }

            if (track.IsFinished)
            {
                completedProgressUnits += Experiment1StaircaseDefaults.TargetReversals;
                continue;
            }

            var expectedTrials = track.ReversalCount == 0
                ? firstReversalExpectedTrials
                : laterReversalExpectedTrials;
            var partialProgress = Mathf.Min(
                maxPartialReversalProgress,
                track.TrialsSinceLastReversal / Mathf.Max(0.001f, expectedTrials));
            completedProgressUnits += Mathf.Min(
                Experiment1StaircaseDefaults.TargetReversals,
                track.ReversalCount + partialProgress);
        }

        progressPercent = Mathf.Clamp01(completedProgressUnits / totalProgressUnits);
    }

    private Experiment1StaircaseTrack FindTrackById(int trackId)
    {
        for (var i = 0; i < _tracks.Count; i++)
        {
            if (_tracks[i] != null && _tracks[i].TrackId == trackId)
            {
                return _tracks[i];
            }
        }

        return null;
    }

    private UndoSnapshot CaptureUndoSnapshot(int activeTrackId)
    {
        return new UndoSnapshot
        {
            Tracks = CloneTracks(),
            ActiveTrackId = activeTrackId,
            CurrentStage = _currentStage,
            StageCursor = _stageCursor,
            ActiveStageOrderIndex = _activeStageOrderIndex,
            NextGlobalTrialIndex = _nextGlobalTrialIndex,
            CompletedBreakStages = new List<int>(_completedBreakStages),
        };
    }

    private List<Experiment1StaircaseTrack> CloneTracks()
    {
        var clones = new List<Experiment1StaircaseTrack>(_tracks.Count);
        for (var i = 0; i < _tracks.Count; i++)
        {
            clones.Add(_tracks[i] != null ? _tracks[i].DeepCopy() : null);
        }

        return clones;
    }

    private void RestoreUndoSnapshot(UndoSnapshot snapshot)
    {
        _tracks.Clear();
        if (snapshot.Tracks != null)
        {
            for (var i = 0; i < snapshot.Tracks.Count; i++)
            {
                _tracks.Add(snapshot.Tracks[i] != null ? snapshot.Tracks[i].DeepCopy() : null);
            }
        }

        _currentStage = snapshot.CurrentStage;
        _stageCursor = snapshot.StageCursor;
        _activeStageOrderIndex = snapshot.ActiveStageOrderIndex;
        _nextGlobalTrialIndex = snapshot.NextGlobalTrialIndex;
        _completedBreakStages.Clear();
        if (snapshot.CompletedBreakStages != null)
        {
            _completedBreakStages.AddRange(snapshot.CompletedBreakStages);
            _completedBreakStages.Sort();
        }

        _breakCompletedStage = -1;
        _activeTrack = FindTrackById(snapshot.ActiveTrackId);
    }

    private void LogResumeRow()
    {
        var row = CreateCommonRow("Resume", _activeTrack);
        CalculateProgress(out var completedProgressUnits, out var totalProgressUnits, out var progressPercent);
        var timestamp = TimestampForCsv();
        row.GlobalTrialIndex = _nextGlobalTrialIndex;
        row.TrialStartTime = timestamp;
        row.TrialEndTime = timestamp;
        row.CensorType = "Resume"
            + $";approxProgressPercent={progressPercent.ToString("G9", CultureInfo.InvariantCulture)}"
            + $";completedProgressUnits={completedProgressUnits.ToString("G9", CultureInfo.InvariantCulture)}"
            + $";totalProgressUnits={totalProgressUnits.ToString("G9", CultureInfo.InvariantCulture)}"
            + $";resumedFromCsvPath={_resumedFromCsvPath}"
            + $";resumedFromSnapshotPath={_resumedFromSnapshotPath}";
        logger?.AppendTrial(row);
        _lastSaveStatus = "Saved Resume row";
    }

    private void LogBreakRow(int completedStage)
    {
        var row = CreateCommonRow("Break", _activeTrack);
        CalculateProgress(out var completedProgressUnits, out var totalProgressUnits, out var progressPercent);
        var timestamp = TimestampForCsv();
        row.GlobalTrialIndex = _nextGlobalTrialIndex;
        row.CurrentStage = completedStage;
        row.TrialStartTime = timestamp;
        row.TrialEndTime = timestamp;
        row.CensorType = "Break"
            + $";completedStage={completedStage.ToString(CultureInfo.InvariantCulture)}"
            + $";approxProgressPercent={progressPercent.ToString("G9", CultureInfo.InvariantCulture)}"
            + $";completedProgressUnits={completedProgressUnits.ToString("G9", CultureInfo.InvariantCulture)}"
            + $";totalProgressUnits={totalProgressUnits.ToString("G9", CultureInfo.InvariantCulture)}";
        logger?.AppendTrial(row);
        _lastSaveStatus = $"Saved Break row after Stage {completedStage}";
    }

    private void WriteResumeSnapshot(string reason, Experiment1StaircaseTrialState snapshotState)
    {
        if (logger == null ||
            string.IsNullOrEmpty(logger.LastLogPath) ||
            !_mainExperimentStarted)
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
            File.WriteAllText(snapshotPath, JsonUtility.ToJson(snapshot, true), new UTF8Encoding(false));
            _lastResumeSnapshotPath = snapshotPath;
        }
        catch (Exception ex)
        {
            _latestStatus = $"Resume snapshot write failed: {ex.Message}";
        }
    }

    private Experiment1StaircaseResumeSnapshot CaptureResumeSnapshot(string reason, Experiment1StaircaseTrialState snapshotState)
    {
        CalculateProgress(out var completedProgressUnits, out var totalProgressUnits, out var progressPercent);
        var snapshot = new Experiment1StaircaseResumeSnapshot
        {
            SchemaVersion = 2,
            StaircaseProfileVersion = Experiment1StaircaseDefaults.StaircaseProfileVersion,
            VisualRangeProfile = Experiment1StaircaseDefaults.VisualRangeProfile,
            RDisplayMinMm = Experiment1StaircaseDefaults.DisplayRadiusMinMm,
            RDisplayMaxMm = Experiment1StaircaseDefaults.DisplayRadiusMaxMm,
            LowStartRDisplayMm = Experiment1StaircaseDefaults.LowStartRDisplayMm,
            EndpointCensorFinishThreshold = Experiment1StaircaseDefaults.EndpointCensorFinishThreshold,
            ParticipantId = participantId,
            SessionId = sessionId,
            RandomSeed = randomSeed,
            CurrentState = snapshotState,
            CurrentStage = _currentStage,
            StageOrderIndex = _activeStageOrderIndex,
            StageCursor = _stageCursor,
            GlobalTrialIndex = _nextGlobalTrialIndex,
            ActiveTrackId = _activeTrack != null ? _activeTrack.TrackId : 0,
            SelectedResponseCode = _selectedResponseCode,
            SelectedResponseKey = _selectedResponseKey,
            SelectedResponseLabel = Experiment1StaircaseTrack.ResponseLabel(_selectedResponse),
            ApproxProgressPercent = progressPercent,
            CompletedProgressUnits = completedProgressUnits,
            TotalProgressUnits = totalProgressUnits,
            RandomizationCsvPath = RandomizationCsvPath(),
            RandomizationCsvIdentifier = RandomizationCsvIdentifier(RandomizationCsvPath()),
            CurrentCsvPath = logger != null ? logger.LastLogPath : string.Empty,
            ResumedFromCsvPath = _resumedFromCsvPath,
            ResumedFromSnapshotPath = _resumedFromSnapshotPath,
            SavedAt = TimestampForCsv(),
            SnapshotReason = reason,
        };

        snapshot.CompletedBreakStages.AddRange(_completedBreakStages);
        for (var i = 0; i < _tracks.Count; i++)
        {
            if (_tracks[i] != null)
            {
                snapshot.Tracks.Add(Experiment1StaircaseTrackResumeSnapshot.Capture(_tracks[i]));
            }
        }

        return snapshot;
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

    private Experiment1StaircaseCsvRow CreateUndoRow(int undoTargetGlobalTrialIndex, int undoTargetTrackId)
    {
        var track = FindTrackById(undoTargetTrackId) ?? _activeTrack;
        var row = CreateCommonRow("Undo", track);
        row.GlobalTrialIndex = undoTargetGlobalTrialIndex;
        row.UndoTargetGlobalTrialIndex = undoTargetGlobalTrialIndex;
        row.UndoTargetTrackId = undoTargetTrackId;
        row.TrialEndTime = TimestampForCsv();
        row.ResponseTimeSec = 0.0;
        return row;
    }

    private Experiment1StaircaseCsvRow CreateAbortRow(string reason, string trialEnd, double responseTimeSec)
    {
        var row = CreateCommonRow("Abort", _activeTrack);
        row.GlobalTrialIndex = _nextGlobalTrialIndex;
        row.TrialStartTime = string.IsNullOrEmpty(_trialStartTime) ? string.Empty : _trialStartTime;
        row.TrialEndTime = trialEnd;
        row.ResponseTimeSec = responseTimeSec;
        row.Aborted = true;
        row.TrackState = Experiment1StaircaseTrackState.Aborted.ToString();
        row.FinishReason = Experiment1StaircaseFinishReason.Aborted.ToString();
        row.CensorType = string.IsNullOrEmpty(reason) ? "Abort" : $"Abort:{reason}";
        return row;
    }

    private Experiment1StaircaseCsvRow CreateCommonRow(string rowType, Experiment1StaircaseTrack track)
    {
        return new Experiment1StaircaseCsvRow
        {
            RowType = rowType,
            ParticipantId = participantId,
            SessionId = sessionId,
            RandomSeed = randomSeed,
            GlobalTrialIndex = _nextGlobalTrialIndex,
            CurrentStage = _currentStage,
            StageOrderIndex = _activeStageOrderIndex,
            TrackOrderId = track != null ? track.TrackOrderId : 0,
            TrackId = track != null ? track.TrackId : 0,
            ConditionId = track != null ? track.ConditionId : 0,
            Method = track != null ? track.Method.ToString() : string.Empty,
            StimulusWidthMm = track != null ? track.StimulusWidthMm : 0.0f,
            ThetaMaxDeg = track != null ? track.ThetaMaxDeg : 0.0f,
            ThetaMaxRad = track != null ? track.ThetaMaxRad : 0.0f,
            StartType = track != null ? track.StartType.ToString() : string.Empty,
            XBeforeResponse = track != null ? track.CurrentX : 0.0f,
            RDisplayBeforeResponseMm = track != null ? track.RDisplayMm : 0.0f,
            MatchedVisualCurvatureBeforeResponse = track != null ? track.MatchedVisualCurvature : 0.0f,
            ResponseCode = string.Empty,
            ResponseKey = string.Empty,
            ResponseLabel = string.Empty,
            DirectionBeforeResponse = track != null ? track.PreviousDirection.ToString() : Experiment1StaircaseDirection.None.ToString(),
            DirectionAfterResponse = Experiment1StaircaseDirection.None.ToString(),
            XAfterResponse = track != null ? track.CurrentX : 0.0f,
            RDisplayAfterResponseMm = track != null ? track.RDisplayMm : 0.0f,
            MatchedVisualCurvatureAfterResponse = track != null ? track.MatchedVisualCurvature : 0.0f,
            StepX = track != null ? track.CurrentStepX : 0.0f,
            IsReversal = false,
            ReversalCount = track != null ? track.ReversalCount : 0,
            ReversalXsSoFar = track != null ? track.ReversalXsText() : string.Empty,
            ReversalRDisplayMmSoFar = track != null ? track.ReversalRDisplayMmText() : string.Empty,
            TrackState = track != null ? track.TrackState.ToString() : string.Empty,
            FinishReason = track != null ? track.FinishReason.ToString() : string.Empty,
            TrackPSEX = track != null ? track.TrackPSEX : float.NaN,
            TrackPSERDisplayMm = track != null ? track.TrackPSERDisplayMm : float.NaN,
            TrackPSEMatchedVisualCurvature = track != null ? track.TrackPSEMatchedVisualCurvature : float.NaN,
            IsCensored = track != null && track.IsCensored,
            CensorType = track != null ? track.CensorType : "None",
            ConsecutiveEndpointClampCount = track != null ? track.ConsecutiveEndpointClampCount : 0,
            LastEndpointClampType = track != null ? track.LastEndpointClampType : "None",
            TrackPSEIsCensored = track != null && track.TrackPSEIsCensored,
            TrackPSECensorDirection = track != null ? track.TrackPSECensorDirection : "None",
            TrialStartTime = string.Empty,
            TrialEndTime = string.Empty,
            ResponseTimeSec = 0.0,
            Aborted = false,
            UndoTargetGlobalTrialIndex = 0,
            UndoTargetTrackId = 0,
            ActualLoopRate = autdController != null ? autdController.ActualLoopRate : 0.0f,
            ActualEnqueueRate = autdController != null ? autdController.ActualEnqueueRate : 0.0f,
            EffectiveLmFrequencyHz = autdController != null ? autdController.EffectiveLmFrequencyHz : 0.0f,
            QueuedFocusSends = autdController != null ? autdController.QueuedFocusSends : 0,
            FaultedFocusSends = autdController != null ? autdController.FaultedFocusSends : 0,
        };
    }

    private static string RecommendedKeyText(Experiment1StaircaseTrack track)
    {
        if (track == null)
        {
            return "recommended: either";
        }

        if (track.CurrentX <= 0.0001f)
        {
            return "x = 0 -> recommended inward key: C / Keypad7";
        }

        if (track.CurrentX >= 0.9999f)
        {
            return "x = 1 -> recommended inward key: F / Keypad4";
        }

        switch (track.PreviousDirection)
        {
            case Experiment1StaircaseDirection.IncreaseX:
                return "Previous IncreaseX -> press F / Keypad4";
            case Experiment1StaircaseDirection.DecreaseX:
                return "Previous DecreaseX -> press C / Keypad7";
            case Experiment1StaircaseDirection.None:
            default:
                return "Previous None -> no opposite yet";
        }
    }

    private static string RecommendedReasonText(Experiment1StaircaseTrack track)
    {
        if (track == null)
        {
            return "No active track";
        }

        if (track.CurrentX <= 0.0001f)
        {
            return "Endpoint note: x = 0, inward key is C / Keypad7";
        }

        if (track.CurrentX >= 0.9999f)
        {
            return "Endpoint note: x = 1, inward key is F / Keypad4";
        }

        switch (track.PreviousDirection)
        {
            case Experiment1StaircaseDirection.IncreaseX:
                return "Previous direction was IncreaseX, so the opposite key is F / Keypad4";
            case Experiment1StaircaseDirection.DecreaseX:
                return "Previous direction was DecreaseX, so the opposite key is C / Keypad7";
            case Experiment1StaircaseDirection.None:
            default:
                return "No previous direction yet";
        }
    }

    private int CountFinishedTracks()
    {
        var count = 0;
        for (var i = 0; i < _tracks.Count; i++)
        {
            if (_tracks[i] != null && _tracks[i].IsFinished)
            {
                count++;
            }
        }

        return count;
    }

    private bool AreAllTracksFinished()
    {
        if (_tracks.Count == 0)
        {
            return false;
        }

        for (var i = 0; i < _tracks.Count; i++)
        {
            if (_tracks[i] != null && _tracks[i].IsActive)
            {
                return false;
            }
        }

        return true;
    }

    private bool IsPracticeBeginKeyDown()
    {
        return IsProgressionKeyDown();
    }

    private bool IsProgressionKeyDown()
    {
        return Input.GetKeyDown(KeyCode.Keypad0) ||
               (allowLegacySStartKeyForDebug && Input.GetKeyDown(KeyCode.S));
    }

    private static bool IsUndoKeyDown()
    {
        return Input.GetKeyDown(KeyCode.Backspace) ||
               Input.GetKeyDown(KeyCode.U);
    }

    private static string TimestampForCsv()
    {
        return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string FormatMaybeNaN(float value)
    {
        return float.IsNaN(value)
            ? "NaN"
            : value.ToString("G9", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static bool Approximately(float a, float b)
    {
        return Mathf.Abs(a - b) <= 0.0001f;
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
        catch (Exception ex)
        {
            error = $"Resume failed: invalid snapshot path. {ex.Message}";
            return false;
        }
    }

    private static string SanitizeInspectorPath(string value)
    {
        var sanitized = (value ?? string.Empty).Trim();

        if (sanitized.StartsWith("file:///", StringComparison.OrdinalIgnoreCase))
        {
            sanitized = sanitized.Substring("file:///".Length);
        }
        else if (sanitized.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
        {
            sanitized = sanitized.Substring("file://".Length);
        }

        sanitized = sanitized.Trim();
        if (sanitized.Length >= 3 &&
            sanitized[0] == '/' &&
            char.IsLetter(sanitized[1]) &&
            sanitized[2] == ':')
        {
            sanitized = sanitized.Substring(1);
        }

        while (sanitized.Length >= 2 &&
               ((sanitized[0] == '"' && sanitized[sanitized.Length - 1] == '"') ||
                (sanitized[0] == '\'' && sanitized[sanitized.Length - 1] == '\'') ||
                (sanitized[0] == '`' && sanitized[sanitized.Length - 1] == '`')))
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

    private string RandomizationCsvPath()
    {
        return Path.Combine(Application.streamingAssetsPath, randomizationRelativePath);
    }

    private static string RuntimeCsvPathForResumeSnapshot(string snapshotPath)
    {
        if (string.IsNullOrWhiteSpace(snapshotPath))
        {
            return string.Empty;
        }

        var directory = Path.GetDirectoryName(snapshotPath);
        var name = Path.GetFileNameWithoutExtension(snapshotPath);
        if (name.EndsWith(".resume", StringComparison.OrdinalIgnoreCase))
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
        if (string.IsNullOrEmpty(csvPath) || !File.Exists(csvPath))
        {
            return string.Empty;
        }

        using (var sha = SHA256.Create())
        {
            var bytes = sha.ComputeHash(File.ReadAllBytes(csvPath));
            var builder = new StringBuilder(bytes.Length * 2);
            for (var i = 0; i < bytes.Length; i++)
            {
                builder.Append(bytes[i].ToString("x2", CultureInfo.InvariantCulture));
            }

            return builder.ToString();
        }
    }

    private string SelectedDirectionText()
    {
        if (_selectedResponse == Experiment1StaircaseResponse.None)
        {
            return "-";
        }

        return Experiment1StaircaseTrack.DirectionForResponse(_selectedResponse).ToString();
    }

    private string CompletedBreakStagesText()
    {
        if (_completedBreakStages.Count == 0)
        {
            return "-";
        }

        var parts = new string[_completedBreakStages.Count];
        for (var i = 0; i < _completedBreakStages.Count; i++)
        {
            parts[i] = _completedBreakStages[i].ToString(CultureInfo.InvariantCulture);
        }

        return string.Join(",", parts);
    }

    private static string EmptyAsDash(string value)
    {
        return string.IsNullOrEmpty(value) ? "-" : value;
    }

    private static bool IsPracticeState(Experiment1StaircaseTrialState state)
    {
        return state == Experiment1StaircaseTrialState.PracticeInstruction ||
               state == Experiment1StaircaseTrialState.PracticeStimulus ||
               state == Experiment1StaircaseTrialState.PracticeFinished;
    }

    private void EnsureReferences()
    {
        if (manager == null) manager = GetComponent<Experiment1Manager1C2D>() ?? FindObjectOfType<Experiment1Manager1C2D>();
        if (autdController == null) autdController = FindObjectOfType<AUTDController1C2D_Experiment1>();
        if (referenceCurve == null) referenceCurve = GetComponent<Experiment1ReferenceCurveController>() ?? gameObject.AddComponent<Experiment1ReferenceCurveController>();
        if (uiController == null) uiController = GetComponent<Experiment1StaircaseUIController>() ?? gameObject.AddComponent<Experiment1StaircaseUIController>();
        if (logger == null) logger = GetComponent<Experiment1StaircaseLogger>() ?? gameObject.AddComponent<Experiment1StaircaseLogger>();
        if (sceneLayout == null) sceneLayout = GetComponent<Experiment1SceneLayoutController>() ?? FindObjectOfType<Experiment1SceneLayoutController>();
    }
}
