using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public class Experiment2Logger : MonoBehaviour
{
    [SerializeField] private string outputFolder = "_outputs/experiment2-two-convex-spatial-resolution";

    public string LastTrialLogPath { get; private set; } = string.Empty;
    public string LastSummaryLogPath { get; private set; } = string.Empty;

    private bool _trialHeaderWritten;
    private bool _summaryHeaderWritten;

    public void Open(string participantId, string sessionId)
    {
        var outputDir = Path.Combine(GetProjectRootPath(), outputFolder);
        Directory.CreateDirectory(outputDir);

        var safeParticipant = SanitizeFilePart(participantId);
        var safeSession = SanitizeFilePart(sessionId);
        var timestamp = Experiment2Time.TimestampForFile();
        LastTrialLogPath = Path.Combine(outputDir, $"experiment2_trials_{safeParticipant}_{safeSession}_{timestamp}.csv");
        LastSummaryLogPath = Path.Combine(outputDir, $"experiment2_summary_{safeParticipant}_{safeSession}_{timestamp}.csv");

        WriteTrialHeaderIfNeeded();
        WriteSummaryHeaderIfNeeded();
    }

    public void AppendTrial(Experiment2TrialLogEntry entry)
    {
        if (string.IsNullOrEmpty(LastTrialLogPath))
        {
            Open(entry.ParticipantId, entry.SessionId);
        }

        WriteTrialHeaderIfNeeded();

        using (var writer = new StreamWriter(LastTrialLogPath, true, new UTF8Encoding(false)))
        {
            writer.WriteLine(BuildTrialCsvRow(entry));
        }
    }

    public void AppendSummary(Experiment2SummaryLogEntry entry)
    {
        if (string.IsNullOrEmpty(LastSummaryLogPath))
        {
            Open(entry.ParticipantId, entry.SessionId);
        }

        WriteSummaryHeaderIfNeeded();

        using (var writer = new StreamWriter(LastSummaryLogPath, true, new UTF8Encoding(false)))
        {
            writer.WriteLine(BuildSummaryCsvRow(entry));
        }
    }

    private void WriteTrialHeaderIfNeeded()
    {
        if (_trialHeaderWritten) return;

        using (var writer = new StreamWriter(LastTrialLogPath, false, new UTF8Encoding(false)))
        {
            writer.WriteLine(string.Join(",",
                "participantId",
                "sessionId",
                "randomSeed",
                "conditionPreset",
                "methodOrderMode",
                "methodOrderIndex",
                "methodBlockIndex",
                "methodBlockCount",
                "conditionId",
                "conditionIndex",
                "totalConditions",
                "globalTrialIndex",
                "trialIndexInCondition",
                "method",
                "legacyMethodLabel",
                "radiusMm",
                "heightMm",
                "distanceMm",
                "response",
                "protocol",
                "reversalCount",
                "isReversal",
                "discardFirstReversal",
                "thresholdEstimate",
                "trialStartUnixMs",
                "responseUnixMs",
                "trialStartIsoUtc",
                "responseIsoUtc",
                "responseTimeSec",
                "fingerX",
                "selectedCurveCenterX",
                "localFingerX",
                "localPositionFocusX",
                "centerPosX",
                "centerPosY",
                "centerPosZ",
                "finalPosX",
                "finalPosY",
                "finalPosZ",
                "amp",
                "actualLoopRate",
                "actualEnqueueRate",
                "effectiveLmFrequencyHz",
                "frequencySetting",
                "pointsPerCycle",
                "lmRadius",
                "requestedPointRate",
                "thetaMode",
                "pointSpacingMode",
                "sendMode",
                "resendStaticEveryLoop",
                "usesPositionComponent",
                "usesStrengthComponent",
                "autdOutputState",
                "status",
                "notes"));
        }

        _trialHeaderWritten = true;
    }

    private void WriteSummaryHeaderIfNeeded()
    {
        if (_summaryHeaderWritten) return;

        using (var writer = new StreamWriter(LastSummaryLogPath, false, new UTF8Encoding(false)))
        {
            writer.WriteLine(string.Join(",",
                "participantId",
                "sessionId",
                "randomSeed",
                "conditionPreset",
                "methodOrderMode",
                "methodOrderIndex",
                "methodBlockIndex",
                "methodBlockCount",
                "conditionId",
                "conditionIndex",
                "totalConditions",
                "method",
                "legacyMethodLabel",
                "radiusMm",
                "heightMm",
                "protocol",
                "startDistanceMm",
                "stepDistanceMm",
                "maxReversals",
                "discardFirstReversal",
                "maxDistanceMm",
                "finalDistanceMm",
                "thresholdMm",
                "thresholdValid",
                "trialsCompleted",
                "reversalCount",
                "reversalDistancesMm",
                "conditionStartUnixMs",
                "conditionEndUnixMs",
                "conditionStartIsoUtc",
                "conditionEndIsoUtc",
                "elapsedSec",
                "actualLoopRate",
                "actualEnqueueRate",
                "effectiveLmFrequencyHz",
                "frequencySetting",
                "pointsPerCycle",
                "lmRadius",
                "requestedPointRate",
                "thetaMode",
                "pointSpacingMode",
                "sendMode",
                "resendStaticEveryLoop",
                "status",
                "notes"));
        }

        _summaryHeaderWritten = true;
    }

    private static string BuildTrialCsvRow(Experiment2TrialLogEntry entry)
    {
        return string.Join(",",
            Quote(entry.ParticipantId),
            Quote(entry.SessionId),
            entry.RandomSeed.ToString(CultureInfo.InvariantCulture),
            Quote(entry.ConditionPreset),
            Quote(entry.MethodOrderMode),
            entry.MethodOrderIndex.ToString(CultureInfo.InvariantCulture),
            entry.MethodBlockIndex.ToString(CultureInfo.InvariantCulture),
            entry.MethodBlockCount.ToString(CultureInfo.InvariantCulture),
            entry.ConditionId.ToString(CultureInfo.InvariantCulture),
            entry.ConditionIndex.ToString(CultureInfo.InvariantCulture),
            entry.TotalConditions.ToString(CultureInfo.InvariantCulture),
            entry.GlobalTrialIndex.ToString(CultureInfo.InvariantCulture),
            entry.TrialIndexInCondition.ToString(CultureInfo.InvariantCulture),
            Quote(entry.Method),
            Quote(entry.LegacyMethodLabel),
            FormatFloat(entry.RadiusMm),
            FormatFloat(entry.HeightMm),
            FormatFloat(entry.DistanceMm),
            Quote(entry.Response),
            Quote(entry.Protocol),
            entry.ReversalCount.ToString(CultureInfo.InvariantCulture),
            FormatBool(entry.IsReversal),
            FormatBool(entry.DiscardFirstReversal),
            FormatOptionalFloat(entry.ThresholdEstimate),
            entry.TrialStartUnixMs.ToString(CultureInfo.InvariantCulture),
            entry.ResponseUnixMs.ToString(CultureInfo.InvariantCulture),
            Quote(Experiment2Time.IsoUtcFromUnixMilliseconds(entry.TrialStartUnixMs)),
            Quote(Experiment2Time.IsoUtcFromUnixMilliseconds(entry.ResponseUnixMs)),
            FormatDouble(entry.ResponseTimeSec),
            FormatFloat(entry.FingerX),
            FormatFloat(entry.SelectedCurveCenterX),
            FormatFloat(entry.LocalFingerX),
            FormatFloat(entry.LocalPositionFocusX),
            FormatFloat(entry.CenterPos.x),
            FormatFloat(entry.CenterPos.y),
            FormatFloat(entry.CenterPos.z),
            FormatFloat(entry.FinalPos.x),
            FormatFloat(entry.FinalPos.y),
            FormatFloat(entry.FinalPos.z),
            FormatFloat(entry.Amp),
            FormatFloat(entry.ActualLoopRate),
            FormatFloat(entry.ActualEnqueueRate),
            FormatFloat(entry.EffectiveLmFrequencyHz),
            entry.FrequencySetting.ToString(CultureInfo.InvariantCulture),
            entry.PointsPerCycle.ToString(CultureInfo.InvariantCulture),
            FormatFloat(entry.LmRadius),
            FormatDouble(entry.RequestedPointRate),
            Quote(entry.ThetaMode),
            Quote(entry.PointSpacingMode),
            Quote(entry.SendMode),
            FormatBool(entry.ResendStaticEveryLoop),
            FormatBool(entry.UsesPositionComponent),
            FormatBool(entry.UsesStrengthComponent),
            Quote(entry.AutdOutputState),
            Quote(entry.Status),
            Quote(entry.Notes));
    }

    private static string BuildSummaryCsvRow(Experiment2SummaryLogEntry entry)
    {
        return string.Join(",",
            Quote(entry.ParticipantId),
            Quote(entry.SessionId),
            entry.RandomSeed.ToString(CultureInfo.InvariantCulture),
            Quote(entry.ConditionPreset),
            Quote(entry.MethodOrderMode),
            entry.MethodOrderIndex.ToString(CultureInfo.InvariantCulture),
            entry.MethodBlockIndex.ToString(CultureInfo.InvariantCulture),
            entry.MethodBlockCount.ToString(CultureInfo.InvariantCulture),
            entry.ConditionId.ToString(CultureInfo.InvariantCulture),
            entry.ConditionIndex.ToString(CultureInfo.InvariantCulture),
            entry.TotalConditions.ToString(CultureInfo.InvariantCulture),
            Quote(entry.Method),
            Quote(entry.LegacyMethodLabel),
            FormatFloat(entry.RadiusMm),
            FormatFloat(entry.HeightMm),
            Quote(entry.Protocol),
            FormatFloat(entry.StartDistanceMm),
            FormatFloat(entry.StepDistanceMm),
            entry.MaxReversals.ToString(CultureInfo.InvariantCulture),
            FormatBool(entry.DiscardFirstReversal),
            FormatFloat(entry.MaxDistanceMm),
            FormatFloat(entry.FinalDistanceMm),
            FormatOptionalFloat(entry.ThresholdMm),
            FormatBool(entry.ThresholdValid),
            entry.TrialsCompleted.ToString(CultureInfo.InvariantCulture),
            entry.ReversalCount.ToString(CultureInfo.InvariantCulture),
            Quote(entry.ReversalDistancesMm),
            entry.ConditionStartUnixMs.ToString(CultureInfo.InvariantCulture),
            entry.ConditionEndUnixMs.ToString(CultureInfo.InvariantCulture),
            Quote(Experiment2Time.IsoUtcFromUnixMilliseconds(entry.ConditionStartUnixMs)),
            Quote(Experiment2Time.IsoUtcFromUnixMilliseconds(entry.ConditionEndUnixMs)),
            FormatDouble(entry.ElapsedSec),
            FormatFloat(entry.ActualLoopRate),
            FormatFloat(entry.ActualEnqueueRate),
            FormatFloat(entry.EffectiveLmFrequencyHz),
            entry.FrequencySetting.ToString(CultureInfo.InvariantCulture),
            entry.PointsPerCycle.ToString(CultureInfo.InvariantCulture),
            FormatFloat(entry.LmRadius),
            FormatDouble(entry.RequestedPointRate),
            Quote(entry.ThetaMode),
            Quote(entry.PointSpacingMode),
            Quote(entry.SendMode),
            FormatBool(entry.ResendStaticEveryLoop),
            Quote(entry.Status),
            Quote(entry.Notes));
    }

    private static string FormatFloat(float value)
    {
        return value.ToString("F6", CultureInfo.InvariantCulture);
    }

    private static string FormatOptionalFloat(float value)
    {
        return float.IsNaN(value) ? "NaN" : FormatFloat(value);
    }

    private static string FormatDouble(double value)
    {
        return value.ToString("F6", CultureInfo.InvariantCulture);
    }

    private static string FormatBool(bool value)
    {
        return value ? "True" : "False";
    }

    private static string Quote(string value)
    {
        var safe = value ?? string.Empty;
        return $"\"{safe.Replace("\"", "\"\"")}\"";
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

