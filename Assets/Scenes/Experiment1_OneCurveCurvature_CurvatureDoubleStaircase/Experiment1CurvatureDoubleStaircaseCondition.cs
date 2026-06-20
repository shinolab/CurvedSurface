using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public enum Experiment1CurvatureDoubleStaircaseState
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

public enum Experiment1CurvatureResponse
{
    None = 0,
    FeltFlatterThanScreen = 1,
    FeltMoreCurvedThanScreen = 2,
}

public enum Experiment1CurvatureDirection
{
    None = 0,
    DecreaseKappa = -1,
    IncreaseKappa = 1,
}

public enum Experiment1CurvatureTrackState
{
    Active,
    Finished,
    Aborted,
}

public enum Experiment1CurvatureFinishReason
{
    None,
    TargetReversalsReached,
    Aborted,
}

public struct Experiment1CurvatureStaircaseApplyResult
{
    public float KappaBeforeResponse;
    public float RDisplayBeforeResponseMm;
    public float StepKappa;
    public float StepKappaUsed;
    public Experiment1CurvatureDirection DirectionBeforeResponse;
    public Experiment1CurvatureDirection DirectionAfterResponse;
    public bool IsReversal;
    public int ReversalCount;
    public int ReversalCountBeforeResponse;
    public int ReversalCountAfterResponse;
    public string ReversalKappasSoFar;
    public string ReversalRDisplayMmSoFar;
    public float KappaAfterResponse;
    public float RDisplayAfterResponseMm;
    public Experiment1CurvatureTrackState TrackState;
    public Experiment1CurvatureFinishReason FinishReason;
    public float TrackPSEKappa;
    public float TrackPSERDisplayMm;
    public int TrackTrialIndex;
}

[Serializable]
public sealed class Experiment1CurvatureDoubleStaircaseCondition
{
    public string ConditionId;
    public int CanonicalConditionIndex;
    public int ConditionOrderIndex;
    public float StimulusWidthMm;
    public float ThetaMaxDeg;
    public float ThetaMaxRad;
    public int ConditionSeed;
    public List<string> LowHighPresentationHistory = new List<string>();
    public Experiment1CurvatureDoubleStaircaseTrack LowTrack;
    public Experiment1CurvatureDoubleStaircaseTrack HighTrack;

    public Experiment1CurvatureDoubleStaircaseCondition(
        int canonicalConditionIndex,
        float stimulusWidthMm,
        float thetaMaxDeg,
        int conditionSeed = 0)
    {
        CanonicalConditionIndex = canonicalConditionIndex;
        StimulusWidthMm = Mathf.Max(0.001f, stimulusWidthMm);
        ThetaMaxDeg = Mathf.Clamp(thetaMaxDeg, 0.001f, 90.0f);
        ThetaMaxRad = ThetaMaxDeg * Mathf.Deg2Rad;
        ConditionSeed = conditionSeed;
        ConditionId = string.Format(
            CultureInfo.InvariantCulture,
            "W{0:0}_T{1:0}",
            StimulusWidthMm,
            ThetaMaxDeg);

        LowTrack = new Experiment1CurvatureDoubleStaircaseTrack(
            "Low",
            Experiment1StartType.LowStart,
            "Ascending",
            Experiment1CurvatureDoubleStaircaseDefaults.LowStartKappa);

        HighTrack = new Experiment1CurvatureDoubleStaircaseTrack(
            "High",
            Experiment1StartType.HighStart,
            "Descending",
            Experiment1CurvatureDoubleStaircaseDefaults.HighStartKappa);
    }

    public bool IsFinished => LowTrack.IsFinished && HighTrack.IsFinished;
    public string ProgressText => string.Format(CultureInfo.InvariantCulture, "Condition {0} / 8", ConditionOrderIndex);
    public float ConditionPSEKappa => IsFinished ? (LowTrack.TrackPSEKappa + HighTrack.TrackPSEKappa) * 0.5f : float.NaN;
    public float ConditionPSERDisplayMm => KappaToRadiusMm(ConditionPSEKappa);

