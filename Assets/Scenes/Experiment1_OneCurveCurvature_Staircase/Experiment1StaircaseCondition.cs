using System;
using System.Collections.Generic;
using UnityEngine;

public enum Experiment1StaircaseResponse
{
    None = 0,
    VisualFlatterThanTactile = 1,
    VisualMoreCurvedThanTactile = 2,
}

public enum Experiment1StaircaseDirection
{
    None = 0,
    DecreaseX = -1,
    IncreaseX = 1,
}

public enum Experiment1StaircaseTrackState
{
    Active = 0,
    Finished = 1,
    Aborted = 2,
}

public enum Experiment1StaircaseFinishReason
{
    None = 0,
    TargetReversalsReached = 1,
    Aborted = 2,
    CensoredMinX = 3,
    CensoredMaxX = 4,
}

public enum Experiment1StaircaseTrialState
{
    ParticipantRegistration,
    PracticeInstruction,
    PracticeStimulus,
    PracticeFinished,
    HeadphoneInstruction,
    MainExperimentInstruction,
    ResumeConfirmation,
    BreakInstruction,
    TrialReady,
    StimulusActive,
    ResponseConfirmed,
    InterTrial,
    Finished,
    Aborted,
}

public struct Experiment1StaircaseApplyResult
{
    public float XBeforeResponse;
    public float RDisplayBeforeResponseMm;
    public float MatchedVisualCurvatureBeforeResponse;
    public float StepX;
    public Experiment1StaircaseDirection DirectionBeforeResponse;
    public Experiment1StaircaseDirection DirectionAfterResponse;
    public float XAfterResponse;
    public float RDisplayAfterResponseMm;
    public float MatchedVisualCurvatureAfterResponse;
    public bool IsReversal;
    public int ReversalCount;
    public int ReversalIndex;
    public float ReversalX;
    public string ReversalXsSoFar;
    public string ReversalRDisplayMmSoFar;
    public Experiment1StaircaseTrackState TrackState;
    public Experiment1StaircaseFinishReason FinishReason;
    public float TrackPSEX;
    public float TrackPSERDisplayMm;
    public float TrackPSEMatchedVisualCurvature;
    public bool IsCensored;
    public string CensorType;
    public int ConsecutiveEndpointClampCount;
    public string LastEndpointClampType;
    public bool TrackPSEIsCensored;
    public string TrackPSECensorDirection;
}

[Serializable]
public sealed class Experiment1StaircaseTrack
{
    public int TrackId;
    public int TrackOrderId;
    public int ConditionId;
    public Experiment1Method Method;
    public float StimulusWidthMm;
    public float ThetaMaxDeg;
    public float ThetaMaxRad;
    public Experiment1StartType StartType;

    public float CurrentX;
    public Experiment1StaircaseDirection PreviousDirection;
    public float CurrentStepX;
    public int ReversalCount;
    public int TrialsSinceLastReversal;
    public List<float> ReversalXs = new List<float>();
    public Experiment1StaircaseTrackState TrackState;
    public Experiment1StaircaseFinishReason FinishReason;
    public float TrackPSEX = float.NaN;
    public float TrackPSERDisplayMm = float.NaN;
    public float TrackPSEMatchedVisualCurvature = float.NaN;
    public bool IsCensored;
    public string CensorType = "None";
    public int ConsecutiveEndpointClampCount;
    public string LastEndpointClampType = "None";
    public bool TrackPSEIsCensored;
    public string TrackPSECensorDirection = "None";
    public int TotalResponseCountForTrack;
    public string LastResponseCode = string.Empty;
    public Experiment1StaircaseDirection LastDirectionAfterResponse;
    public int LastUpdatedGlobalTrialIndex;

