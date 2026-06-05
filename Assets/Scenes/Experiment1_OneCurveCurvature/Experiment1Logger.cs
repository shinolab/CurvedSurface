using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public class Experiment1Logger : MonoBehaviour
{
    [SerializeField] private string outputFolder = "_outputs/experiment1-onecurve-curvature";

    public string LastLogPath { get; private set; } = string.Empty;

    private bool _headerWritten;

    public void Open(string participantId, string sessionId)
    {
        var outputDir = Path.Combine(GetProjectRootPath(), outputFolder);
        Directory.CreateDirectory(outputDir);

        var safeParticipant = SanitizeFilePart(participantId);
        var safeSession = SanitizeFilePart(sessionId);
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        LastLogPath = Path.Combine(outputDir, $"experiment1_{safeParticipant}_{safeSession}_{timestamp}.csv");

        WriteHeaderIfNeeded();
    }

    public void AppendTrial(Experiment1TrialLogEntry entry)
    {
        if (string.IsNullOrEmpty(LastLogPath))
        {
            Open(entry.ParticipantId, entry.SessionId);
        }

        WriteHeaderIfNeeded();

        using (var writer = new StreamWriter(LastLogPath, true, new UTF8Encoding(false)))
        {
            writer.WriteLine(BuildCsvRow(entry));
        }
    }

    private void WriteHeaderIfNeeded()
    {
        if (_headerWritten) return;

        using (var writer = new StreamWriter(LastLogPath, false, new UTF8Encoding(false)))
        {
            writer.WriteLine(string.Join(",",
                "participantId",
                "sessionId",
                "trialIndex",
                "randomSeed",
                "conditionId",
                "method",
                "stimulusWidthMm",
                "thetaMaxDeg",
                "thetaMaxRad",
                "startType",
                "finalReferenceRadiusMm",
                "finalControlU",
                "matchedVisualCurvature",
                "isEndpointResponse",
                "aborted",
                "trialStartTime",
                "trialEndTime",
                "derivedRadiusMm",
                "derivedHeightMm",
                "derivedCurvaturePerMm",
                "initialControlU",
                "initialReferenceRadiusMm",
                "responseTimeSec",
                "adjustmentCount",
                "upCount",
                "downCount",
                "endpointType",
                "startTrialIndex",
                "isRetakeSession"));
        }

        _headerWritten = true;
    }

    private static string BuildCsvRow(Experiment1TrialLogEntry entry)
    {
        var endpointType = NormalizeEndpointType(entry.EndpointType, entry.FinalControlU);
        var isEndpointResponse = endpointType != "None";

        return string.Join(",",
            Quote(entry.ParticipantId),
            Quote(entry.SessionId),
            entry.TrialIndex.ToString(CultureInfo.InvariantCulture),
            entry.RandomSeed.ToString(CultureInfo.InvariantCulture),
            entry.ConditionId.ToString(CultureInfo.InvariantCulture),
            Quote(entry.Method),
            FormatFloat(entry.StimulusWidthMm),
            FormatFloat(entry.ThetaMaxDeg),
            FormatFloat(entry.ThetaMaxRad),
            Quote(entry.StartType),
            FormatFloat(entry.FinalReferenceRadiusVirtualMm),
            FormatFloat(entry.FinalControlU),
            FormatFloat(entry.MatchedVisualCurvature),
            isEndpointResponse ? "True" : "False",
            entry.Aborted ? "True" : "False",
            Quote(FormatUnixMilliseconds(entry.TrialStartUnixMs)),
            Quote(FormatUnixMilliseconds(entry.ResponseUnixMs)),
            FormatFloat(entry.DerivedRadiusMm),
            FormatFloat(entry.DerivedHeightMm),
            FormatFloat(entry.DerivedCurvaturePerMm),
            FormatFloat(entry.InitialControlU),
            FormatFloat(entry.InitialReferenceRadiusVirtualMm),
            FormatDouble(entry.ResponseTimeSec),
            entry.AdjustmentCount.ToString(CultureInfo.InvariantCulture),
            entry.UpCount.ToString(CultureInfo.InvariantCulture),
            entry.DownCount.ToString(CultureInfo.InvariantCulture),
            Quote(endpointType),
            entry.StartTrialIndex.ToString(CultureInfo.InvariantCulture),
            entry.IsRetakeSession ? "True" : "False");
    }

    private static string NormalizeEndpointType(string endpointType, float finalControlU)
    {
        if (endpointType == "MinRadius" || endpointType == "MaxRadius" || endpointType == "None")
        {
            return endpointType;
        }

        const float endpointEpsilon = 0.0001f;
        if (finalControlU <= endpointEpsilon)
        {
            return "MinRadius";
        }

        if (finalControlU >= 1.0f - endpointEpsilon)
        {
            return "MaxRadius";
        }

        return "None";
    }

    private static string FormatFloat(float value)
    {
        return value.ToString("F6", CultureInfo.InvariantCulture);
    }

    private static string FormatDouble(double value)
    {
        return value.ToString("F6", CultureInfo.InvariantCulture);
    }

    private static string FormatUnixMilliseconds(long unixMilliseconds)
    {
        return DateTimeOffset
            .FromUnixTimeMilliseconds(unixMilliseconds)
            .ToLocalTime()
            .ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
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

public class Experiment1TrialLogEntry
{
    public string ParticipantId;
    public string SessionId;
    public int RandomSeed;
    public int TrialIndex;
    public int TotalTrials;
    public int ConditionId;
    public string Method;
    public float RadiusMm;
    public float HeightMm;
    public float StimulusWidthMm;
    public float ThetaMaxRad;
    public float ThetaMaxDeg;
    public float HalfStimulusWidthMm;
    public float DerivedRadiusMm;
    public float DerivedHeightMm;
    public float DerivedCurvaturePerMm;
    public string StartType;
    public long TrialStartUnixMs;
    public long ResponseUnixMs;
    public double ResponseTimeSec;
    public float InitialReferenceRadiusVirtualMm;
    public float FinalReferenceRadiusVirtualMm;
    public float FinalReferenceCurvatureVirtual;
    public float DisplayScalePxPerVirtualMm;
    public float CalibrationBarPx;
    public float CalibrationBarMeasuredMm;
    public float ScreenMmPerPx;
    public float PhysicalScale;
    public float TargetDisplayWidthMm;
    public bool AutoComputeDisplayScaleFromTargetWidth;
    public float ActualDisplayWidthMm;
    public float FinalReferenceRadiusDisplayMm;
    public float MatchedVisualCurvature;
    public bool IsEndpointResponse;
    public bool Aborted;
    public string EndpointType;
    public int AdjustmentCount;
    public int UpCount;
    public int DownCount;
    public int NumIncreaseKeyPresses;
    public int NumDecreaseKeyPresses;
    public string ReferenceTrajectory;
    public int FrequencySetting;
    public float LmRadius;
    public int PointsPerCycle;
    public string ThetaMode;
    public string PointSpacingMode;
    public string SendMode;
    public float ActualLoopRate;
    public float EffectiveLmFrequencyHz;
    public float FingerX;
    public Vector3 CenterPos;
    public Vector3 FinalPos;
    public float Intensity;
    public string Status;
    public string Notes;
    public string AdjustmentMode;
    public float ControlU;
    public float ExponentialControlBeta;
    public float SinglePressControlStep;
    public float HoldControlStep;
    public float SinglePressStepRatio;
    public float HoldStepRatio;
    public float KeyRepeatDelaySec;
    public float KeyRepeatIntervalSec;
    public string ArcVerticalAlignment;
    public float EffectiveArcHalfWidth;
    public float EffectiveArcHalfWidthOverRRef;
    public bool ClampArcHalfWidthToRadius;
    public bool IsArcHalfWidthClamped;
    public string StartDefinitionMode;
    public float HighStartInitialU;
    public float LowStartInitialU;
    public float ComputedHighStartRadius;
    public float ComputedLowStartRadius;
    public float InitialControlU;
    public float FinalControlU;
    public string PresetName;
    public double RequestedPointRate;
    public float ActualEnqueueRate;
    public bool ResendStaticEveryLoop;
    public float VirtualContactX;
    public float Alpha;
    public float Phi;
    public float PressureNorm;
    public float Amp;
    public int DroppedFocusSends;
    public int FailedFocusSends;
    public int StartTrialIndex;
    public bool IsRetakeSession;
}