    public Experiment1Condition ToHapticCondition(Experiment1StartType startType)
    {
        return new Experiment1Condition(
            CanonicalConditionIndex,
            Experiment1Method.Position,
            StimulusWidthMm,
            ThetaMaxRad,
            startType);
    }

    public List<Experiment1CurvatureDoubleStaircaseTrack> ActiveTracks()
    {
        var tracks = new List<Experiment1CurvatureDoubleStaircaseTrack>(2);
        if (LowTrack.IsActive) tracks.Add(LowTrack);
        if (HighTrack.IsActive) tracks.Add(HighTrack);
        return tracks;
    }

    public void RecordTrackPresentation(Experiment1StartType startType)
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

    public Experiment1CurvatureDoubleStaircaseCondition DeepCopy()
    {
        var copy = new Experiment1CurvatureDoubleStaircaseCondition(
            CanonicalConditionIndex,
            StimulusWidthMm,
            ThetaMaxDeg,
            ConditionSeed)
        {
            ConditionId = ConditionId,
            ConditionOrderIndex = ConditionOrderIndex,
            ThetaMaxRad = ThetaMaxRad,
            LowTrack = LowTrack != null ? LowTrack.DeepCopy() : null,
            HighTrack = HighTrack != null ? HighTrack.DeepCopy() : null,
            LowHighPresentationHistory = LowHighPresentationHistory != null
                ? new List<string>(LowHighPresentationHistory)
                : new List<string>(),
        };

        return copy;
    }

    public static float KappaToRadiusMm(float kappa)
    {
        return float.IsNaN(kappa) || kappa <= 0.0f
            ? float.NaN
            : 1.0f / Mathf.Max(0.000001f, kappa);
    }
}

[Serializable]
public sealed class Experiment1CurvatureDoubleStaircaseTrack
{
    public string TrackLabel;
    public Experiment1StartType StartType;
    public string DirectionProfile;
    public float CurrentKappa;
    public Experiment1CurvatureDirection PreviousDirection = Experiment1CurvatureDirection.None;
    public int ReversalCount;
    public int TrackTrialIndex;
    public List<float> ReversalKappas = new List<float>();
    public Experiment1CurvatureTrackState TrackState = Experiment1CurvatureTrackState.Active;
    public Experiment1CurvatureFinishReason FinishReason = Experiment1CurvatureFinishReason.None;
    public float TrackPSEKappa = float.NaN;
    public float TrackPSERDisplayMm = float.NaN;

    public Experiment1CurvatureDoubleStaircaseTrack(
        string trackLabel,
        Experiment1StartType startType,
        string directionProfile,
        float startKappa)
    {
        TrackLabel = trackLabel;
        StartType = startType;
        DirectionProfile = directionProfile;
        CurrentKappa = ClampKappa(startKappa);
    }

    public bool IsActive => TrackState == Experiment1CurvatureTrackState.Active;
    public bool IsFinished => TrackState == Experiment1CurvatureTrackState.Finished;
    public float CurrentRDisplayMm => Experiment1CurvatureDoubleStaircaseCondition.KappaToRadiusMm(CurrentKappa);
    public float CurrentStepKappa => StepForReversalCount(ReversalCount);

