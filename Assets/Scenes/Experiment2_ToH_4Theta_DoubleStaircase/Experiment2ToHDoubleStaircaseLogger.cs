using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public sealed class Experiment2ToHDoubleStaircaseLogger : MonoBehaviour
{
    [SerializeField] private string outputFolder = "_outputs/experiment2-toh-4theta-double-staircase";
    [SerializeField] private string logFilePrefix = "experiment2_toh_4theta_double_staircase";

    private StreamWriter _writer;
    private bool _headerWritten;

    public string LastLogPath { get; private set; } = string.Empty;
    public bool IsOpen { get { return _writer != null; } }
    public string OutputDirectoryPath { get { return Path.Combine(ProjectRootPath(), outputFolder); } }

    public void ConfigureOutput(string folder, string filePrefix)
    {
        if (!string.IsNullOrWhiteSpace(folder))
        {
            outputFolder = folder.Trim();
        }

        if (!string.IsNullOrWhiteSpace(filePrefix))
        {
            logFilePrefix = filePrefix.Trim();
        }
    }

    public void Open(string participantId, string sessionId)
    {
        Open(participantId, sessionId, string.Empty);
    }

    public void Open(string participantId, string sessionId, string runTag)
    {
        Close();

        var outputDir = OutputDirectoryPath;
        Directory.CreateDirectory(outputDir);

        var timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
        var safeParticipant = SanitizeFilePart(participantId);
        var safeSession = SanitizeFilePart(sessionId);
        var safeRunTag = SanitizeFilePart(runTag);
        var runTagPart = string.IsNullOrWhiteSpace(runTag) ? string.Empty : "_" + safeRunTag;
        LastLogPath = Path.Combine(
            outputDir,
            string.Format(
                CultureInfo.InvariantCulture,
                "{0}_{1}_{2}{3}_{4}.csv",
                SanitizeFilePart(logFilePrefix),
                safeParticipant,
                safeSession,
                runTagPart,
                timestamp));

        _writer = new StreamWriter(LastLogPath, false, new UTF8Encoding(false));
        _writer.WriteLine(HeaderLine());
        _writer.Flush();
        _headerWritten = true;
    }

    public void AppendTrial(Experiment2ToHDoubleStaircaseCsvRow row)
    {
        AppendRow(row);
    }

    public void AppendRow(Experiment2ToHDoubleStaircaseCsvRow row)
    {
        if (_writer == null)
        {
            Open(row.ParticipantId, row.SessionId);
        }

        if (!_headerWritten)
        {
            _writer.WriteLine(HeaderLine());
            _headerWritten = true;
        }

        _writer.WriteLine(row.ToCsvLine());
        _writer.Flush();
    }

    public void Close()
    {
        if (_writer == null)
        {
            return;
        }

        _writer.Flush();
        _writer.Dispose();
        _writer = null;
        _headerWritten = false;
    }

    private void OnDisable()
    {
        Close();
    }

    private static string HeaderLine()
    {
        return "rowType,csvRowIndex,trialRowId,participantId,sessionId,randomSeed,globalTrialIndex,"
            + "conditionOrderIndex,conditionId,conditionProgressText,stimulusWidthMm,appliedStimulusWidthMm,thetaMaxDeg,thetaMaxRad,"
            + "conditionSeed,randomizationCsvPath,"
            + "trackStartType,trackDirectionProfile,trackTrialIndex,"
            + "distanceBeforeResponseMm,currentStepMm,stepScheduleType,dMinMm,dMaxMm,"
            + "response,responseCode,selectedResponseBeforeConfirm,responseSelectedAt,responseConfirmedAt,"
            + "directionBeforeResponse,directionAfterResponse,isReversal,reversalCount,reversalIndex,reversalDistanceMm,reversalDistancesSoFarMm,"
            + "distanceAfterResponseMm,trackState,finishReason,trackThresholdMm,trackThresholdSourceReversals,conditionThresholdMm,"
            + "trialStartTime,trialEndTime,responseTimeSec,"
            + "tempoGuideVisible,tempoGuideRangeMm,tempoGuideSpeedMmPerSec,tempoGuideEndpointPauseSec,"
            + "actualLoopRate,actualEnqueueRate,effectiveLmFrequencyHz,queuedFocusSends,faultedFocusSends,"
            + "boundaryClamped,boundaryClampCount,lowHighPresentationHistory,"
            + "snapshotPath,undoTargetGlobalTrialIndex,undoTargetConditionId,undoTargetTrackStartType,undoTargetTrialRowId,undoTargetCsvRowIndex,undoTime,"
            + "resumedFromCsvPath,resumedFromSnapshotPath,resumeTime,experimentProfile";
    }

    public static string Csv(string value)
    {
        var safe = value ?? string.Empty;
        return "\"" + safe.Replace("\"", "\"\"") + "\"";
    }

    public static string FloatOrEmpty(float value)
    {
        return float.IsNaN(value) || float.IsInfinity(value)
            ? string.Empty
            : value.ToString("G9", CultureInfo.InvariantCulture);
    }

    public static string DoubleOrEmpty(double value)
    {
        return double.IsNaN(value) || double.IsInfinity(value)
            ? string.Empty
            : value.ToString("G9", CultureInfo.InvariantCulture);
    }

    public static string IntOrEmpty(int value)
    {
        return value > 0 ? value.ToString(CultureInfo.InvariantCulture) : string.Empty;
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

    private static string ProjectRootPath()
    {
        var parent = Directory.GetParent(Application.dataPath);
        return parent != null ? parent.FullName : Application.dataPath;
    }
}

public struct Experiment2ToHDoubleStaircaseCsvRow
{
    public string RowType;
    public int CsvRowIndex;
    public int TrialRowId;
    public string ParticipantId;
    public string SessionId;
    public int RandomSeed;
    public int GlobalTrialIndex;
    public int ConditionOrderIndex;
    public string ConditionId;
    public string ConditionProgressText;
    public float StimulusWidthMm;
    public float AppliedStimulusWidthMm;
    public float ThetaMaxDeg;
    public float ThetaMaxRad;
    public int ConditionSeed;
    public string RandomizationCsvPath;
    public string TrackStartType;
    public string TrackDirectionProfile;
    public int TrackTrialIndex;
    public float DistanceBeforeResponseMm;
    public float CurrentStepMm;
    public string StepScheduleType;
    public float DMinMm;
    public float DMaxMm;
    public string Response;
    public string ResponseCode;
    public string SelectedResponseBeforeConfirm;
    public string ResponseSelectedAt;
    public string ResponseConfirmedAt;
    public string DirectionBeforeResponse;
    public string DirectionAfterResponse;
    public bool IsReversal;
    public int ReversalCount;
    public int ReversalIndex;
    public float ReversalDistanceMm;
    public string ReversalDistancesSoFarMm;
    public float DistanceAfterResponseMm;
    public string TrackState;
    public string FinishReason;
    public float TrackThresholdMm;
    public string TrackThresholdSourceReversals;
    public float ConditionThresholdMm;
    public string TrialStartTime;
    public string TrialEndTime;
    public double ResponseTimeSec;
    public bool TempoGuideVisible;
    public float TempoGuideRangeMm;
    public float TempoGuideSpeedMmPerSec;
    public float TempoGuideEndpointPauseSec;
    public float ActualLoopRate;
    public float ActualEnqueueRate;
    public float EffectiveLmFrequencyHz;
    public int QueuedFocusSends;
    public int FaultedFocusSends;
    public bool BoundaryClamped;
    public int BoundaryClampCount;
    public string LowHighPresentationHistory;
    public string SnapshotPath;
    public int UndoTargetGlobalTrialIndex;
    public string UndoTargetConditionId;
    public string UndoTargetTrackStartType;
    public int UndoTargetTrialRowId;
    public int UndoTargetCsvRowIndex;
    public string UndoTime;
    public string ResumedFromCsvPath;
    public string ResumedFromSnapshotPath;
    public string ResumeTime;
    public string ExperimentProfile;

    public string ToCsvLine()
    {
        return string.Join(",",
            Experiment2ToHDoubleStaircaseLogger.Csv(RowType),
            Experiment2ToHDoubleStaircaseLogger.IntOrEmpty(CsvRowIndex),
            Experiment2ToHDoubleStaircaseLogger.IntOrEmpty(TrialRowId),
            Experiment2ToHDoubleStaircaseLogger.Csv(ParticipantId),
            Experiment2ToHDoubleStaircaseLogger.Csv(SessionId),
            RandomSeed.ToString(CultureInfo.InvariantCulture),
            GlobalTrialIndex.ToString(CultureInfo.InvariantCulture),
            ConditionOrderIndex.ToString(CultureInfo.InvariantCulture),
            Experiment2ToHDoubleStaircaseLogger.Csv(ConditionId),
            Experiment2ToHDoubleStaircaseLogger.Csv(ConditionProgressText),
            Experiment2ToHDoubleStaircaseLogger.FloatOrEmpty(StimulusWidthMm),
            Experiment2ToHDoubleStaircaseLogger.FloatOrEmpty(AppliedStimulusWidthMm),
            Experiment2ToHDoubleStaircaseLogger.FloatOrEmpty(ThetaMaxDeg),
            Experiment2ToHDoubleStaircaseLogger.FloatOrEmpty(ThetaMaxRad),
            ConditionSeed.ToString(CultureInfo.InvariantCulture),
            Experiment2ToHDoubleStaircaseLogger.Csv(RandomizationCsvPath),
            Experiment2ToHDoubleStaircaseLogger.Csv(TrackStartType),
            Experiment2ToHDoubleStaircaseLogger.Csv(TrackDirectionProfile),
            TrackTrialIndex.ToString(CultureInfo.InvariantCulture),
            Experiment2ToHDoubleStaircaseLogger.FloatOrEmpty(DistanceBeforeResponseMm),
            Experiment2ToHDoubleStaircaseLogger.FloatOrEmpty(CurrentStepMm),
            Experiment2ToHDoubleStaircaseLogger.Csv(StepScheduleType),
            Experiment2ToHDoubleStaircaseLogger.FloatOrEmpty(DMinMm),
            Experiment2ToHDoubleStaircaseLogger.FloatOrEmpty(DMaxMm),
            Experiment2ToHDoubleStaircaseLogger.Csv(Response),
            Experiment2ToHDoubleStaircaseLogger.Csv(ResponseCode),
            Experiment2ToHDoubleStaircaseLogger.Csv(SelectedResponseBeforeConfirm),
            Experiment2ToHDoubleStaircaseLogger.Csv(ResponseSelectedAt),
            Experiment2ToHDoubleStaircaseLogger.Csv(ResponseConfirmedAt),
            Experiment2ToHDoubleStaircaseLogger.Csv(DirectionBeforeResponse),
            Experiment2ToHDoubleStaircaseLogger.Csv(DirectionAfterResponse),
            IsReversal ? "true" : "false",
            ReversalCount.ToString(CultureInfo.InvariantCulture),
            ReversalIndex.ToString(CultureInfo.InvariantCulture),
            Experiment2ToHDoubleStaircaseLogger.FloatOrEmpty(ReversalDistanceMm),
            Experiment2ToHDoubleStaircaseLogger.Csv(ReversalDistancesSoFarMm),
            Experiment2ToHDoubleStaircaseLogger.FloatOrEmpty(DistanceAfterResponseMm),
            Experiment2ToHDoubleStaircaseLogger.Csv(TrackState),
            Experiment2ToHDoubleStaircaseLogger.Csv(FinishReason),
            Experiment2ToHDoubleStaircaseLogger.FloatOrEmpty(TrackThresholdMm),
            Experiment2ToHDoubleStaircaseLogger.Csv(TrackThresholdSourceReversals),
            Experiment2ToHDoubleStaircaseLogger.FloatOrEmpty(ConditionThresholdMm),
            Experiment2ToHDoubleStaircaseLogger.Csv(TrialStartTime),
            Experiment2ToHDoubleStaircaseLogger.Csv(TrialEndTime),
            Experiment2ToHDoubleStaircaseLogger.DoubleOrEmpty(ResponseTimeSec),
            TempoGuideVisible ? "true" : "false",
            Experiment2ToHDoubleStaircaseLogger.FloatOrEmpty(TempoGuideRangeMm),
            Experiment2ToHDoubleStaircaseLogger.FloatOrEmpty(TempoGuideSpeedMmPerSec),
            Experiment2ToHDoubleStaircaseLogger.FloatOrEmpty(TempoGuideEndpointPauseSec),
            Experiment2ToHDoubleStaircaseLogger.FloatOrEmpty(ActualLoopRate),
            Experiment2ToHDoubleStaircaseLogger.FloatOrEmpty(ActualEnqueueRate),
            Experiment2ToHDoubleStaircaseLogger.FloatOrEmpty(EffectiveLmFrequencyHz),
            QueuedFocusSends.ToString(CultureInfo.InvariantCulture),
            FaultedFocusSends.ToString(CultureInfo.InvariantCulture),
            BoundaryClamped ? "true" : "false",
            BoundaryClampCount.ToString(CultureInfo.InvariantCulture),
            Experiment2ToHDoubleStaircaseLogger.Csv(LowHighPresentationHistory),
            Experiment2ToHDoubleStaircaseLogger.Csv(SnapshotPath),
            UndoTargetGlobalTrialIndex.ToString(CultureInfo.InvariantCulture),
            Experiment2ToHDoubleStaircaseLogger.Csv(UndoTargetConditionId),
            Experiment2ToHDoubleStaircaseLogger.Csv(UndoTargetTrackStartType),
            Experiment2ToHDoubleStaircaseLogger.IntOrEmpty(UndoTargetTrialRowId),
            Experiment2ToHDoubleStaircaseLogger.IntOrEmpty(UndoTargetCsvRowIndex),
            Experiment2ToHDoubleStaircaseLogger.Csv(UndoTime),
            Experiment2ToHDoubleStaircaseLogger.Csv(ResumedFromCsvPath),
            Experiment2ToHDoubleStaircaseLogger.Csv(ResumedFromSnapshotPath),
            Experiment2ToHDoubleStaircaseLogger.Csv(ResumeTime),
            Experiment2ToHDoubleStaircaseLogger.Csv(ExperimentProfile));
    }
}
