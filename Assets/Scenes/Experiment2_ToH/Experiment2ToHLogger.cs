using System.IO;
using System.Text;
using UnityEngine;

public class Experiment2ToHLogger : MonoBehaviour
{
    [SerializeField] private string outputFolder = "_outputs/experiment2_toh";
    [SerializeField] private bool includeMethodSpecificColumns = false;

    public string LastLogPath { get; private set; } = string.Empty;
    public bool IncludeMethodSpecificColumns
    {
        get => includeMethodSpecificColumns;
        set => includeMethodSpecificColumns = value;
    }

    public void Prepare(string participantId, string sessionId, string runTag = "")
    {
        var safeParticipant = SanitizeFilePart(participantId);
        var safeSession = SanitizeFilePart(sessionId);
        var safeRunTag = SanitizeFilePart(runTag);
        var tagPart = string.IsNullOrWhiteSpace(runTag) ? string.Empty : $"_{safeRunTag}";
        var timestamp = Experiment2ToHTime.TimestampForFile();
        LastLogPath = Path.Combine(GetProjectRootPath(), outputFolder, $"experiment2_toh_{safeParticipant}_{safeSession}{tagPart}_{timestamp}.csv");

        var directory = Path.GetDirectoryName(LastLogPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(LastLogPath, Experiment2ToHStaircaseCsvRow.HeaderLine(includeMethodSpecificColumns) + "\n", Encoding.UTF8);
    }

    public void LogStaircaseTrial(Experiment2ToHStaircaseCsvRow row)
    {
        if (string.IsNullOrEmpty(LastLogPath))
        {
            Prepare("unknown", "unknown");
        }

        File.AppendAllText(LastLogPath, row.ToCsvLine(includeMethodSpecificColumns) + "\n", Encoding.UTF8);
    }

    public void Close()
    {
        // Rows are written with File.AppendAllText, so there is no persistent stream to close.
    }

    private static string SanitizeFilePart(string value)
    {
        var safe = string.IsNullOrWhiteSpace(value) ? "unknown" : value.Trim();
        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            safe = safe.Replace(invalid, '_');
        }

        return safe;
    }

    private static string GetProjectRootPath()
    {
        var parent = Directory.GetParent(Application.dataPath);
        return parent != null ? parent.FullName : Application.dataPath;
    }
}

public struct Experiment2ToHStaircaseCsvRow
{
    public string ParticipantId;
    public string SessionId;
    public int RandomSeed;
    public bool PracticeMode;
    public string TrialPhase;
    public int PracticeIndex;
    public string PracticeExpectedResponse;
    public string RowType;
    public bool IsUndoRow;
    public int UndoTargetGlobalTrialIndex;
    public int UndoTargetTrackId;
    public string UndoReason;

    public string Timestamp;
    public int GlobalTrialIndex;
    public int CurrentStage;
    public int StageTargetReversal;
    public int StageCandidateCount;
    public string RandomizationCsvPath;
    public bool RandomizationLoaded;
    public int RandomizationStageIndex;
    public int StageOrderIndex;
    public int TrackOrderId;
    public int StageOrderCycle;
    public string TrialStateBeforeConfirm;
    public string TrialStateAfterConfirm;
    public string SelectedResponseBeforeConfirm;
    public string ConfirmedByKey;
    public string ResponseSelectedAt;
    public string ResponseConfirmedAt;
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

    public int SelectedTrackId;
    public int ConditionId;
    public string Method;
    public float ThetaMaxDeg;
    public float ThetaMaxRad;
    public string StartType;
    public float HighStartMm;
    public string StepScheduleType;
    public float StimulusWidthMm;
    public float DerivedRadiusMm;
    public float DerivedHeightMm;
    public float DerivedCurvature;
    public float FingerRadiusMm;
    public float GapMm;
    public float PlaneY;
    public float PlaneZ;

    public float DistanceBeforeResponseMm;
    public float CurrentStepMm;
    public float DMinMm;
    public float DMaxMm;
    public string Response;
    public int ResponseCode;
    public string DirectionBeforeResponse;
    public string DirectionAfterResponse;
    public float DistanceAfterResponseMm;
    public bool IsReversal;
    public int ReversalCount;
    public int ReversalIndex;
    public float ReversalDistanceMm;
    public string ReversalDistancesSoFar;
    public int TrialCountInTrack;
    public int TrialCountInStage;
    public int BoundaryWarningCount;
    public string TrackState;
    public string FinishReason;
    public float TrackThresholdMm;
    public string TrackThresholdSourceReversals;