    public Experiment1CurvatureStaircaseApplyResult ApplyResponse(Experiment1CurvatureResponse response)
    {
        var reversalCountBeforeResponse = ReversalCount;
        var stepKappaUsed = StepForReversalCount(reversalCountBeforeResponse);
        var directionAfter = DirectionForResponse(response);
        var result = new Experiment1CurvatureStaircaseApplyResult
        {
            KappaBeforeResponse = CurrentKappa,
            RDisplayBeforeResponseMm = CurrentRDisplayMm,
            StepKappa = stepKappaUsed,
            StepKappaUsed = stepKappaUsed,
            DirectionBeforeResponse = PreviousDirection,
            DirectionAfterResponse = directionAfter,
            ReversalCount = reversalCountBeforeResponse,
            ReversalCountBeforeResponse = reversalCountBeforeResponse,
            ReversalCountAfterResponse = reversalCountBeforeResponse,
            ReversalKappasSoFar = ReversalKappasText(),
            ReversalRDisplayMmSoFar = ReversalRDisplayMmText(),
            KappaAfterResponse = CurrentKappa,
            RDisplayAfterResponseMm = CurrentRDisplayMm,
            TrackState = TrackState,
            FinishReason = FinishReason,
            TrackPSEKappa = TrackPSEKappa,
            TrackPSERDisplayMm = TrackPSERDisplayMm,
            TrackTrialIndex = TrackTrialIndex + 1,
        };

        if (!IsActive || response == Experiment1CurvatureResponse.None || directionAfter == Experiment1CurvatureDirection.None)
        {
            return result;
        }

        var isReversal = PreviousDirection != Experiment1CurvatureDirection.None &&
                         directionAfter != PreviousDirection;
        if (isReversal)
        {
            ReversalKappas.Add(CurrentKappa);
            ReversalCount++;
        }

        CurrentKappa = ClampKappa(CurrentKappa + ((int)directionAfter * stepKappaUsed));
        PreviousDirection = directionAfter;
        TrackTrialIndex++;

        if (ReversalCount >= Experiment1CurvatureDoubleStaircaseDefaults.TargetReversals)
        {
            FinishNormally();
        }

        result.StepKappa = stepKappaUsed;
        result.StepKappaUsed = stepKappaUsed;
        result.IsReversal = isReversal;
        result.ReversalCount = ReversalCount;
        result.ReversalCountBeforeResponse = reversalCountBeforeResponse;
        result.ReversalCountAfterResponse = ReversalCount;
        result.ReversalKappasSoFar = ReversalKappasText();
        result.ReversalRDisplayMmSoFar = ReversalRDisplayMmText();
        result.KappaAfterResponse = CurrentKappa;
        result.RDisplayAfterResponseMm = CurrentRDisplayMm;
        result.TrackState = TrackState;
        result.FinishReason = FinishReason;
        result.TrackPSEKappa = TrackPSEKappa;
        result.TrackPSERDisplayMm = TrackPSERDisplayMm;
        result.TrackTrialIndex = TrackTrialIndex;
        return result;
    }

    public void Abort()
    {
        TrackState = Experiment1CurvatureTrackState.Aborted;
        FinishReason = Experiment1CurvatureFinishReason.Aborted;
    }

    public static Experiment1CurvatureDirection DirectionForResponse(Experiment1CurvatureResponse response)
    {
        switch (response)
        {
            case Experiment1CurvatureResponse.FeltMoreCurvedThanScreen:
                return Experiment1CurvatureDirection.IncreaseKappa;
            case Experiment1CurvatureResponse.FeltFlatterThanScreen:
                return Experiment1CurvatureDirection.DecreaseKappa;
            case Experiment1CurvatureResponse.None:
            default:
                return Experiment1CurvatureDirection.None;
        }
    }

    public static string ResponseCode(Experiment1CurvatureResponse response)
    {
        switch (response)
        {
            case Experiment1CurvatureResponse.FeltMoreCurvedThanScreen:
                return "C";
            case Experiment1CurvatureResponse.FeltFlatterThanScreen:
                return "F";
            case Experiment1CurvatureResponse.None:
            default:
                return string.Empty;
        }
    }

    public static string ResponseLabel(Experiment1CurvatureResponse response)
    {
        switch (response)
        {
            case Experiment1CurvatureResponse.FeltMoreCurvedThanScreen:
                return "FeltMoreCurvedThanScreen";
            case Experiment1CurvatureResponse.FeltFlatterThanScreen:
                return "FeltFlatterThanScreen";
            case Experiment1CurvatureResponse.None:
            default:
                return string.Empty;
        }
    }

    public static float StepForReversalCount(int reversalCount)
    {
        if (reversalCount <= 0) return Experiment1CurvatureDoubleStaircaseDefaults.StepBeforeFirstReversalKappa;
        if (reversalCount < 3) return Experiment1CurvatureDoubleStaircaseDefaults.StepUntilThirdReversalKappa;
        return Experiment1CurvatureDoubleStaircaseDefaults.StepAfterThirdReversalKappa;
    }

