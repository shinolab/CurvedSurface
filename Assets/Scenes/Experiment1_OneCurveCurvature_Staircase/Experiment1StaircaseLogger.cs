using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public sealed class Experiment1StaircaseLogger : MonoBehaviour
{
    [SerializeField] private string outputFolder = "_outputs/experiment1-staircase";

    public string LastLogPath { get; private set; } = string.Empty;

    public void Open(string participantId, string sessionId, string runTag = "")
    {
        var outputDir = Path.Combine(GetProjectRootPath(), outputFolder);
        Directory.CreateDirectory(outputDir);

        var safeParticipant = SanitizeFilePart(participantId);
        var safeSession = SanitizeFilePart(sessionId);
        var safeRunTag = SanitizeFilePart(runTag);
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        var tagPart = string.IsNullOrEmpty(safeRunTag) || safeRunTag == "unknown"
            ? string.Empty
            : $"{safeRunTag}_";
        LastLogPath = Path.Combine(outputDir, $"experiment1_staircase_{safeParticipant}_{safeSession}_{tagPart}{timestamp}.csv");

        File.WriteAllText(LastLogPath, Experiment1StaircaseCsvRow.HeaderLine() + "\n", new UTF8Encoding(false));
    }

    public void AppendTrial(Experiment1StaircaseCsvRow row)
    {
        if (string.IsNullOrEmpty(LastLogPath))
        {
            Open(row.ParticipantId, row.SessionId);
        }

        File.AppendAllText(LastLogPath, row.ToCsvLine() + "\n", new UTF8Encoding(false));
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

public struct Experiment1StaircaseCsvRow
{
    public string RowType;
    public string ParticipantId;
    public string SessionId;
    public int RandomSeed;
    public int GlobalTrialIndex;

    public int CurrentStage;
    public int StageOrderIndex;
    public int TrackOrderId;

    public int TrackId;
    public int ConditionId;
    public string Method;
    public float StimulusWidthMm;
    public float ThetaMaxDeg;
    public float ThetaMaxRad;
    public string StartType;
    public string ReferenceDisplayMode;
    public float ReferenceDisplayWidthMm;
    public float VisualReferenceWidthMm;
    public float GuideRangeMm;
    public float GuideHalfRangeMm;
    public float GuideSpeedMmPerSec;
    public int GuideCycles;
    public float GuideRoundTrips;
    public float GuideRoundTripsThisTrial;
    public float MovementGuideDurationSec;
    public float HapticFocusSec;
    public float HapticFocusSecThisTrial;
    public string HapticFocusProfile;
    public float EndpointPauseSec;
    public float StepInitial;
    public float StepAfterFirstReversal;
    public float StepAfterSecondReversal;
    public float RDisplayMinMm;
    public float RDisplayMinExtendedMm;
    public float RDisplaySemicircleMm;
    public float RDisplayMaxMm;
    public float RDisplayLowStartMm;
    public float FingerRadiusMm;
    public float GapM;
    public string PlaneYz;

    public float XBeforeResponse;
    public float RDisplayBeforeResponseMm;
    public float MatchedVisualCurvatureBeforeResponse;

    public string ResponseCode;
    public string ResponseKey;
    public string ResponseLabel;

    public string DirectionBeforeResponse;
    public string DirectionAfterResponse;

    public float XAfterResponse;
    public float RDisplayAfterResponseMm;
    public float MatchedVisualCurvatureAfterResponse;

    public float StepX;
    public bool IsReversal;
    public int ReversalCount;
    public string ReversalXsSoFar;
    public string ReversalRDisplayMmSoFar;

    public string TrackState;
    public string FinishReason;
    public float TrackPSEX;
    public float TrackPSERDisplayMm;
    public float TrackPSEMatchedVisualCurvature;

    public bool IsCensored;
    public string CensorType;
    public int ConsecutiveEndpointClampCount;
    public string LastEndpointClampType;
    public bool TrackPSEIsCensored;
    public string TrackPSECensorDirection;

    public string TrialStartTime;
    public string TrialEndTime;
    public double ResponseTimeSec;

    public bool Aborted;

    public int UndoTargetGlobalTrialIndex;
    public int UndoTargetTrackId;

    public float ActualLoopRate;
    public float ActualEnqueueRate;
    public float EffectiveLmFrequencyHz;
    public int QueuedFocusSends;
    public int FaultedFocusSends;

    public static string HeaderLine()
    {
        return "rowType,participantId,sessionId,randomSeed,globalTrialIndex,"
            + "currentStage,stageOrderIndex,trackOrderId,"
            + "trackId,conditionId,method,stimulusWidthMm,thetaMaxDeg,thetaMaxRad,startType,"
            + "referenceDisplayMode,referenceDisplayWidthMm,visualReferenceWidthMm,guideRangeMm,guideHalfRangeMm,guideSpeedMmPerSec,"
            + "guideCycles,guideRoundTrips,guideRoundTripsThisTrial,movementGuideDurationSec,hapticFocusSec,hapticFocusSecThisTrial,hapticFocusProfile,endpointPauseSec,"
            + "stepInitial,stepAfterFirstReversal,stepAfterSecondReversal,"
            + "RDisplayMinMm,RDisplayMinExtendedMm,RDisplaySemicircleMm,RDisplayMaxMm,RDisplayLowStartMm,fingerRadiusMm,gapM,planeYz,"
            + "xBeforeResponse,RDisplayBeforeResponseMm,matchedVisualCurvatureBeforeResponse,"
            + "responseCode,responseKey,responseLabel,"
            + "directionBeforeResponse,directionAfterResponse,"
            + "xAfterResponse,RDisplayAfterResponseMm,matchedVisualCurvatureAfterResponse,"
            + "stepX,isReversal,reversalCount,reversalXsSoFar,reversalRDisplayMmSoFar,"
            + "trackState,finishReason,trackPSEX,trackPSERDisplayMm,trackPSEMatchedVisualCurvature,"
            + "isCensored,censorType,consecutiveEndpointClampCount,lastEndpointClampType,trackPSEIsCensored,trackPSECensorDirection,"
            + "trialStartTime,trialEndTime,responseTimeSec,"
            + "aborted,undoTargetGlobalTrialIndex,undoTargetTrackId,"
            + "actualLoopRate,actualEnqueueRate,effectiveLmFrequencyHz,queuedFocusSends,faultedFocusSends";
    }

    public string ToCsvLine()
    {
        return string.Join(",",
            Csv(string.IsNullOrEmpty(RowType) ? "Trial" : RowType),
            Csv(ParticipantId),
            Csv(SessionId),
            RandomSeed.ToString(CultureInfo.InvariantCulture),
            GlobalTrialIndex.ToString(CultureInfo.InvariantCulture),
            CurrentStage.ToString(CultureInfo.InvariantCulture),
            StageOrderIndex.ToString(CultureInfo.InvariantCulture),
            TrackOrderId.ToString(CultureInfo.InvariantCulture),
            TrackId.ToString(CultureInfo.InvariantCulture),
            ConditionId.ToString(CultureInfo.InvariantCulture),
            Csv(Method),
            Float(StimulusWidthMm),
            Float(ThetaMaxDeg),
            Float(ThetaMaxRad),
            Csv(StartType),
            Csv(ReferenceDisplayMode),
            Float(ReferenceDisplayWidthMm),
            Float(VisualReferenceWidthMm),
            Float(GuideRangeMm),
            Float(GuideHalfRangeMm),
            Float(GuideSpeedMmPerSec),
            GuideCycles.ToString(CultureInfo.InvariantCulture),
            Float(GuideRoundTrips),
            Float(GuideRoundTripsThisTrial),
            Float(MovementGuideDurationSec),
            Float(HapticFocusSec),
            Float(HapticFocusSecThisTrial),
            Csv(HapticFocusProfile),
            Float(EndpointPauseSec),
            Float(StepInitial),
            Float(StepAfterFirstReversal),
            Float(StepAfterSecondReversal),
            Float(RDisplayMinMm),
            Float(RDisplayMinExtendedMm),
            Float(RDisplaySemicircleMm),
            Float(RDisplayMaxMm),
            Float(RDisplayLowStartMm),
            Float(FingerRadiusMm),
            Float(GapM),
            Csv(PlaneYz),
            Float(XBeforeResponse),
            Float(RDisplayBeforeResponseMm),
            Float(MatchedVisualCurvatureBeforeResponse),
            Csv(ResponseCode),
            Csv(ResponseKey),
            Csv(ResponseLabel),
            Csv(DirectionBeforeResponse),
            Csv(DirectionAfterResponse),
            Float(XAfterResponse),
            Float(RDisplayAfterResponseMm),
            Float(MatchedVisualCurvatureAfterResponse),
            Float(StepX),
            IsReversal ? "1" : "0",
            ReversalCount.ToString(CultureInfo.InvariantCulture),
            Csv(ReversalXsSoFar),
            Csv(ReversalRDisplayMmSoFar),
            Csv(TrackState),
            Csv(FinishReason),
            FloatOrEmpty(TrackPSEX),
            FloatOrEmpty(TrackPSERDisplayMm),
            FloatOrEmpty(TrackPSEMatchedVisualCurvature),
            IsCensored ? "1" : "0",
            Csv(string.IsNullOrEmpty(CensorType) ? "None" : CensorType),
            ConsecutiveEndpointClampCount.ToString(CultureInfo.InvariantCulture),
            Csv(string.IsNullOrEmpty(LastEndpointClampType) ? "None" : LastEndpointClampType),
            TrackPSEIsCensored ? "1" : "0",
            Csv(string.IsNullOrEmpty(TrackPSECensorDirection) ? "None" : TrackPSECensorDirection),
            Csv(TrialStartTime),
            Csv(TrialEndTime),
            ResponseTimeSec.ToString("G9", CultureInfo.InvariantCulture),
            Aborted ? "1" : "0",
            PositiveIntOrEmpty(UndoTargetGlobalTrialIndex),
            PositiveIntOrEmpty(UndoTargetTrackId),
            Float(ActualLoopRate),
            Float(ActualEnqueueRate),
            Float(EffectiveLmFrequencyHz),
            QueuedFocusSends.ToString(CultureInfo.InvariantCulture),
            FaultedFocusSends.ToString(CultureInfo.InvariantCulture));
    }

    private static string Float(float value)
    {
        return value.ToString("G9", CultureInfo.InvariantCulture);
    }

    private static string FloatOrEmpty(float value)
    {
        return float.IsNaN(value) ? string.Empty : Float(value);
    }

    private static string PositiveIntOrEmpty(int value)
    {
        return value > 0 ? value.ToString(CultureInfo.InvariantCulture) : string.Empty;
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