    public Experiment1StaircaseTrack(
        int trackId,
        int conditionId,
        Experiment1Method method,
        float stimulusWidthMm,
        float thetaMaxDeg,
        Experiment1StartType startType,
        int trackOrderId = 0)
    {
        TrackId = trackId;
        TrackOrderId = trackOrderId > 0 ? trackOrderId : trackId;
        ConditionId = conditionId;
        Method = method;
        StimulusWidthMm = Mathf.Max(0.001f, stimulusWidthMm);
        ThetaMaxDeg = Mathf.Clamp(thetaMaxDeg, 0.001f, 90.0f);
        ThetaMaxRad = ThetaMaxDeg * Mathf.Deg2Rad;
        StartType = startType;

        // HighStart uses R=25 mm; LowStart represents R=1000 mm within the R=25..2000 mm visual range.
        CurrentX = startType == Experiment1StartType.HighStart ? 0.0f : Experiment1StaircaseDefaults.LowStartX;
        PreviousDirection = Experiment1StaircaseDirection.None;
        CurrentStepX = StepForReversalCount(0);
        TrialsSinceLastReversal = 0;
        TrackState = Experiment1StaircaseTrackState.Active;
        FinishReason = Experiment1StaircaseFinishReason.None;
        IsCensored = false;
        CensorType = "None";
        ConsecutiveEndpointClampCount = 0;
        LastEndpointClampType = "None";
        TrackPSEIsCensored = false;
        TrackPSECensorDirection = "None";
        TotalResponseCountForTrack = 0;
        LastResponseCode = string.Empty;
        LastDirectionAfterResponse = Experiment1StaircaseDirection.None;
        LastUpdatedGlobalTrialIndex = 0;
    }

    public bool IsFinished => TrackState == Experiment1StaircaseTrackState.Finished;
    public bool IsActive => TrackState == Experiment1StaircaseTrackState.Active;
    public float RDisplayMm => RadiusDisplayMmFromX(CurrentX);
    public float MatchedVisualCurvature => MatchedVisualCurvatureFromX(CurrentX);

    public Experiment1Condition ToCondition()
    {
        return new Experiment1Condition(
            ConditionId,
            Method,
            StimulusWidthMm,
            ThetaMaxRad,
            StartType);
    }

