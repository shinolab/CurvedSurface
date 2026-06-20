using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public enum Experiment2ToHDoubleStaircaseState
{
    ResumeConfirmation,
    ParticipantRegistration,
    PracticeTrialReady,
    PracticeResponse,
    MainTrialReady,
    MainResponse,
    InterTrial,
    Break,
    Finished,
    Aborted,
}

public enum Experiment2ToHDoubleStaircaseTrackState
{
    Active,
    Finished,
    Aborted,
}

public enum Experiment2ToHDoubleStaircaseFinishReason
{
    None,
    TargetReversalsReached,
    Aborted,
}

public struct Experiment2ToHDoubleStaircaseApplyResult
{
    public float DistanceBeforeResponseMm;
    public float CurrentStepMm;
    public Experiment2ToHDirection DirectionBeforeResponse;
    public Experiment2ToHDirection DirectionAfterResponse;
    public bool IsReversal;
    public int ReversalCount;
    public int ReversalIndex;
    public float ReversalDistanceMm;
    public string ReversalDistancesSoFarMm;
    public float DistanceAfterResponseMm;
    public Experiment2ToHDoubleStaircaseTrackState TrackState;
    public Experiment2ToHDoubleStaircaseFinishReason FinishReason;
    public float TrackThresholdMm;
    public string TrackThresholdSourceReversals;
    public int TrackTrialIndex;
    public bool BoundaryClamped;
    public int BoundaryClampCount;
}

[Serializable]
public sealed class Experiment2ToHDoubleStaircaseCondition
{
    public string ConditionId;
    public int CanonicalConditionIndex;
    public int ConditionOrderIndex;
    public int ConditionCount = 4;
    public float StimulusWidthMm;
    public float ThetaMaxDeg;
    public float ThetaMaxRad;
    public int ConditionSeed;
    public float DMinMm;
    public float DMaxMm;
    public float LowStartMm;
    public float HighStartMm;
    public List<string> LowHighPresentationHistory = new List<string>();
    public Experiment2ToHDoubleStaircaseTrack LowTrack;
    public Experiment2ToHDoubleStaircaseTrack HighTrack;

    public Experiment2ToHDoubleStaircaseCondition(
        int canonicalConditionIndex,
        string conditionId,
        float thetaMaxDeg,
        int conditionSeed,
        float stimulusWidthMm,
        float dMinMm,
        float dMaxMm,
        float lowStartMm,
        float highStartMm)
    {
        CanonicalConditionIndex = canonicalConditionIndex;
        ConditionId = string.IsNullOrWhiteSpace(conditionId)
            ? string.Format(CultureInfo.InvariantCulture, "T{0:0}", thetaMaxDeg)
            : conditionId.Trim();
        StimulusWidthMm = Mathf.Max(0.001f, stimulusWidthMm);
        ThetaMaxDeg = Mathf.Clamp(thetaMaxDeg, 0.001f, 90.0f);
        ThetaMaxRad = ThetaMaxDeg * Mathf.Deg2Rad;
        ConditionSeed = conditionSeed;
        DMinMm = Mathf.Max(0.0f, dMinMm);
        DMaxMm = Mathf.Max(DMinMm, dMaxMm);
        LowStartMm = Mathf.Clamp(lowStartMm, DMinMm, DMaxMm);
        HighStartMm = Mathf.Clamp(highStartMm, DMinMm, DMaxMm);

        LowTrack = new Experiment2ToHDoubleStaircaseTrack(
            "Low",
            Experiment2ToHStartType.LowStart,
            "Ascending",
            LowStartMm,
            DMinMm,
            DMaxMm);

        HighTrack = new Experiment2ToHDoubleStaircaseTrack(
            "High",
            Experiment2ToHStartType.HighStart,
            "Descending",
            HighStartMm,
            DMinMm,
            DMaxMm);
    }

