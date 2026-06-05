using System.Text;
using UnityEngine;

public class Experiment2ToHRetestTrialManager : MonoBehaviour
{
    [Header("Default Setup")]
    [SerializeField] private string participantId = "P001";
    [SerializeField] private string sessionId = "S001";
    [SerializeField] private string retestId = "R001";
    [SerializeField] private Experiment2ToHMethod method = Experiment2ToHMethod.Position;
    [SerializeField] private Experiment2ToHRetestThetaChoice thetaChoice = Experiment2ToHRetestThetaChoice.PiOver8;
    [SerializeField] private Experiment2ToHStartType startType = Experiment2ToHStartType.LowStart;
    [SerializeField] private Experiment2ToHRetestReason retestReason = Experiment2ToHRetestReason.CensoredLow;

    [Header("References")]
    [SerializeField] private Experiment2ToHManager2C2D manager;
    [SerializeField] private AUTDController2C2D_Experiment2ToH autdController;
    [SerializeField] private Experiment2ToHRetestUIController uiController;
    [SerializeField] private Experiment2ToHRetestLogger logger;
    [SerializeField] private Experiment2ToHSceneLayoutController sceneLayout;

    [Header("Input")]
    [SerializeField] private KeyCode responseOneKey = KeyCode.Alpha1;
    [SerializeField] private KeyCode responseOneAlternateKey = KeyCode.Keypad6;
    [SerializeField] private KeyCode responseTwoKey = KeyCode.Alpha2;
    [SerializeField] private KeyCode responseTwoAlternateKey = KeyCode.Keypad9;
    [SerializeField] private KeyCode confirmResponseKey = KeyCode.Return;
    [SerializeField] private KeyCode confirmResponseAlternateKey = KeyCode.KeypadEnter;

    private Experiment2ToHRetestState _state = Experiment2ToHRetestState.RetestRegistration;
    private Experiment2ToHRetestSetup _setup;
    private Experiment2ToHTrack _track;
    private Experiment2ToHResponse _selectedResponse = Experiment2ToHResponse.None;
    private string _responseSelectedAt = string.Empty;
    private string _latestStatus = "Retest setup";
    private int _trialIndex;

    private void Awake()
    {
        EnsureReferences();
        _setup = DefaultSetup();
        uiController?.SetInitialSetup(_setup);
    }

    private void Start()
    {
        EnsureReferences();
        EnterRegistration();
    }

    private void Update()
    {
        EnsureReferences();

        if (uiController != null && uiController.HandleViewModeToggleInput())
        {
            ApplyLayout();
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            AbortRetest();
            RefreshUi();
            return;
        }

        switch (_state)
        {
            case Experiment2ToHRetestState.RetestRegistration:
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    ConfirmSetup();
                }
                break;
            case Experiment2ToHRetestState.RetestReady:
                if (IsBeginKeyDown())
                {
                    StartStimulus();
                }
                break;
            case Experiment2ToHRetestState.StimulusActive:
                HandleResponseSelectionInput();
                HandleResponseConfirmationInput();
                break;
        }