    public Experiment1StaircaseApplyResult ApplyResponse(Experiment1StaircaseResponse response)
    {
        var result = new Experiment1StaircaseApplyResult
        {
            XBeforeResponse = CurrentX,
            RDisplayBeforeResponseMm = RadiusDisplayMmFromX(CurrentX),
            MatchedVisualCurvatureBeforeResponse = MatchedVisualCurvatureFromX(CurrentX),
            DirectionBeforeResponse = PreviousDirection,
            ReversalX = float.NaN,
            TrackPSEX = TrackPSEX,
            TrackPSERDisplayMm = TrackPSERDisplayMm,
            TrackPSEMatchedVisualCurvature = TrackPSEMatchedVisualCurvature,
            ConsecutiveEndpointClampCount = ConsecutiveEndpointClampCount,
            LastEndpointClampType = LastEndpointClampType,
            TrackPSEIsCensored = TrackPSEIsCensored,
            TrackPSECensorDirection = TrackPSECensorDirection,
        };

        if (!IsActive || response == Experiment1StaircaseResponse.None)
        {
            result.StepX = CurrentStepX;
            result.DirectionAfterResponse = Experiment1StaircaseDirection.None;
            result.XAfterResponse = CurrentX;
            result.RDisplayAfterResponseMm = RadiusDisplayMmFromX(CurrentX);
            result.MatchedVisualCurvatureAfterResponse = MatchedVisualCurvatureFromX(CurrentX);
            result.ReversalCount = ReversalCount;
            result.ReversalXsSoFar = ReversalXsText();
            result.ReversalRDisplayMmSoFar = ReversalRDisplayMmText();
            result.TrackState = TrackState;
            result.FinishReason = FinishReason;
            result.IsCensored = false;
            result.CensorType = "None";
            result.ConsecutiveEndpointClampCount = ConsecutiveEndpointClampCount;
            result.LastEndpointClampType = LastEndpointClampType;
            result.TrackPSEIsCensored = TrackPSEIsCensored;
            result.TrackPSECensorDirection = TrackPSECensorDirection;
            return result;
        }

        var currentDirection = DirectionForResponse(response);
        var isReversal = PreviousDirection != Experiment1StaircaseDirection.None &&
                         currentDirection != PreviousDirection;

        if (isReversal)
        {
            ReversalXs.Add(CurrentX);
            ReversalCount++;
            TrialsSinceLastReversal = 0;
        }
        else
        {
            TrialsSinceLastReversal++;
        }

        CurrentStepX = StepForReversalCount(ReversalCount);
        var delta = currentDirection == Experiment1StaircaseDirection.DecreaseX
            ? -CurrentStepX
            : CurrentStepX;

        var unclampedX = CurrentX + delta;
        var clampedX = Mathf.Clamp01(unclampedX);
        var endpointClamped = !Mathf.Approximately(unclampedX, clampedX);
        CurrentX = clampedX;
        PreviousDirection = currentDirection;
        IsCensored = endpointClamped;
        CensorType = endpointClamped ? EndpointClampTypeForDirection(currentDirection) : "None";
        UpdateEndpointClampState(endpointClamped, CensorType);

        if (endpointClamped &&
            ConsecutiveEndpointClampCount >= Experiment1StaircaseDefaults.EndpointCensorFinishThreshold)
        {
            FinishCensored(CensorType);
        }
        else if (ReversalCount >= Experiment1StaircaseDefaults.TargetReversals)
        {
            FinishNormally();
        }

        result.StepX = CurrentStepX;
        result.DirectionAfterResponse = currentDirection;
        result.XAfterResponse = CurrentX;
        result.RDisplayAfterResponseMm = RadiusDisplayMmFromX(CurrentX);
        result.MatchedVisualCurvatureAfterResponse = MatchedVisualCurvatureFromX(CurrentX);
        result.IsReversal = isReversal;
        result.ReversalCount = ReversalCount;
        result.ReversalIndex = isReversal ? ReversalCount : 0;
        result.ReversalX = isReversal && ReversalXs.Count > 0 ? ReversalXs[ReversalXs.Count - 1] : float.NaN;
        result.ReversalXsSoFar = ReversalXsText();
        result.ReversalRDisplayMmSoFar = ReversalRDisplayMmText();
        result.TrackState = TrackState;
        result.FinishReason = FinishReason;
        result.TrackPSEX = TrackPSEX;
        result.TrackPSERDisplayMm = TrackPSERDisplayMm;
        result.TrackPSEMatchedVisualCurvature = TrackPSEMatchedVisualCurvature;
        result.IsCensored = IsCensored;
        result.CensorType = CensorType;
        result.ConsecutiveEndpointClampCount = ConsecutiveEndpointClampCount;
        result.LastEndpointClampType = LastEndpointClampType;
        result.TrackPSEIsCensored = TrackPSEIsCensored;
        result.TrackPSECensorDirection = TrackPSECensorDirection;
        return result;
    }

    public string ReversalXsText()
    {
        if (ReversalXs == null || ReversalXs.Count == 0)
        {
            return string.Empty;
        }

        var parts = new string[ReversalXs.Count];
        for (var i = 0; i < ReversalXs.Count; i++)
        {
            parts[i] = ReversalXs[i].ToString("G9", System.Globalization.CultureInfo.InvariantCulture);
        }

        return string.Join(";", parts);
    }

    public string ReversalRDisplayMmText()
    {
        if (ReversalXs == null || ReversalXs.Count == 0)
        {
            return string.Empty;
        }

        var parts = new string[ReversalXs.Count];
        for (var i = 0; i < ReversalXs.Count; i++)
        {
            parts[i] = RadiusDisplayMmFromX(ReversalXs[i]).ToString("G9", System.Globalization.CultureInfo.InvariantCulture);
        }

        return string.Join(";", parts);
    }

