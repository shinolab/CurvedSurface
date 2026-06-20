using System;
using System.Collections.Generic;
using UnityEngine;

public enum Experiment2ToHMethod
{
    Position,
    Strength
}

public enum Experiment2ToHTrialState
{
    ParticipantRegistration = 0,
    PracticeInstruction = 1,
    PracticeStimulus = 2,
    PracticeFinished = 3,
    HeadphoneInstruction = 4,
    MainExperimentInstruction = 5,
    TrialReady = 6,
    StimulusActive = 7,
    InterTrial = 8,
    BreakInstruction = 9,
    ResumeConfirmation = 10,
    Finished = 11,
    Aborted = 12,
    Countdown = 13,
    MovementGuide = 14,
    HapticFocus = 15,
    Response = 16,
}

public enum Experiment2ToHStaircaseProfile
{
    Legacy4Theta = 0,
    ThreeThetaMethodSpecific = 1,
    PositionOnly4Theta = 2,
}

public enum Experiment2ToHThetaPreset
{
    PiOver8,
    PiOver4,
    ThreePiOver8,
    PiOver2,
    Manual
}

public enum Experiment2ToHResponse
{
    None = 0,
    One = 1,
    Two = 2,
}

public enum Experiment2ToHStartType
{
    LowStart = 0,
    HighStart = 1,
}

public enum Experiment2ToHTrackState
{
    Active = 0,
    NormalFinished = 1,
    CensoredLow = 2,
    CensoredHigh = 3,
    Aborted = 4,
}

public enum Experiment2ToHFinishReason
{
    None = 0,
    NormalReversalsReached = 1,
    CensoredLow = 2,
    CensoredHigh = 3,
    Aborted = 4,
}

public enum Experiment2ToHDirection
{
    None = 0,
    Increase = 1,
    Decrease = -1,
}

[Serializable]
public class Experiment2ToHCondition
{
    public int ConditionId;
    public Experiment2ToHMethod Method;
    public float StimulusWidthMm;
    public float ThetaMaxRad;
    public float DistanceMm;

    public Experiment2ToHCondition(
        int conditionId,
        Experiment2ToHMethod method,
        float stimulusWidthMm,
        float thetaMaxRad,
        float distanceMm)
    {
        ConditionId = conditionId;
        Method = method;
        StimulusWidthMm = Mathf.Max(0.001f, stimulusWidthMm);
        ThetaMaxRad = Mathf.Clamp(thetaMaxRad, 0.0001f, Mathf.PI * 0.5f);
        DistanceMm = Mathf.Max(0.0f, distanceMm);
    }

    public int FlagLM => Method == Experiment2ToHMethod.Position ? 0 : 1;
    public float StimulusWidthM => StimulusWidthMm * 0.001f;
    public float DistanceM => DistanceMm * 0.001f;
    public float ThetaMaxDeg => ThetaMaxRad * Mathf.Rad2Deg;
    public float DerivedRadiusMm => 0.5f * StimulusWidthMm / Mathf.Max(0.000001f, Mathf.Sin(ThetaMaxRad));
    public float DerivedHeightMm => 0.5f * StimulusWidthMm * Mathf.Tan(ThetaMaxRad * 0.5f);
    public float DerivedCurvaturePerMm => 1.0f / Mathf.Max(0.000001f, DerivedRadiusMm);

    public override string ToString()
    {
        return $"{ConditionId}: {Method} W={StimulusWidthMm:F1}mm theta={ThetaMaxDeg:F1}deg Distance={DistanceMm:F1}mm";
    }
}

[Serializable]
public class Experiment2ToHTrack
{
    public int TrackId;
    public int TrackOrderId;
    public int ConditionId;
    public Experiment2ToHMethod Method;
    public Experiment2ToHStaircaseProfile Profile;
    public float ThetaMaxRad;
    public Experiment2ToHStartType StartType;

    public float CurrentDistanceMm;
    public float CurrentStepMm;
    public float LowStartMm;
    public float HighStartMm;
    public float DMinMm;
    public float DMaxMm;
    public string StepScheduleType;