    public bool IsFinished => LowTrack.IsFinished && HighTrack.IsFinished;
    public string ProgressText => string.Format(
        CultureInfo.InvariantCulture,
        "Condition {0} / {1}",
        ConditionOrderIndex,
        Mathf.Max(1, ConditionCount));
    public float ConditionThresholdMm => IsFinished ? (LowTrack.TrackThresholdMm + HighTrack.TrackThresholdMm) * 0.5f : float.NaN;

    public Experiment2ToHCondition ToHapticCondition(Experiment2ToHStartType startType)
    {
        var track = startType == Experiment2ToHStartType.LowStart ? LowTrack : HighTrack;
        return ToHapticCondition(track);
    }

    public Experiment2ToHCondition ToHapticCondition(Experiment2ToHDoubleStaircaseTrack track)
    {
        return new Experiment2ToHCondition(
            CanonicalConditionIndex,
            Experiment2ToHMethod.Position,
            StimulusWidthMm,
            ThetaMaxRad,
            track != null ? track.CurrentDistanceMm : LowStartMm);
    }

    public List<Experiment2ToHDoubleStaircaseTrack> ActiveTracks()
    {
        var tracks = new List<Experiment2ToHDoubleStaircaseTrack>(2);
        if (LowTrack.IsActive) tracks.Add(LowTrack);
        if (HighTrack.IsActive) tracks.Add(HighTrack);
        return tracks;
    }

    public void RecordTrackPresentation(Experiment2ToHStartType startType)
    {
        if (LowHighPresentationHistory == null)
        {
            LowHighPresentationHistory = new List<string>();
        }

        LowHighPresentationHistory.Add(startType.ToString());
    }

    public string LowHighPresentationHistoryText()
    {
        return LowHighPresentationHistory == null || LowHighPresentationHistory.Count == 0
            ? string.Empty
            : string.Join(";", LowHighPresentationHistory.ToArray());
    }

    public Experiment2ToHDoubleStaircaseCondition DeepCopy()
    {
        return new Experiment2ToHDoubleStaircaseCondition(
            CanonicalConditionIndex,
            ConditionId,
            ThetaMaxDeg,
            ConditionSeed,
            StimulusWidthMm,
            DMinMm,
            DMaxMm,
            LowStartMm,
            HighStartMm)
        {
            ConditionOrderIndex = ConditionOrderIndex,
            ConditionCount = ConditionCount,
            ThetaMaxRad = ThetaMaxRad,
            LowTrack = LowTrack != null ? LowTrack.DeepCopy() : null,
            HighTrack = HighTrack != null ? HighTrack.DeepCopy() : null,
            LowHighPresentationHistory = LowHighPresentationHistory != null
                ? new List<string>(LowHighPresentationHistory)
                : new List<string>(),
        };
    }
}

[Serializable]
public sealed class Experiment2ToHDoubleStaircaseTrack
{
    public string TrackLabel;
    public Experiment2ToHStartType StartType;
    public string DirectionProfile;
    public float CurrentDistanceMm;
    public float DMinMm;
    public float DMaxMm;
    public Experiment2ToHDirection PreviousDirection = Experiment2ToHDirection.None;
    public int ReversalCount;
    public int TrackTrialIndex;
    public int BoundaryClampCount;
    public List<float> ReversalDistancesMm = new List<float>();
    public Experiment2ToHDoubleStaircaseTrackState TrackState = Experiment2ToHDoubleStaircaseTrackState.Active;
    public Experiment2ToHDoubleStaircaseFinishReason FinishReason = Experiment2ToHDoubleStaircaseFinishReason.None;
    public float TrackThresholdMm = float.NaN;
    public string TrackThresholdSourceReversals = string.Empty;

    public Experiment2ToHDoubleStaircaseTrack(
        string trackLabel,
        Experiment2ToHStartType startType,
        string directionProfile,
        float startDistanceMm,
        float dMinMm,
        float dMaxMm)
    {
        TrackLabel = string.IsNullOrWhiteSpace(trackLabel) ? startType.ToString() : trackLabel.Trim();
        StartType = startType;
        DirectionProfile = string.IsNullOrWhiteSpace(directionProfile) ? string.Empty : directionProfile.Trim();
        DMinMm = Mathf.Max(0.0f, dMinMm);
        DMaxMm = Mathf.Max(DMinMm, dMaxMm);
        CurrentDistanceMm = ClampDistance(startDistanceMm);
    }