    public int ActiveTrackCount;
    public int NormalFinishedTrackCount;
    public int CensoredLowCount;
    public int CensoredHighCount;
    public int CensoredTrackCount;

    public float ActualLoopRate;
    public float ActualEnqueueRate;
    public float EffectiveLmFrequencyHz;
    public int QueuedFocusSends;
    public int FaultedFocusSends;
    public bool StimulusActive;

    public static string HeaderLine(bool includeMethodSpecificColumns)
    {
        var guideColumns = includeMethodSpecificColumns
            ? "guideEnabled,countdownSec,guideHalfRangeMm,guideSpeedMmPerSec,guideRoundTrips,endpointPauseSec,hapticFocusSec,movementGuideStartedAt,movementGuideEndedAt,hapticFocusStartedAt,hapticFocusEndedAt,responseStartedAt,"
            : string.Empty;
        var conditionColumns = includeMethodSpecificColumns
            ? "selectedTrackId,conditionId,method,thetaMaxDeg,thetaMaxRad,startType,highStartMm,stimulusWidthMm,derivedRadiusMm,derivedHeightMm,derivedCurvature,fingerRadiusMm,gapMm,planeY,planeZ,"
            : "selectedTrackId,conditionId,method,thetaMaxDeg,thetaMaxRad,startType,stimulusWidthMm,derivedRadiusMm,derivedHeightMm,derivedCurvature,";
        var staircaseColumns = includeMethodSpecificColumns
            ? "distanceBeforeResponseMm,currentStepMm,stepScheduleType,dMinMm,dMaxMm,response,responseCode,directionBeforeResponse,directionAfterResponse,distanceAfterResponseMm,isReversal,reversalCount,reversalIndex,reversalDistanceMm,reversalDistancesSoFar,trialCountInTrack,trialCountInStage,boundaryWarningCount,trackState,finishReason,trackThresholdMm,trackThresholdSourceReversals,"
            : "distanceBeforeResponseMm,currentStepMm,dMinMm,dMaxMm,response,responseCode,directionBeforeResponse,directionAfterResponse,distanceAfterResponseMm,isReversal,reversalCount,reversalIndex,reversalDistanceMm,reversalDistancesSoFar,trialCountInTrack,trialCountInStage,boundaryWarningCount,trackState,finishReason,trackThresholdMm,trackThresholdSourceReversals,";

        return "participantId,sessionId,randomSeed,practiceMode,trialPhase,practiceIndex,practiceExpectedResponse,"
            + "rowType,isUndoRow,undoTargetGlobalTrialIndex,undoTargetTrackId,undoReason,"
            + "timestamp,globalTrialIndex,currentStage,stageTargetReversal,stageCandidateCount,"
            + "randomizationCsvPath,randomizationLoaded,randomizationStageIndex,stageOrderIndex,trackOrderId,stageOrderCycle,"
            + "trialStateBeforeConfirm,trialStateAfterConfirm,selectedResponseBeforeConfirm,confirmedByKey,responseSelectedAt,responseConfirmedAt,"
            + guideColumns
            + conditionColumns
            + staircaseColumns
            + "activeTrackCount,normalFinishedTrackCount,censoredLowCount,censoredHighCount,censoredTrackCount,"
            + "actualLoopRate,actualEnqueueRate,effectiveLmFrequencyHz,queuedFocusSends,faultedFocusSends,stimulusActive";
    }

    public string ToCsvLine()
    {
        return ToCsvLine(false);
    }