    public Experiment2ToHResponse LastResponse;
    public Experiment2ToHDirection LastDirection;
    public Experiment2ToHDirection CurrentDirection;

    public int ReversalCount;
    public List<float> ReversalDistances = new List<float>();
    public int TrialCountInTrack;
    public int TrialCountInStage;
    public int TrialsSinceLastReversal;

    public int BoundaryWarningCount;
    public Experiment2ToHTrackState TrackState;
    public Experiment2ToHFinishReason FinishReason;

    public float TrackThresholdMm = float.NaN;
    public string TrackThresholdSourceReversals = string.Empty;

    public Experiment2ToHTrack(
        int trackId,
        int conditionId,
        Experiment2ToHMethod method,
        float thetaMaxRad,
        Experiment2ToHStartType startType,
        float dMinMm,
        float dMaxMm)
        : this(
            trackId,
            conditionId,
            method,
            thetaMaxRad,
            startType,
            dMinMm,
            dMaxMm,
            Experiment2ToHStaircaseProfile.Legacy4Theta,
            float.NaN)
    {
    }

    public Experiment2ToHTrack(
        int trackId,
        int conditionId,
        Experiment2ToHMethod method,
        float thetaMaxRad,
        Experiment2ToHStartType startType,
        float dMinMm,
        float dMaxMm,
        Experiment2ToHStaircaseProfile profile,
        float highStartMm)
    {
        TrackId = trackId;
        TrackOrderId = trackId;
        ConditionId = conditionId;
        Method = method;
        Profile = profile;
        ThetaMaxRad = Mathf.Clamp(thetaMaxRad, 0.0001f, Mathf.PI * 0.5f);
        StartType = startType;
        DMinMm = Mathf.Max(0.0f, dMinMm);
        DMaxMm = Mathf.Max(DMinMm, dMaxMm);
        LowStartMm = ResolveLowStartMm(method, profile, DMinMm, DMaxMm);
        HighStartMm = ResolveHighStartMm(method, profile, DMinMm, DMaxMm, highStartMm);
        CurrentDistanceMm = startType == Experiment2ToHStartType.LowStart ? LowStartMm : Mathf.Clamp(HighStartMm, DMinMm, DMaxMm);
        CurrentStepMm = StepForReversalCount(method, profile, ReversalCount);
        StepScheduleType = StepScheduleTypeFor(method, profile);
        LastResponse = Experiment2ToHResponse.None;
        LastDirection = Experiment2ToHDirection.None;
        CurrentDirection = Experiment2ToHDirection.None;
        TrackState = Experiment2ToHTrackState.Active;
        FinishReason = Experiment2ToHFinishReason.None;
    }

    public bool IsActive => TrackState == Experiment2ToHTrackState.Active;
    public float StimulusWidthMm => Experiment2ToHStaircaseDefaults.StimulusWidthMm;
    public float ThetaMaxDeg => ThetaMaxRad * Mathf.Rad2Deg;
    public float DerivedRadiusMm => 0.5f * StimulusWidthMm / Mathf.Max(0.000001f, Mathf.Sin(ThetaMaxRad));
    public float DerivedHeightMm => 0.5f * StimulusWidthMm * Mathf.Tan(ThetaMaxRad * 0.5f);
    public float DerivedCurvaturePerMm => 1.0f / Mathf.Max(0.000001f, DerivedRadiusMm);

    public Experiment2ToHCondition ToCondition()
    {
        return new Experiment2ToHCondition(
            ConditionId,
            Method,
            Experiment2ToHStaircaseDefaults.StimulusWidthMm,
            ThetaMaxRad,
            CurrentDistanceMm);
    }

    public void ResetStageTrialCount()
    {
        TrialCountInStage = 0;
    }