    public static float ClampKappa(float kappa)
    {
        return Mathf.Clamp(
            kappa,
            Experiment1CurvatureDoubleStaircaseDefaults.KappaMin,
            Experiment1CurvatureDoubleStaircaseDefaults.KappaMax);
    }

    public string ReversalKappasText()
    {
        return JoinFloatList(ReversalKappas, true);
    }

    public string ReversalRDisplayMmText()
    {
        if (ReversalKappas == null || ReversalKappas.Count == 0)
        {
            return string.Empty;
        }

        var radii = new List<float>(ReversalKappas.Count);
        for (var i = 0; i < ReversalKappas.Count; i++)
        {
            radii.Add(Experiment1CurvatureDoubleStaircaseCondition.KappaToRadiusMm(ReversalKappas[i]));
        }

        return JoinFloatList(radii, true);
    }

    public Experiment1CurvatureDoubleStaircaseTrack DeepCopy()
    {
        var copy = new Experiment1CurvatureDoubleStaircaseTrack(
            TrackLabel,
            StartType,
            DirectionProfile,
            CurrentKappa)
        {
            CurrentKappa = CurrentKappa,
            PreviousDirection = PreviousDirection,
            ReversalCount = ReversalCount,
            TrackTrialIndex = TrackTrialIndex,
            ReversalKappas = ReversalKappas != null ? new List<float>(ReversalKappas) : new List<float>(),
            TrackState = TrackState,
            FinishReason = FinishReason,
            TrackPSEKappa = TrackPSEKappa,
            TrackPSERDisplayMm = TrackPSERDisplayMm,
        };

        return copy;
    }

    private void FinishNormally()
    {
        TrackState = Experiment1CurvatureTrackState.Finished;
        FinishReason = Experiment1CurvatureFinishReason.TargetReversalsReached;
        TrackPSEKappa = MeanLastN(ReversalKappas, 4);
        TrackPSERDisplayMm = Experiment1CurvatureDoubleStaircaseCondition.KappaToRadiusMm(TrackPSEKappa);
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

    private static string JoinFloatList(IList<float> values, bool generalFormat)
    {
        if (values == null || values.Count == 0)
        {
            return string.Empty;
        }

        var parts = new string[values.Count];
        for (var i = 0; i < values.Count; i++)
        {
            parts[i] = generalFormat
                ? values[i].ToString("G9", CultureInfo.InvariantCulture)
                : values[i].ToString("F6", CultureInfo.InvariantCulture);
        }

        return string.Join(";", parts);
    }
}

public static class Experiment1CurvatureDoubleStaircaseDefaults
{
    public const float KappaMin = 0.001000f;
    public const float KappaMax = 0.400000f;
    public const float LowStartKappa = 0.001000f;
    public const float HighStartKappa = 1.0f / 15.0f;
    public const float StepBeforeFirstReversalKappa = 0.010f;
    public const float StepUntilThirdReversalKappa = 0.005f;
    public const float StepAfterThirdReversalKappa = 0.0025f;
    public const int TargetReversals = 6;
    public const float FixedVisualReferenceWidthMm = 30.0f;
    public const float PracticeKappa = 0.020f;
    public const float TempoGuideSpeedMmPerSec = 30.0f;
    public const float TempoGuideHalfRangeFixedMm = 15.0f;
    public const float TempoGuideEndpointPauseFixedSec = 0.2f;

    public static float ScaleBarMmForWidth(float stimulusWidthMm)
    {
        return stimulusWidthMm <= 20.0f ? 10.0f : 30.0f;
    }

    public static float TempoGuideHalfRangeMm(float stimulusWidthMm)
    {
        return TempoGuideHalfRangeFixedMm;
    }

    public static float TempoGuideEndpointPauseSec(float stimulusWidthMm)
    {
        return TempoGuideEndpointPauseFixedSec;
    }
}