    public Experiment1StaircaseTrack DeepCopy()
    {
        var copy = new Experiment1StaircaseTrack(
            TrackId,
            ConditionId,
            Method,
            StimulusWidthMm,
            ThetaMaxDeg,
            StartType,
            TrackOrderId);

        copy.CurrentX = CurrentX;
        copy.PreviousDirection = PreviousDirection;
        copy.CurrentStepX = CurrentStepX;
        copy.ReversalCount = ReversalCount;
        copy.TrialsSinceLastReversal = TrialsSinceLastReversal;
        copy.ReversalXs = ReversalXs != null ? new List<float>(ReversalXs) : new List<float>();
        copy.TrackState = TrackState;
        copy.FinishReason = FinishReason;
        copy.TrackPSEX = TrackPSEX;
        copy.TrackPSERDisplayMm = TrackPSERDisplayMm;
        copy.TrackPSEMatchedVisualCurvature = TrackPSEMatchedVisualCurvature;
        copy.IsCensored = IsCensored;
        copy.CensorType = CensorType;
        copy.ConsecutiveEndpointClampCount = ConsecutiveEndpointClampCount;
        copy.LastEndpointClampType = LastEndpointClampType;
        copy.TrackPSEIsCensored = TrackPSEIsCensored;
        copy.TrackPSECensorDirection = TrackPSECensorDirection;
        copy.TotalResponseCountForTrack = TotalResponseCountForTrack;
        copy.LastResponseCode = LastResponseCode;
        copy.LastDirectionAfterResponse = LastDirectionAfterResponse;
        copy.LastUpdatedGlobalTrialIndex = LastUpdatedGlobalTrialIndex;
        return copy;
    }

    public static float StepForReversalCount(int reversalCount)
    {
        if (reversalCount <= 0) return 0.32f;
        if (reversalCount == 1) return 0.08f;
        return 0.02f;
    }

    public static Experiment1StaircaseDirection DirectionForResponse(Experiment1StaircaseResponse response)
    {
        switch (response)
        {
            case Experiment1StaircaseResponse.VisualFlatterThanTactile:
                return Experiment1StaircaseDirection.DecreaseX;
            case Experiment1StaircaseResponse.VisualMoreCurvedThanTactile:
                return Experiment1StaircaseDirection.IncreaseX;
            case Experiment1StaircaseResponse.None:
            default:
                return Experiment1StaircaseDirection.None;
        }
    }

    public static string ResponseLabel(Experiment1StaircaseResponse response)
    {
        switch (response)
        {
            case Experiment1StaircaseResponse.VisualFlatterThanTactile:
                return "VisualFlatterThanTactile";
            case Experiment1StaircaseResponse.VisualMoreCurvedThanTactile:
                return "VisualMoreCurvedThanTactile";
            case Experiment1StaircaseResponse.None:
            default:
                return string.Empty;
        }
    }

    public static string ResponseCode(Experiment1StaircaseResponse response)
    {
        switch (response)
        {
            case Experiment1StaircaseResponse.VisualFlatterThanTactile:
                return "F";
            case Experiment1StaircaseResponse.VisualMoreCurvedThanTactile:
                return "C";
            case Experiment1StaircaseResponse.None:
            default:
                return string.Empty;
        }
    }

    public static float RadiusDisplayMmFromX(float x)
    {
        return Experiment1StaircaseDefaults.DisplayRadiusMinMm *
               Mathf.Pow(Experiment1StaircaseDefaults.DisplayRadiusMaxMm / Experiment1StaircaseDefaults.DisplayRadiusMinMm, Mathf.Clamp01(x));
    }

    public static float MatchedVisualCurvatureFromX(float x)
    {
        return 1.0f / Mathf.Max(0.000001f, RadiusDisplayMmFromX(x));
    }

    private static string EndpointClampTypeForDirection(Experiment1StaircaseDirection direction)
    {
        return direction == Experiment1StaircaseDirection.DecreaseX
            ? "EndpointClampMin"
            : "EndpointClampMax";
    }

    private void UpdateEndpointClampState(bool endpointClamped, string endpointClampType)
    {
        if (!endpointClamped)
        {
            ConsecutiveEndpointClampCount = 0;
            LastEndpointClampType = "None";
            return;
        }

        if (string.Equals(LastEndpointClampType, endpointClampType, StringComparison.Ordinal))
        {
            ConsecutiveEndpointClampCount++;
        }
        else
        {
            LastEndpointClampType = endpointClampType;
            ConsecutiveEndpointClampCount = 1;
        }
    }