    public void ApplyResponse(Experiment2ToHResponse response)
    {
        if (!IsActive || response == Experiment2ToHResponse.None)
        {
            return;
        }

        TrialCountInTrack++;
        TrialCountInStage++;
        TrialsSinceLastReversal++;
        LastResponse = response;
        CurrentDirection = DirectionForResponse(response);

        if (IsOppositeResponseAtLowEndpoint(response))
        {
            RegisterBoundaryWarningOrCensor(Experiment2ToHTrackState.CensoredLow, Experiment2ToHFinishReason.CensoredLow);
            return;
        }

        if (IsOppositeResponseAtHighEndpoint(response))
        {
            RegisterBoundaryWarningOrCensor(Experiment2ToHTrackState.CensoredHigh, Experiment2ToHFinishReason.CensoredHigh);
            return;
        }

        BoundaryWarningCount = 0;

        if (LastDirection != Experiment2ToHDirection.None && CurrentDirection != LastDirection)
        {
            ReversalDistances.Add(CurrentDistanceMm);
            ReversalCount++;
            TrialsSinceLastReversal = 0;
        }

        LastDirection = CurrentDirection;
        CurrentStepMm = StepForReversalCount(Method, Profile, ReversalCount);

        if (ReversalCount >= Experiment2ToHStaircaseDefaults.TargetReversals)
        {
            FinishNormally();
            return;
        }

        var delta = CurrentDirection == Experiment2ToHDirection.Increase ? CurrentStepMm : -CurrentStepMm;
        CurrentDistanceMm = Mathf.Clamp(CurrentDistanceMm + delta, DMinMm, DMaxMm);
    }

    public string ReversalDistancesText()
    {
        if (ReversalDistances == null || ReversalDistances.Count == 0)
        {
            return "none";
        }

        var parts = new string[ReversalDistances.Count];
        for (var i = 0; i < ReversalDistances.Count; i++)
        {
            parts[i] = ReversalDistances[i].ToString("F1", System.Globalization.CultureInfo.InvariantCulture);
        }

        return string.Join(", ", parts);
    }

    public static float StepForReversalCount(int reversalCount)
    {
        return StepForReversalCount(
            Experiment2ToHMethod.Strength,
            Experiment2ToHStaircaseProfile.Legacy4Theta,
            reversalCount);
    }

    public static float StepForReversalCount(
        Experiment2ToHMethod method,
        Experiment2ToHStaircaseProfile profile,
        int reversalCount)
    {
        if (UsesPosition421Schedule(method, profile))
        {
            if (reversalCount <= 0) return 4.0f;
            if (reversalCount == 1) return 2.0f;
            return 1.0f;
        }

        if (reversalCount <= 0) return 8.0f;
        if (reversalCount == 1) return 4.0f;
        return 2.0f;
    }

    public static string StepScheduleTypeFor(
        Experiment2ToHMethod method,
        Experiment2ToHStaircaseProfile profile)
    {
        if (profile == Experiment2ToHStaircaseProfile.PositionOnly4Theta
            && method == Experiment2ToHMethod.Position)
        {
            return "Position_4_2_1_Dmax48";
        }

        if (profile == Experiment2ToHStaircaseProfile.ThreeThetaMethodSpecific
            && method == Experiment2ToHMethod.Position)
        {
            return "Position_4_2_1";
        }

        if (profile == Experiment2ToHStaircaseProfile.ThreeThetaMethodSpecific
            && method == Experiment2ToHMethod.Strength)
        {
            return "Strength_8_4_2";
        }

        return "Legacy_8_4_2";
    }

    public static float LowStartForMethod(
        Experiment2ToHMethod method,
        Experiment2ToHStaircaseProfile profile)
    {
        if (profile == Experiment2ToHStaircaseProfile.PositionOnly4Theta
            && method == Experiment2ToHMethod.Position)
        {
            return 0.0f;
        }

        if (profile == Experiment2ToHStaircaseProfile.ThreeThetaMethodSpecific
            && method == Experiment2ToHMethod.Position)
        {
            return 4.0f;
        }

        if (profile == Experiment2ToHStaircaseProfile.ThreeThetaMethodSpecific
            && method == Experiment2ToHMethod.Strength)
        {
            return 8.0f;
        }

        return Experiment2ToHStaircaseDefaults.DistanceMinMm;
    }