public class Experiment2TrialLogEntry
{
    public string ParticipantId;
    public string SessionId;
    public int RandomSeed;
    public string ConditionPreset;
    public string MethodOrderMode;
    public int MethodOrderIndex;
    public int MethodBlockIndex;
    public int MethodBlockCount;
    public int ConditionId;
    public int ConditionIndex;
    public int TotalConditions;
    public int GlobalTrialIndex;
    public int TrialIndexInCondition;
    public string Method;
    public string LegacyMethodLabel;
    public float RadiusMm;
    public float HeightMm;
    public float DistanceMm;
    public string Response;
    public string Protocol;
    public int ReversalCount;
    public bool IsReversal;
    public bool DiscardFirstReversal;
    public float ThresholdEstimate;
    public long TrialStartUnixMs;
    public long ResponseUnixMs;
    public double ResponseTimeSec;
    public float FingerX;
    public float SelectedCurveCenterX;
    public float LocalFingerX;
    public float LocalPositionFocusX;
    public Vector3 CenterPos;
    public Vector3 FinalPos;
    public float Amp;
    public float ActualLoopRate;
    public float ActualEnqueueRate;
    public float EffectiveLmFrequencyHz;
    public int FrequencySetting;
    public int PointsPerCycle;
    public float LmRadius;
    public double RequestedPointRate;
    public string ThetaMode;
    public string PointSpacingMode;
    public string SendMode;
    public bool ResendStaticEveryLoop;
    public bool UsesPositionComponent;
    public bool UsesStrengthComponent;
    public string AutdOutputState;
    public string Status;
    public string Notes;
}