    public bool IsActive => TrackState == Experiment2ToHDoubleStaircaseTrackState.Active;
    public bool IsFinished => TrackState == Experiment2ToHDoubleStaircaseTrackState.Finished;
    public float CurrentStepMm => StepForReversalCount(ReversalCount);

    public Experiment2ToHDoubleStaircaseApplyResult ApplyResponse(Experiment2ToHResponse response)
    {
        var directionAfter = DirectionForResponse(response);
        var result = new Experiment2ToHDoubleStaircaseApplyResult
        {
            DistanceBeforeResponseMm = CurrentDistanceMm,
            CurrentStepMm = CurrentStepMm,
            DirectionBeforeResponse = PreviousDirection,
            DirectionAfterResponse = directionAfter,
            ReversalCount = ReversalCount,
            ReversalIndex = 0,
            ReversalDistanceMm = float.NaN,
            ReversalDistancesSoFarMm = ReversalDistancesText(),
            DistanceAfterResponseMm = CurrentDistanceMm,
            TrackState = TrackState,
            FinishReason = FinishReason,
            TrackThresholdMm = TrackThresholdMm,
            TrackThresholdSourceReversals = TrackThresholdSourceReversals,
            TrackTrialIndex = TrackTrialIndex + 1,
            BoundaryClampCount = BoundaryClampCount,
        };

        if (!IsActive || response == Experiment2ToHResponse.None || directionAfter == Experiment2ToHDirection.None)
        {
            return result;
        }

        var isReversal = PreviousDirection != Experiment2ToHDirection.None &&
                         directionAfter != PreviousDirection;
        if (isReversal)
        {
            ReversalDistancesMm.Add(CurrentDistanceMm);
            ReversalCount++;
            result.ReversalIndex = ReversalCount;
            result.ReversalDistanceMm = CurrentDistanceMm;
        }

        var stepMm = StepForReversalCount(ReversalCount);
        var proposedDistance = CurrentDistanceMm + ((int)directionAfter * stepMm);
        var clampedDistance = ClampDistance(proposedDistance);
        var boundaryClamped = Mathf.Abs(proposedDistance - clampedDistance) > 0.0001f;
        if (boundaryClamped)
        {
            BoundaryClampCount++;
        }

        CurrentDistanceMm = clampedDistance;
        PreviousDirection = directionAfter;
        TrackTrialIndex++;

        if (ReversalCount >= Experiment2ToHDoubleStaircaseDefaults.TargetReversals)
        {
            FinishNormally();
        }

        result.CurrentStepMm = stepMm;
        result.IsReversal = isReversal;
        result.ReversalCount = ReversalCount;
        result.ReversalDistancesSoFarMm = ReversalDistancesText();
        result.DistanceAfterResponseMm = CurrentDistanceMm;
        result.TrackState = TrackState;
        result.FinishReason = FinishReason;
        result.TrackThresholdMm = TrackThresholdMm;
        result.TrackThresholdSourceReversals = TrackThresholdSourceReversals;
        result.TrackTrialIndex = TrackTrialIndex;
        result.BoundaryClamped = boundaryClamped;
        result.BoundaryClampCount = BoundaryClampCount;
        return result;
    }

    public void Abort()
    {
        TrackState = Experiment2ToHDoubleStaircaseTrackState.Aborted;
        FinishReason = Experiment2ToHDoubleStaircaseFinishReason.Aborted;
    }

    public Experiment2ToHDoubleStaircaseTrack DeepCopy()
    {
        return new Experiment2ToHDoubleStaircaseTrack(
            TrackLabel,
            StartType,
            DirectionProfile,
            CurrentDistanceMm,
            DMinMm,
            DMaxMm)
        {
            CurrentDistanceMm = CurrentDistanceMm,
            PreviousDirection = PreviousDirection,
            ReversalCount = ReversalCount,
            TrackTrialIndex = TrackTrialIndex,
            BoundaryClampCount = BoundaryClampCount,
            ReversalDistancesMm = ReversalDistancesMm != null
                ? new List<float>(ReversalDistancesMm)
                : new List<float>(),
            TrackState = TrackState,
            FinishReason = FinishReason,
            TrackThresholdMm = TrackThresholdMm,
            TrackThresholdSourceReversals = TrackThresholdSourceReversals,
        };
    }