    public static float HighStartForMethod(
        Experiment2ToHMethod method,
        Experiment2ToHStaircaseProfile profile)
    {
        if (profile == Experiment2ToHStaircaseProfile.PositionOnly4Theta
            && method == Experiment2ToHMethod.Position)
        {
            return 24.0f;
        }

        if (profile == Experiment2ToHStaircaseProfile.ThreeThetaMethodSpecific
            && method == Experiment2ToHMethod.Position)
        {
            return 28.0f;
        }

        if (profile == Experiment2ToHStaircaseProfile.ThreeThetaMethodSpecific
            && method == Experiment2ToHMethod.Strength)
        {
            return 48.0f;
        }

        return Experiment2ToHStaircaseDefaults.DistanceMaxMm;
    }

    private static float ResolveLowStartMm(
        Experiment2ToHMethod method,
        Experiment2ToHStaircaseProfile profile,
        float dMinMm,
        float dMaxMm)
    {
        return Mathf.Clamp(LowStartForMethod(method, profile), dMinMm, dMaxMm);
    }

    private static float ResolveHighStartMm(
        Experiment2ToHMethod method,
        Experiment2ToHStaircaseProfile profile,
        float dMinMm,
        float dMaxMm,
        float highStartMm)
    {
        var resolved = float.IsNaN(highStartMm)
            ? HighStartForMethod(method, profile)
            : highStartMm;
        return Mathf.Clamp(resolved, dMinMm, dMaxMm);
    }

    private static bool UsesPosition421Schedule(
        Experiment2ToHMethod method,
        Experiment2ToHStaircaseProfile profile)
    {
        return method == Experiment2ToHMethod.Position
            && (profile == Experiment2ToHStaircaseProfile.ThreeThetaMethodSpecific
                || profile == Experiment2ToHStaircaseProfile.PositionOnly4Theta);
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

    private bool IsOppositeResponseAtLowEndpoint(Experiment2ToHResponse response)
    {
        return IsAtLowEndpoint() && response == Experiment2ToHResponse.Two;
    }

    private bool IsOppositeResponseAtHighEndpoint(Experiment2ToHResponse response)
    {
        return IsAtHighEndpoint() && response == Experiment2ToHResponse.One;
    }

    private bool IsAtLowEndpoint()
    {
        return Mathf.Abs(CurrentDistanceMm - DMinMm) <= 0.0001f;
    }

    private bool IsAtHighEndpoint()
    {
        return Mathf.Abs(CurrentDistanceMm - DMaxMm) <= 0.0001f;
    }

    private void RegisterBoundaryWarningOrCensor(
        Experiment2ToHTrackState censoredState,
        Experiment2ToHFinishReason censoredReason)
    {
        BoundaryWarningCount++;

        if (BoundaryWarningCount < Experiment2ToHStaircaseDefaults.BoundaryConfirmCount)
        {
            return;
        }

        TrackState = censoredState;
        FinishReason = censoredReason;
        TrackThresholdMm = float.NaN;
        TrackThresholdSourceReversals = string.Empty;
    }

    private void FinishNormally()
    {
        TrackState = Experiment2ToHTrackState.NormalFinished;
        FinishReason = Experiment2ToHFinishReason.NormalReversalsReached;
        TrackThresholdMm = CalculateNormalThreshold();
        TrackThresholdSourceReversals = "r3;r4;r5";
    }

    private float CalculateNormalThreshold()
    {
        if (ReversalDistances == null || ReversalDistances.Count < Experiment2ToHStaircaseDefaults.TargetReversals)
        {
            return float.NaN;
        }

        return (ReversalDistances[2] + ReversalDistances[3] + ReversalDistances[4]) / 3.0f;
    }
}

public static class Experiment2ToHStaircaseDefaults
{
    public const float StimulusWidthMm = 10.0f;
    public const float DistanceMinMm = 0.0f;
    public const float DistanceMaxMm = 56.0f;
    public const float ThreeThetaDistanceMaxMm = 64.0f;
    public const float PositionOnly4ThetaDistanceMaxMm = 48.0f;
    public const int TargetReversals = 5;
    public const int StageCount = 5;
    public const int BoundaryConfirmCount = 2;

    public static List<Experiment2ToHTrack> CreateDefaultTracks()
    {
        return CreateDefaultTracks(Experiment2ToHStaircaseProfile.Legacy4Theta);
    }

