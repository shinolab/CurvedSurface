using System.IO;
using System.Text;
using UnityEngine;

public class Experiment2ToHRetestLogger : MonoBehaviour
{
    [SerializeField] private string outputFolder = "_outputs/experiment2_toh_retest";

    public string LastLogPath { get; private set; } = string.Empty;

    public void Prepare(Experiment2ToHRetestSetup rawSetup, int conditionId, Experiment2ToHStartType startType)
    {
        var setup = Experiment2ToHRetestCondition.NormalizeSetup(rawSetup);
        var safeParticipant = SanitizeFilePart(setup.ParticipantId);
        var safeSession = SanitizeFilePart(setup.SessionId);
        var safeRetest = SanitizeFilePart(setup.RetestId);
        var conditionCode = Experiment2ToHRetestCondition.ConditionCode(conditionId);
        var timestamp = Experiment2ToHTime.TimestampForFile();

        LastLogPath = Path.Combine(
            GetProjectRootPath(),
            outputFolder,
            $"experiment2_toh_retest_{safeParticipant}_{safeSession}_{safeRetest}_{conditionCode}_{startType}_{timestamp}.csv");

        var directory = Path.GetDirectoryName(LastLogPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(LastLogPath, Experiment2ToHRetestCsvRow.HeaderLine + "\n", Encoding.UTF8);
    }

    public void LogTrial(Experiment2ToHRetestCsvRow row)
    {
        if (string.IsNullOrEmpty(LastLogPath))
        {
            Prepare(row.ToSetup(), row.ConditionId, ParseStartType(row.SourceStartType));
        }

        File.AppendAllText(LastLogPath, row.ToCsvLine() + "\n", Encoding.UTF8);
    }

    public void Close()
    {
        // Rows are written immediately with File.AppendAllText.
    }

    private static Experiment2ToHStartType ParseStartType(string value)
    {
        return value == Experiment2ToHStartType.HighStart.ToString()
            ? Experiment2ToHStartType.HighStart
            : Experiment2ToHStartType.LowStart;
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

public struct Experiment2ToHRetestCsvRow
{
    public string ParticipantId;
    public string SessionId;
    public string RetestId;
    public string RetestReason;
    public bool IsRetest;
    public string SourceExperiment;
    public int SourceConditionId;
    public string SourceStartType;

    public int ConditionId;
    public int TrackOrderId;
    public string Method;
    public float ThetaMaxDeg;
    public float ThetaMaxRad;
    public float StimulusWidthMm;
    public float DerivedRadiusMm;
    public float DerivedHeightMm;
    public float DerivedCurvature;
    public string StartType;

    public int TrialIndex;
    public float CurrentDistanceMm;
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
    public int BoundaryWarningCount;
    public string TrackState;
    public string FinishReason;
    public float TrackThresholdMm;
    public string TrackThresholdSourceReversals;

    public float ActualLoopRate;
    public float ActualEnqueueRate;
    public float EffectiveLmFrequencyHz;
    public int QueuedFocusSends;
    public int FaultedFocusSends;
    public bool StimulusActive;

    public const string HeaderLine =
        "participantId,sessionId,retestId,retestReason,isRetest,sourceExperiment,sourceConditionId,sourceStartType,"
        + "conditionId,trackOrderId,method,thetaMaxDeg,thetaMaxRad,stimulusWidthMm,derivedRadiusMm,derivedHeightMm,derivedCurvature,startType,"
        + "trialIndex,currentDistanceMm,currentStepMm,dMinMm,dMaxMm,response,responseCode,directionBeforeResponse,directionAfterResponse,distanceAfterResponseMm,isReversal,reversalCount,reversalIndex,reversalDistanceMm,reversalDistancesSoFar,boundaryWarningCount,trackState,finishReason,trackThresholdMm,trackThresholdSourceReversals,"
        + "actualLoopRate,actualEnqueueRate,effectiveLmFrequencyHz,queuedFocusSends,faultedFocusSends,stimulusActive";

    public Experiment2ToHRetestSetup ToSetup()
    {
        return new Experiment2ToHRetestSetup
        {
            ParticipantId = ParticipantId,
            SessionId = SessionId,
            RetestId = RetestId,
            Method = Method == Experiment2ToHMethod.Strength.ToString()
                ? Experiment2ToHMethod.Strength
                : Experiment2ToHMethod.Position,
            StartType = SourceStartType == Experiment2ToHStartType.HighStart.ToString()
                ? Experiment2ToHStartType.HighStart
                : Experiment2ToHStartType.LowStart,
            RetestReason = RetestReason == Experiment2ToHRetestReason.CensoredHigh.ToString()
                ? Experiment2ToHRetestReason.CensoredHigh
                : RetestReason == Experiment2ToHRetestReason.Other.ToString()
                    ? Experiment2ToHRetestReason.Other
                    : Experiment2ToHRetestReason.CensoredLow,
        };
    }

    public string ToCsvLine()
    {
        var cells = new[]
        {
            Csv(ParticipantId),
            Csv(SessionId),
            Csv(RetestId),
            Csv(RetestReason),
            IsRetest ? "1" : "0",
            Csv(SourceExperiment),
            Int(SourceConditionId),
            Csv(SourceStartType),
            Int(ConditionId),
            Int(TrackOrderId),
            Csv(Method),
            Float(ThetaMaxDeg),
            Float(ThetaMaxRad),
            Float(StimulusWidthMm),
            Float(DerivedRadiusMm),
            Float(DerivedHeightMm),
            Float(DerivedCurvature),
            Csv(StartType),
            Int(TrialIndex),
            Float(CurrentDistanceMm),
            Float(CurrentStepMm),
            Float(DMinMm),
            Float(DMaxMm),
            Csv(Response),
            Int(ResponseCode),
            Csv(DirectionBeforeResponse),
            Csv(DirectionAfterResponse),
            Float(DistanceAfterResponseMm),
            IsReversal ? "1" : "0",
            Int(ReversalCount),
            ReversalIndex > 0 ? Int(ReversalIndex) : string.Empty,
            FloatOrEmpty(ReversalDistanceMm),
            Csv(ReversalDistancesSoFar),
            Int(BoundaryWarningCount),
            Csv(TrackState),
            Csv(FinishReason),
            FloatOrEmpty(TrackThresholdMm),
            Csv(TrackThresholdSourceReversals),
            Float(ActualLoopRate),
            Float(ActualEnqueueRate),
            Float(EffectiveLmFrequencyHz),
            Int(QueuedFocusSends),
            Int(FaultedFocusSends),
            StimulusActive ? "1" : "0",
        };

        return string.Join(",", cells);
    }

    private static string Int(int value)
    {
        return value.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string Float(float value)
    {
        return value.ToString("G9", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string FloatOrEmpty(float value)
    {
        return float.IsNaN(value) ? string.Empty : Float(value);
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