    public static Experiment2ToHDirection DirectionForResponse(Experiment2ToHResponse response)
    {
        switch (response)
        {
            case Experiment2ToHResponse.One:
                return Experiment2ToHDirection.Increase;
            case Experiment2ToHResponse.Two:
                return Experiment2ToHDirection.Decrease;
            case Experiment2ToHResponse.None:
            default:
                return Experiment2ToHDirection.None;
        }
    }

    public static string ResponseCode(Experiment2ToHResponse response)
    {
        switch (response)
        {
            case Experiment2ToHResponse.One:
                return "One";
            case Experiment2ToHResponse.Two:
                return "Two";
            case Experiment2ToHResponse.None:
            default:
                return string.Empty;
        }
    }

    public static string ResponseLabel(Experiment2ToHResponse response)
    {
        return ResponseCode(response);
    }

    public static float StepForReversalCount(int reversalCount)
    {
        if (reversalCount <= 0) return Experiment2ToHDoubleStaircaseDefaults.StepBeforeFirstReversalMm;
        if (reversalCount < 3) return Experiment2ToHDoubleStaircaseDefaults.StepUntilThirdReversalMm;
        return Experiment2ToHDoubleStaircaseDefaults.StepAfterThirdReversalMm;
    }

    public string ReversalDistancesText()
    {
        return JoinFloatList(ReversalDistancesMm);
    }

    private float ClampDistance(float distanceMm)
    {
        return Mathf.Clamp(distanceMm, DMinMm, DMaxMm);
    }

    private void FinishNormally()
    {
        TrackState = Experiment2ToHDoubleStaircaseTrackState.Finished;
        FinishReason = Experiment2ToHDoubleStaircaseFinishReason.TargetReversalsReached;
        TrackThresholdMm = MeanLastN(ReversalDistancesMm, 4);
        TrackThresholdSourceReversals = Experiment2ToHDoubleStaircaseDefaults.TrackThresholdSourceReversals;
    }

    private static float MeanLastN(IList<float> values, int count)
    {
        if (values == null || values.Count == 0)
        {
            return float.NaN;
        }

        var start = Mathf.Max(0, values.Count - Mathf.Max(1, count));
        var sum = 0.0f;
        var n = 0;
        for (var i = start; i < values.Count; i++)
        {
            sum += values[i];
            n++;
        }

        return n > 0 ? sum / n : float.NaN;
    }

    private static string JoinFloatList(IList<float> values)
    {
        if (values == null || values.Count == 0)
        {
            return string.Empty;
        }

        var parts = new string[values.Count];
        for (var i = 0; i < values.Count; i++)
        {
            parts[i] = values[i].ToString("G9", CultureInfo.InvariantCulture);
        }

        return string.Join(";", parts);
    }
}

public static class Experiment2ToHDoubleStaircaseDefaults
{
    public const float StimulusWidthMm = 10.0f;
    public const float DistanceMinMm = 0.0f;
    public const float DistanceMaxMm = 48.0f;
    public const float LowStartMm = 0.0f;
    public const float HighStartMm = 24.0f;
    public const float StepBeforeFirstReversalMm = 2.0f;
    public const float StepUntilThirdReversalMm = 1.0f;
    public const float StepAfterThirdReversalMm = 0.5f;
    public const int TargetReversals = 6;
    public const float TempoGuideSpeedMmPerSec = 30.0f;
    public const float TempoGuideHalfRangeMm = 15.0f;
    public const float TempoGuideEndpointPauseSec = 0.2f;
    public const string StepScheduleType = "Distance_2_1_0p5_TargetR6";
    public const string TrackThresholdSourceReversals = "r3;r4;r5;r6";
}