    public string ToCsvLine(bool includeMethodSpecificColumns)
    {
        var cells = new System.Collections.Generic.List<string>
        {
            Csv(ParticipantId),
            Csv(SessionId),
            RandomSeed.ToString(System.Globalization.CultureInfo.InvariantCulture),
            PracticeMode ? "1" : "0",
            Csv(TrialPhase),
            PracticeIndex > 0 ? PracticeIndex.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty,
            Csv(PracticeExpectedResponse),
            Csv(string.IsNullOrEmpty(RowType) ? "Trial" : RowType),
            IsUndoRow ? "1" : "0",
            PositiveIntOrEmpty(UndoTargetGlobalTrialIndex),
            PositiveIntOrEmpty(UndoTargetTrackId),
            Csv(UndoReason),
            Csv(Timestamp),
            GlobalTrialIndex.ToString(System.Globalization.CultureInfo.InvariantCulture),
            CurrentStage.ToString(System.Globalization.CultureInfo.InvariantCulture),
            StageTargetReversal.ToString(System.Globalization.CultureInfo.InvariantCulture),
            StageCandidateCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Csv(RandomizationCsvPath),
            RandomizationLoaded ? "1" : "0",
            NonNegativeIntOrEmpty(RandomizationStageIndex),
            PositiveIntOrEmpty(StageOrderIndex),
            PositiveIntOrEmpty(TrackOrderId),
            PositiveIntOrEmpty(StageOrderCycle),
            Csv(TrialStateBeforeConfirm),
            Csv(TrialStateAfterConfirm),
            Csv(SelectedResponseBeforeConfirm),
            Csv(ConfirmedByKey),
            Csv(ResponseSelectedAt),
            Csv(ResponseConfirmedAt),
        };

        if (includeMethodSpecificColumns)
        {
            cells.AddRange(new[]
            {
                GuideEnabled ? "1" : "0",
                FloatOrEmpty(CountdownSec),
                FloatOrEmpty(GuideHalfRangeMm),
                FloatOrEmpty(GuideSpeedMmPerSec),
                FloatOrEmpty(GuideRoundTrips),
                FloatOrEmpty(EndpointPauseSec),
                FloatOrEmpty(HapticFocusSec),
                Csv(MovementGuideStartedAt),
                Csv(MovementGuideEndedAt),
                Csv(HapticFocusStartedAt),
                Csv(HapticFocusEndedAt),
                Csv(ResponseStartedAt),
            });
        }

        cells.AddRange(new[]
        {
            SelectedTrackId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ConditionId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Csv(Method),
            Float(ThetaMaxDeg),
            Float(ThetaMaxRad),
            Csv(StartType),
        });

        if (includeMethodSpecificColumns)
        {
            cells.Add(FloatOrEmpty(HighStartMm));
        }

        cells.AddRange(new[]
        {
            Float(StimulusWidthMm),
            Float(DerivedRadiusMm),
            Float(DerivedHeightMm),
            Float(DerivedCurvature),
        });

        if (includeMethodSpecificColumns)
        {
            cells.Add(FloatOrEmpty(FingerRadiusMm));
            cells.Add(FloatOrEmpty(GapMm));
            cells.Add(FloatOrEmpty(PlaneY));
            cells.Add(FloatOrEmpty(PlaneZ));
        }

        cells.AddRange(new[]
        {
            Float(DistanceBeforeResponseMm),
            Float(CurrentStepMm),
        });

        if (includeMethodSpecificColumns)
        {
            cells.Add(Csv(StepScheduleType));
        }

        cells.AddRange(new[]
        {
            FloatOrEmpty(DMinMm),
            FloatOrEmpty(DMaxMm),
            Csv(Response),
            ResponseCode.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Csv(DirectionBeforeResponse),
            Csv(DirectionAfterResponse),
            Float(DistanceAfterResponseMm),
            IsReversal ? "1" : "0",
            ReversalCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ReversalIndex > 0 ? ReversalIndex.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty,
            FloatOrEmpty(ReversalDistanceMm),
            Csv(ReversalDistancesSoFar),
            TrialCountInTrack.ToString(System.Globalization.CultureInfo.InvariantCulture),
            TrialCountInStage.ToString(System.Globalization.CultureInfo.InvariantCulture),
            BoundaryWarningCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Csv(TrackState),
            Csv(FinishReason),
            FloatOrEmpty(TrackThresholdMm),
            Csv(TrackThresholdSourceReversals),
            ActiveTrackCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
            NormalFinishedTrackCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
            CensoredLowCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
            CensoredHighCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
            CensoredTrackCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Float(ActualLoopRate),
            Float(ActualEnqueueRate),
            Float(EffectiveLmFrequencyHz),
            QueuedFocusSends.ToString(System.Globalization.CultureInfo.InvariantCulture),
            FaultedFocusSends.ToString(System.Globalization.CultureInfo.InvariantCulture),
            StimulusActive ? "1" : "0",
        });

        return string.Join(",", cells);
    }

    private static string Float(float value)
    {
        return value.ToString("G9", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string FloatOrEmpty(float value)
    {
        return float.IsNaN(value) ? string.Empty : Float(value);
    }

    private static string NonNegativeIntOrEmpty(int value)
    {
        return value >= 0 ? value.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty;
    }

    private static string PositiveIntOrEmpty(int value)
    {
        return value > 0 ? value.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty;
    }

    private static string Csv(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) < 0)
        {
            return value;
        }

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