        RefreshUi();
    }

    private Experiment2ToHRetestSetup DefaultSetup()
    {
        return Experiment2ToHRetestCondition.NormalizeSetup(new Experiment2ToHRetestSetup
        {
            ParticipantId = participantId,
            SessionId = sessionId,
            RetestId = retestId,
            Method = method,
            ThetaChoice = thetaChoice,
            StartType = startType,
            RetestReason = retestReason,
        });
    }

    private void EnterRegistration()
    {
        autdController?.SetStimulusActive(false);
        logger?.Close();
        _track = null;
        _selectedResponse = Experiment2ToHResponse.None;
        _responseSelectedAt = string.Empty;
        _trialIndex = 0;
        _state = Experiment2ToHRetestState.RetestRegistration;
        _latestStatus = "Waiting for retest setup";
        uiController?.SetSetupError(string.Empty);
        ApplyLayout();
        RefreshUi();
    }

    private void ConfirmSetup()
    {
        if (uiController != null)
        {
            if (!uiController.TryGetSetup(out _setup, out var errorMessage))
            {
                _latestStatus = errorMessage;
                RefreshUi();
                return;
            }
        }
        else
        {
            _setup = DefaultSetup();
        }

        participantId = _setup.ParticipantId;
        sessionId = _setup.SessionId;
        retestId = _setup.RetestId;
        method = _setup.Method;
        thetaChoice = _setup.ThetaChoice;
        startType = _setup.StartType;
        retestReason = _setup.RetestReason;

        _track = Experiment2ToHRetestCondition.CreateTrack(_setup);
        ApplyTrackToManager();
        logger?.Prepare(_setup, _track.ConditionId, _track.StartType);
        _state = Experiment2ToHRetestState.RetestReady;
        _latestStatus = "Retest ready. Press [S] to begin.";
        ApplyLayout();
    }

    private void StartStimulus()
    {
        if (_track == null)
        {
            ConfirmSetup();
            if (_track == null)
            {
                return;
            }
        }

        if (!_track.IsActive)
        {
            FinishRetest("Track is already finished.");
            return;
        }

        ApplyTrackToManager();
        ClearSelectedResponse();
        autdController?.SetStimulusActive(true);
        _state = Experiment2ToHRetestState.StimulusActive;
        _latestStatus = "Retest stimulus ON";
        ApplyLayout();
    }

    private void ConfirmResponse(string confirmedByKey)
    {
        if (_track == null || !_track.IsActive)
        {
            FinishRetest("No active retest track.");
            return;
        }

        if (_selectedResponse == Experiment2ToHResponse.None)
        {
            _latestStatus = "Select One or Two before confirming.";
            return;
        }

        var distanceBefore = _track.CurrentDistanceMm;
        var stepBefore = _track.CurrentStepMm;
        var directionBefore = _track.LastDirection;
        var reversalCountBefore = _track.ReversalCount;
        var selectedResponseBeforeConfirm = _selectedResponse;

        _track.ApplyResponse(selectedResponseBeforeConfirm);
        _trialIndex++;

        var isReversal = _track.ReversalCount > reversalCountBefore;
        var reversalDistance = isReversal && _track.ReversalDistances.Count > 0
            ? _track.ReversalDistances[_track.ReversalDistances.Count - 1]
            : float.NaN;
        var reversalIndex = isReversal ? _track.ReversalCount : 0;

        autdController?.SetStimulusActive(false);
        LogTrial(
            distanceBefore,
            stepBefore,
            directionBefore,
            selectedResponseBeforeConfirm,
            isReversal,
            reversalIndex,
            reversalDistance);

        ClearSelectedResponse();

        if (!_track.IsActive)
        {
            FinishRetest($"Retest finished: {_track.FinishReason}");
            return;
        }

        ApplyTrackToManager();
        _state = Experiment2ToHRetestState.RetestReady;
        _latestStatus = $"Trial {_trialIndex} confirmed by {confirmedByKey}. Press [S] for next trial.";
        ApplyLayout();
    }

    private void LogTrial(
        float distanceBefore,
        float stepBefore,
        Experiment2ToHDirection directionBefore,
        Experiment2ToHResponse response,
        bool isReversal,
        int reversalIndex,
        float reversalDistance)
    {
        if (logger == null || _track == null)
        {
            return;
        }

        logger.LogTrial(new Experiment2ToHRetestCsvRow
        {
            ParticipantId = _setup.ParticipantId,
            SessionId = _setup.SessionId,
            RetestId = _setup.RetestId,
            RetestReason = _setup.RetestReason.ToString(),
            IsRetest = true,
            SourceExperiment = "Experiment2_ToH",
            SourceConditionId = _track.ConditionId,
            SourceStartType = _track.StartType.ToString(),
            ConditionId = _track.ConditionId,
            TrackOrderId = _track.TrackOrderId,
            Method = _track.Method.ToString(),
            ThetaMaxDeg = _track.ThetaMaxDeg,
            ThetaMaxRad = _track.ThetaMaxRad,
            StimulusWidthMm = _track.StimulusWidthMm,
            DerivedRadiusMm = _track.DerivedRadiusMm,
            DerivedHeightMm = _track.DerivedHeightMm,
            DerivedCurvature = _track.DerivedCurvaturePerMm,
            StartType = _track.StartType.ToString(),
            TrialIndex = _trialIndex,
            CurrentDistanceMm = distanceBefore,
            CurrentStepMm = stepBefore,
            DMinMm = _track.DMinMm,
            DMaxMm = _track.DMaxMm,
            Response = response.ToString(),
            ResponseCode = (int)response,
            DirectionBeforeResponse = directionBefore.ToString(),
            DirectionAfterResponse = _track.CurrentDirection.ToString(),
            DistanceAfterResponseMm = _track.CurrentDistanceMm,
            IsReversal = isReversal,
            ReversalCount = _track.ReversalCount,
            ReversalIndex = reversalIndex,
            ReversalDistanceMm = reversalDistance,
            ReversalDistancesSoFar = _track.ReversalDistancesText(),
            BoundaryWarningCount = _track.BoundaryWarningCount,
            TrackState = _track.TrackState.ToString(),
            FinishReason = _track.FinishReason.ToString(),
            TrackThresholdMm = _track.TrackThresholdMm,
            TrackThresholdSourceReversals = _track.TrackThresholdSourceReversals,
            ActualLoopRate = autdController != null ? autdController.ActualLoopRate : 0.0f,
            ActualEnqueueRate = autdController != null ? autdController.ActualEnqueueRate : 0.0f,
            EffectiveLmFrequencyHz = autdController != null ? autdController.EffectiveLmFrequencyHz : 0.0f,
            QueuedFocusSends = autdController != null ? autdController.QueuedFocusSends : 0,
            FaultedFocusSends = autdController != null ? autdController.FaultedFocusSends : 0,
            StimulusActive = autdController != null && autdController.IsStimulusActive,
        });
    }

    private void FinishRetest(string status)
    {
        autdController?.SetStimulusActive(false);
        logger?.Close();
        _state = Experiment2ToHRetestState.Finished;
        _latestStatus = status;
        ApplyLayout();
    }

    private void AbortRetest()
    {
        if (_track != null && _track.IsActive)
        {
            _track.TrackState = Experiment2ToHTrackState.Aborted;
            _track.FinishReason = Experiment2ToHFinishReason.Aborted;
        }

        autdController?.SetStimulusActive(false);
        logger?.Close();
        _state = Experiment2ToHRetestState.Aborted;
        _latestStatus = "Retest aborted by Esc.";
        ApplyLayout();
    }

    private void HandleResponseSelectionInput()
    {
        if (Input.GetKeyDown(responseOneKey) || Input.GetKeyDown(responseOneAlternateKey))
        {
            _selectedResponse = Experiment2ToHResponse.One;
            _responseSelectedAt = Experiment2ToHTime.TimestampForCsv();
            _latestStatus = "Selected One";
        }

        if (Input.GetKeyDown(responseTwoKey) || Input.GetKeyDown(responseTwoAlternateKey))
        {
            _selectedResponse = Experiment2ToHResponse.Two;
            _responseSelectedAt = Experiment2ToHTime.TimestampForCsv();
            _latestStatus = "Selected Two";
        }
    }

    private void HandleResponseConfirmationInput()
    {
        if (Input.GetKeyDown(confirmResponseKey))
        {
            ConfirmResponse(confirmResponseKey.ToString());
        }
        else if (Input.GetKeyDown(confirmResponseAlternateKey))
        {
            ConfirmResponse(confirmResponseAlternateKey.ToString());
        }
    }

    private bool IsBeginKeyDown()
    {
        return Input.GetKeyDown(KeyCode.S)
            || Input.GetKeyDown(KeyCode.Space)
            || Input.GetKeyDown(KeyCode.Keypad0);
    }

    private void ClearSelectedResponse()
    {
        _selectedResponse = Experiment2ToHResponse.None;
        _responseSelectedAt = string.Empty;
    }

    private void ApplyTrackToManager()
    {
        if (_track == null)
        {
            return;
        }

        manager?.ApplyCondition(_track.ToCondition());
    }

    private void ApplyLayout()
    {
        if (sceneLayout == null || uiController == null)
        {
            return;
        }

        sceneLayout.SetRegistrationLayoutActive(_state == Experiment2ToHRetestState.RetestRegistration);
        sceneLayout.SetPracticeParticipantLayoutActive(false);
        sceneLayout.SetViewMode(uiController.ViewMode);
    }

    private void RefreshUi()
    {
        if (uiController == null)
        {
            return;
        }

        uiController.SetRuntimeState(
            _state,
            _setup,
            _selectedResponse,
            _track != null ? _track.ReversalCount : 0,
            Experiment2ToHStaircaseDefaults.TargetReversals,
            _latestStatus,
            BuildDebugText());
    }

    private string BuildDebugText()
    {
        var builder = new StringBuilder(2048);
        builder.AppendLine("Retest mode");
        builder.AppendLine($"participantId: {_setup.ParticipantId}");
        builder.AppendLine($"sessionId: {_setup.SessionId}");
        builder.AppendLine($"retestId: {_setup.RetestId}");
        builder.AppendLine($"retestReason: {_setup.RetestReason}");
        builder.AppendLine($"state: {_state}");
        builder.AppendLine($"latestStatus: {_latestStatus}");
        builder.AppendLine($"selectedResponse: {_selectedResponse}");
        builder.AppendLine($"responseSelectedAt: {_responseSelectedAt}");
        builder.AppendLine();

        if (_track != null)
        {
            builder.AppendLine($"conditionId: {_track.ConditionId}");
            builder.AppendLine($"trackOrderId: {_track.TrackOrderId}");
            builder.AppendLine($"method: {_track.Method}");
            builder.AppendLine($"thetaMaxDeg: {_track.ThetaMaxDeg:F3}");
            builder.AppendLine($"thetaMaxRad: {_track.ThetaMaxRad:F6}");
            builder.AppendLine($"startType: {_track.StartType}");
            builder.AppendLine();
            builder.AppendLine($"currentDistanceMm: {_track.CurrentDistanceMm:F3}");
            builder.AppendLine($"currentStepMm: {_track.CurrentStepMm:F3}");
            builder.AppendLine($"dMinMm: {_track.DMinMm:F3}");
            builder.AppendLine($"dMaxMm: {_track.DMaxMm:F3}");
            builder.AppendLine();
            builder.AppendLine($"lastResponse: {_track.LastResponse}");
            builder.AppendLine($"lastDirection: {_track.LastDirection}");
            builder.AppendLine("fast finish hint: d=0 + Two x2 => CensoredLow; d=56 + One x2 => CensoredHigh");
            builder.AppendLine($"reversalCount: {_track.ReversalCount}");
            builder.AppendLine($"targetReversals: {Experiment2ToHStaircaseDefaults.TargetReversals}");
            builder.AppendLine($"reversalDistances: {_track.ReversalDistancesText()}");
            builder.AppendLine($"boundaryWarningCount: {_track.BoundaryWarningCount}");
            builder.AppendLine($"trackState: {_track.TrackState}");
            builder.AppendLine($"finishReason: {_track.FinishReason}");
            builder.AppendLine($"trackThresholdMm: {FormatMm(_track.TrackThresholdMm)}");
            builder.AppendLine($"trackThresholdSourceReversals: {_track.TrackThresholdSourceReversals}");
        }
        else
        {
            var conditionId = Experiment2ToHRetestCondition.ConditionId(_setup.Method, _setup.ThetaChoice);
            builder.AppendLine($"conditionId: {conditionId}");
            builder.AppendLine($"trackOrderId: {Experiment2ToHRetestCondition.TrackOrderId(conditionId, _setup.StartType)}");
            builder.AppendLine($"method: {_setup.Method}");
            builder.AppendLine($"thetaMaxDeg: {Experiment2ToHRetestCondition.ThetaDegrees(_setup.ThetaChoice):F3}");
            builder.AppendLine($"thetaMaxRad: {Experiment2ToHRetestCondition.ThetaRadians(_setup.ThetaChoice):F6}");
            builder.AppendLine($"startType: {_setup.StartType}");
        }

        builder.AppendLine();
        builder.AppendLine($"CSV path: {(logger != null ? logger.LastLogPath : string.Empty)}");

        if (autdController != null)
        {
            builder.AppendLine();
            builder.AppendLine($"AUTDReady: {autdController.IsAutdReady}");
            builder.AppendLine($"stimulusActive: {autdController.IsStimulusActive}");
            builder.AppendLine($"actualLoopRate: {autdController.ActualLoopRate:F1}");
            builder.AppendLine($"actualEnqueueRate: {autdController.ActualEnqueueRate:F1}");
            builder.AppendLine($"effectiveLmFrequencyHz: {autdController.EffectiveLmFrequencyHz:F3}");
            builder.AppendLine($"queuedFocusSends: {autdController.QueuedFocusSends}");
            builder.AppendLine($"faultedFocusSends: {autdController.FaultedFocusSends}");
            builder.AppendLine($"sendMode: {autdController.SendModeRuntimeDescription}");
            builder.AppendLine($"matchBaseNoAwaitSendBehavior: {autdController.MatchBaseNoAwaitSendBehavior}");
            builder.AppendLine($"sendLockUsedInNoAwait: {autdController.SendLockUsedInNoAwait}");
        }

        return builder.ToString();
    }

    private void EnsureReferences()
    {
        if (manager == null) manager = GetComponent<Experiment2ToHManager2C2D>() ?? FindObjectOfType<Experiment2ToHManager2C2D>();
        if (autdController == null) autdController = FindObjectOfType<AUTDController2C2D_Experiment2ToH>();
        if (uiController == null) uiController = GetComponent<Experiment2ToHRetestUIController>() ?? gameObject.AddComponent<Experiment2ToHRetestUIController>();
        if (logger == null) logger = GetComponent<Experiment2ToHRetestLogger>() ?? gameObject.AddComponent<Experiment2ToHRetestLogger>();
        if (sceneLayout == null) sceneLayout = GetComponent<Experiment2ToHSceneLayoutController>();
    }

    private static string FormatMm(float value)
    {
        return float.IsNaN(value) ? "NaN" : value.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
    }
}