    private void FinishCensored(string endpointClampType)
    {
        var isMin = string.Equals(endpointClampType, "EndpointClampMin", StringComparison.Ordinal);
        TrackState = Experiment1StaircaseTrackState.Finished;
        FinishReason = isMin
            ? Experiment1StaircaseFinishReason.CensoredMinX
            : Experiment1StaircaseFinishReason.CensoredMaxX;
        TrackPSEX = isMin ? 0.0f : 1.0f;
        TrackPSERDisplayMm = isMin
            ? Experiment1StaircaseDefaults.DisplayRadiusMinMm
            : Experiment1StaircaseDefaults.DisplayRadiusMaxMm;
        TrackPSEMatchedVisualCurvature = 1.0f / Mathf.Max(0.000001f, TrackPSERDisplayMm);
        IsCensored = true;
        CensorType = endpointClampType;
        TrackPSEIsCensored = true;
        TrackPSECensorDirection = isMin ? "BelowMinX" : "AboveMaxX";
    }

    private void FinishNormally()
    {
        TrackState = Experiment1StaircaseTrackState.Finished;
        FinishReason = Experiment1StaircaseFinishReason.TargetReversalsReached;
        TrackPSEIsCensored = false;
        TrackPSECensorDirection = "None";

        if (ReversalXs != null && ReversalXs.Count >= Experiment1StaircaseDefaults.TargetReversals)
        {
            TrackPSEX = (ReversalXs[2] + ReversalXs[3] + ReversalXs[4]) / 3.0f;
            TrackPSERDisplayMm = RadiusDisplayMmFromX(TrackPSEX);
            TrackPSEMatchedVisualCurvature = 1.0f / Mathf.Max(0.000001f, TrackPSERDisplayMm);
        }
        else
        {
            TrackPSEX = float.NaN;
            TrackPSERDisplayMm = float.NaN;
            TrackPSEMatchedVisualCurvature = float.NaN;
        }
    }
}

public static class Experiment1StaircaseDefaults
{
    public const float DisplayRadiusMinMm = 25.0f;
    public const float DisplayRadiusMaxMm = 2000.0f;
    public const float LowStartRDisplayMm = 1000.0f;
    public const int TargetReversals = 5;
    public const int EndpointCensorFinishThreshold = 2;
    public const string VisualRangeProfile = "R25_R2000";
    public const string StaircaseProfileVersion = "Experiment1_260604_R25_R2000_LowStart1000_Censor2";

    public static float LowStartX =>
        Mathf.Clamp01(Mathf.Log(LowStartRDisplayMm / DisplayRadiusMinMm) /
                      Mathf.Log(DisplayRadiusMaxMm / DisplayRadiusMinMm));

    private static readonly float[] StimulusWidthsMm = { 10.0f, 30.0f, 50.0f };
    private static readonly float[] ThetaMaxDeg = { 30.0f, 60.0f, 90.0f };
    private static readonly Experiment1Method[] Methods =
    {
        Experiment1Method.Position,
        Experiment1Method.Strength
    };
    private static readonly Experiment1StartType[] StartTypes =
    {
        Experiment1StartType.LowStart,
        Experiment1StartType.HighStart
    };

    public static List<Experiment1StaircaseTrack> CreateDefaultTracks(int randomSeed)
    {
        var tracks = new List<Experiment1StaircaseTrack>(36);
        var trackId = 1;
        var conditionId = 1;

        foreach (var stimulusWidthMm in StimulusWidthsMm)
        {
            foreach (var thetaMaxDeg in ThetaMaxDeg)
            {
                foreach (var method in Methods)
                {
                    foreach (var startType in StartTypes)
                    {
                        tracks.Add(new Experiment1StaircaseTrack(
                            trackId++,
                            conditionId,
                            method,
                            stimulusWidthMm,
                            thetaMaxDeg,
                            startType));
                    }

                    conditionId++;
                }
            }
        }

        Shuffle(tracks, randomSeed);
        for (var i = 0; i < tracks.Count; i++)
        {
            tracks[i].TrackId = i + 1;
        }

        return tracks;
    }

    private static void Shuffle<T>(IList<T> list, int seed)
    {
        var random = new System.Random(seed);

        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
