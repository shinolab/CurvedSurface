using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public sealed class Experiment1CurvatureDoubleStaircaseLogger : MonoBehaviour
{
    [SerializeField] private string outputFolder = "_outputs/experiment1-curvature-double-staircase";

    private StreamWriter _writer;
    private bool _headerWritten;

    public string LastLogPath { get; private set; } = string.Empty;
    public bool IsOpen { get { return _writer != null; } }
    public string OutputDirectoryPath { get { return Path.Combine(ProjectRootPath(), outputFolder); } }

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
                "experiment1_curvature_double_staircase_{0}_{1}{2}_{3}.csv",
                safeParticipant,
                safeSession,
                runTagPart,
                timestamp));

        _writer = new StreamWriter(LastLogPath, false, new UTF8Encoding(false));
        _writer.WriteLine(HeaderLine());
        _writer.Flush();
        _headerWritten = true;
    }

    public void AppendTrial(Experiment1CurvatureDoubleStaircaseCsvRow row)
    {
        AppendRow(row);
    }

    public void AppendRow(Experiment1CurvatureDoubleStaircaseCsvRow row)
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
        return "rowType,participantId,sessionId,randomSeed,globalTrialIndex,"
            + "conditionOrderIndex,conditionId,conditionProgressText,stimulusWidthMm,thetaMaxDeg,thetaMaxRad,"
            + "trackStartType,trackDirectionProfile,trackTrialIndex,"
            + "kappaBeforeResponse,RDisplayBeforeResponseMm,stepKappa,stepKappaUsed,"
            + "responseCode,responseKey,responseLabel,"
            + "directionBeforeResponse,directionAfterResponse,isReversal,reversalCount,reversalCountBeforeResponse,reversalCountAfterResponse,reversalKappasSoFar,reversalRDisplayMmSoFar,"
            + "kappaAfterResponse,RDisplayAfterResponseMm,"
            + "trackState,finishReason,"
            + "trackPSEKappa,trackPSERDisplayMm,conditionPSEKappa,conditionPSERDisplayMm,"
            + "trialStartTime,trialEndTime,responseTimeSec,"
            + "actualLoopRate,actualEnqueueRate,effectiveLmFrequencyHz,queuedFocusSends,faultedFocusSends,"
            + "randomizationCsvPath,conditionSeed,undoTargetGlobalTrialIndex,undoTargetConditionId,undoTargetTrackStartType,"
            + "resumedFromCsvPath,resumedFromSnapshotPath,snapshotPath,undoTime,resumeTime";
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

public struct Experiment1CurvatureDoubleStaircaseCsvRow
{
    public string RowType;
    public string ParticipantId;
    public string SessionId;
    public int RandomSeed;
    public int GlobalTrialIndex;
    public int ConditionOrderIndex;
    public string ConditionId;
    public string ConditionProgressText;
    public float StimulusWidthMm;
    public float ThetaMaxDeg;
    public float ThetaMaxRad;
    public string TrackStartType;
    public string TrackDirectionProfile;
    public int TrackTrialIndex;
    public float KappaBeforeResponse;
    public float RDisplayBeforeResponseMm;
    public float StepKappa;
    public float StepKappaUsed;
    public string ResponseCode;
    public string ResponseKey;
    public string ResponseLabel;
    public string DirectionBeforeResponse;
    public string DirectionAfterResponse;
    public bool IsReversal;
    public int ReversalCount;
    public int ReversalCountBeforeResponse;
    public int ReversalCountAfterResponse;
    public string ReversalKappasSoFar;
    public string ReversalRDisplayMmSoFar;
    public float KappaAfterResponse;
    public float RDisplayAfterResponseMm;
    public string TrackState;
    public string FinishReason;
    public float TrackPSEKappa;
    public float TrackPSERDisplayMm;
    public float ConditionPSEKappa;
    public float ConditionPSERDisplayMm;
    public string TrialStartTime;
    public string TrialEndTime;
    public double ResponseTimeSec;
    public float ActualLoopRate;
    public float ActualEnqueueRate;
    public float EffectiveLmFrequencyHz;
    public int QueuedFocusSends;
    public int FaultedFocusSends;
    public string RandomizationCsvPath;
    public int ConditionSeed;
    public int UndoTargetGlobalTrialIndex;
    public string UndoTargetConditionId;
    public string UndoTargetTrackStartType;
    public string ResumedFromCsvPath;
    public string ResumedFromSnapshotPath;
    public string SnapshotPath;
    public string UndoTime;
    public string ResumeTime;