public class Experiment2SummaryLogEntry
{
    public string ParticipantId;
    public string SessionId;
    public int RandomSeed;
    public string ConditionPreset;
    public string MethodOrderMode;
    public int MethodOrderIndex;
    public int MethodBlockIndex;
    public int MethodBlockCount;
    public int ConditionId;
    public int ConditionIndex;
    public int TotalConditions;
    public string Method;
    public string LegacyMethodLabel;
    public float RadiusMm;
    public float HeightMm;
    public string Protocol;
    public float StartDistanceMm;
    public float StepDistanceMm;
    public int MaxReversals;
    public bool DiscardFirstReversal;
    public float MaxDistanceMm;
    public float FinalDistanceMm;
    public float ThresholdMm;
    public bool ThresholdValid;
    public int TrialsCompleted;
    public int ReversalCount;
    public string ReversalDistancesMm;
    public long ConditionStartUnixMs;
    public long ConditionEndUnixMs;
    public double ElapsedSec;
    public float ActualLoopRate;
    public float ActualEnqueueRate;
    public float EffectiveLmFrequencyHz;
    public int FrequencySetting;
    public int PointsPerCycle;
    public float LmRadius;
    public double RequestedPointRate;
    public string ThetaMode;
    public string PointSpacingMode;
    public string SendMode;
    public bool ResendStaticEveryLoop;
    public string Status;
    public string Notes;
}