    public static List<Experiment2ToHTrack> CreateDefaultTracks(Experiment2ToHStaircaseProfile profile)
    {
        var thetaValues = ThetaValuesForProfile(profile);
        var tracks = new List<Experiment2ToHTrack>(TrackCountForProfile(profile));

        var trackId = 1;
        var conditionId = 1;
        AddTracksForMethod(tracks, Experiment2ToHMethod.Position, thetaValues, profile, ref trackId, ref conditionId);

        if (profile != Experiment2ToHStaircaseProfile.PositionOnly4Theta)
        {
            AddTracksForMethod(tracks, Experiment2ToHMethod.Strength, thetaValues, profile, ref trackId, ref conditionId);
        }

        return tracks;
    }

    public static float DistanceMaxMmForProfile(Experiment2ToHStaircaseProfile profile)
    {
        switch (profile)
        {
            case Experiment2ToHStaircaseProfile.ThreeThetaMethodSpecific:
                return ThreeThetaDistanceMaxMm;
            case Experiment2ToHStaircaseProfile.PositionOnly4Theta:
                return PositionOnly4ThetaDistanceMaxMm;
            case Experiment2ToHStaircaseProfile.Legacy4Theta:
            default:
                return DistanceMaxMm;
        }
    }

    public static int TrackCountForProfile(Experiment2ToHStaircaseProfile profile)
    {
        var methodCount = profile == Experiment2ToHStaircaseProfile.PositionOnly4Theta ? 1 : 2;
        return ThetaValuesForProfile(profile).Length * 2 * methodCount;
    }

    public static int ThetaCountForProfile(Experiment2ToHStaircaseProfile profile)
    {
        return ThetaValuesForProfile(profile).Length;
    }

    public static float[] ThetaValuesForProfile(Experiment2ToHStaircaseProfile profile)
    {
        if (profile == Experiment2ToHStaircaseProfile.PositionOnly4Theta)
        {
            return new[]
            {
                25.0f * Mathf.Deg2Rad,
                45.0f * Mathf.Deg2Rad,
                65.0f * Mathf.Deg2Rad,
                85.0f * Mathf.Deg2Rad,
            };
        }

        if (profile == Experiment2ToHStaircaseProfile.ThreeThetaMethodSpecific)
        {
            return new[]
            {
                30.0f * Mathf.Deg2Rad,
                60.0f * Mathf.Deg2Rad,
                90.0f * Mathf.Deg2Rad,
            };
        }

        return new[]
        {
            Mathf.PI / 8.0f,
            Mathf.PI / 4.0f,
            3.0f * Mathf.PI / 8.0f,
            Mathf.PI / 2.0f,
        };
    }

    private static void AddTracksForMethod(
        List<Experiment2ToHTrack> tracks,
        Experiment2ToHMethod method,
        float[] thetaValues,
        Experiment2ToHStaircaseProfile profile,
        ref int trackId,
        ref int conditionId)
    {
        var dMaxMm = DistanceMaxMmForProfile(profile);

        for (var i = 0; i < thetaValues.Length; i++)
        {
            tracks.Add(new Experiment2ToHTrack(
                trackId++,
                conditionId,
                method,
                thetaValues[i],
                Experiment2ToHStartType.LowStart,
                DistanceMinMm,
                dMaxMm,
                profile,
                Experiment2ToHTrack.HighStartForMethod(method, profile)));
            tracks.Add(new Experiment2ToHTrack(
                trackId++,
                conditionId,
                method,
                thetaValues[i],
                Experiment2ToHStartType.HighStart,
                DistanceMinMm,
                dMaxMm,
                profile,
                Experiment2ToHTrack.HighStartForMethod(method, profile)));
            conditionId++;
        }
    }
}

public static class Experiment2ToHTime
{
    public static long UnixMilliseconds()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    public static string TimestampForFile()
    {
        return DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", System.Globalization.CultureInfo.InvariantCulture);
    }

    public static string TimestampForCsv()
    {
        return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", System.Globalization.CultureInfo.InvariantCulture);
    }
}