    public string ToCsvLine()
    {
        return string.Join(",",
            Experiment1CurvatureDoubleStaircaseLogger.Csv(RowType),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(ParticipantId),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(SessionId),
            RandomSeed.ToString(CultureInfo.InvariantCulture),
            GlobalTrialIndex.ToString(CultureInfo.InvariantCulture),
            ConditionOrderIndex.ToString(CultureInfo.InvariantCulture),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(ConditionId),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(ConditionProgressText),
            Experiment1CurvatureDoubleStaircaseLogger.FloatOrEmpty(StimulusWidthMm),
            Experiment1CurvatureDoubleStaircaseLogger.FloatOrEmpty(ThetaMaxDeg),
            Experiment1CurvatureDoubleStaircaseLogger.FloatOrEmpty(ThetaMaxRad),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(TrackStartType),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(TrackDirectionProfile),
            TrackTrialIndex.ToString(CultureInfo.InvariantCulture),
            Experiment1CurvatureDoubleStaircaseLogger.FloatOrEmpty(KappaBeforeResponse),
            Experiment1CurvatureDoubleStaircaseLogger.FloatOrEmpty(RDisplayBeforeResponseMm),
            Experiment1CurvatureDoubleStaircaseLogger.FloatOrEmpty(StepKappa),
            Experiment1CurvatureDoubleStaircaseLogger.FloatOrEmpty(StepKappaUsed),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(ResponseCode),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(ResponseKey),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(ResponseLabel),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(DirectionBeforeResponse),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(DirectionAfterResponse),
            IsReversal ? "true" : "false",
            ReversalCount.ToString(CultureInfo.InvariantCulture),
            ReversalCountBeforeResponse.ToString(CultureInfo.InvariantCulture),
            ReversalCountAfterResponse.ToString(CultureInfo.InvariantCulture),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(ReversalKappasSoFar),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(ReversalRDisplayMmSoFar),
            Experiment1CurvatureDoubleStaircaseLogger.FloatOrEmpty(KappaAfterResponse),
            Experiment1CurvatureDoubleStaircaseLogger.FloatOrEmpty(RDisplayAfterResponseMm),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(TrackState),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(FinishReason),
            Experiment1CurvatureDoubleStaircaseLogger.FloatOrEmpty(TrackPSEKappa),
            Experiment1CurvatureDoubleStaircaseLogger.FloatOrEmpty(TrackPSERDisplayMm),
            Experiment1CurvatureDoubleStaircaseLogger.FloatOrEmpty(ConditionPSEKappa),
            Experiment1CurvatureDoubleStaircaseLogger.FloatOrEmpty(ConditionPSERDisplayMm),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(TrialStartTime),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(TrialEndTime),
            Experiment1CurvatureDoubleStaircaseLogger.DoubleOrEmpty(ResponseTimeSec),
            Experiment1CurvatureDoubleStaircaseLogger.FloatOrEmpty(ActualLoopRate),
            Experiment1CurvatureDoubleStaircaseLogger.FloatOrEmpty(ActualEnqueueRate),
            Experiment1CurvatureDoubleStaircaseLogger.FloatOrEmpty(EffectiveLmFrequencyHz),
            QueuedFocusSends.ToString(CultureInfo.InvariantCulture),
            FaultedFocusSends.ToString(CultureInfo.InvariantCulture),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(RandomizationCsvPath),
            ConditionSeed.ToString(CultureInfo.InvariantCulture),
            UndoTargetGlobalTrialIndex.ToString(CultureInfo.InvariantCulture),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(UndoTargetConditionId),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(UndoTargetTrackStartType),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(ResumedFromCsvPath),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(ResumedFromSnapshotPath),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(SnapshotPath),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(UndoTime),
            Experiment1CurvatureDoubleStaircaseLogger.Csv(ResumeTime));
    }
}
