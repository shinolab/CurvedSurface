using System;
using UnityEngine;

public enum Experiment1Method
{
    Position,
    Strength
}

public enum Experiment1StartType
{
    LowStart,
    HighStart
}

public enum Experiment1TrialState
{
    Idle,
    Setup,
    ParticipantRegistration,
    Practice1Ready,
    Practice1Active,
    Practice1Completed,
    Practice2Ready,
    Practice2Active,
    Practice2Completed,
    HeadphoneInstruction,
    MainExperimentReady,
    TrialReady,
    StimulusActive,
    ResponseConfirmed,
    InterTrial,
    Rest,
    Finished,
    Aborted
}

public static class Experiment1WThetaGeometry
{
    public static void Calculate(
        float stimulusWidthMm,
        float thetaMaxRad,
        out float halfStimulusWidthMm,
        out float derivedRadiusMm,
        out float derivedHeightMm,
        out float derivedCurvaturePerMm)
    {
        var width = Mathf.Max(0.001f, stimulusWidthMm);
        var theta = Mathf.Clamp(thetaMaxRad, 0.0001f, Mathf.PI * 0.5f);
        var a = width * 0.5f;
        var sinTheta = Mathf.Max(0.000001f, Mathf.Sin(theta));

        halfStimulusWidthMm = a;
        derivedRadiusMm = a / sinTheta;
        derivedHeightMm = a * Mathf.Tan(theta * 0.5f);
        derivedCurvaturePerMm = derivedRadiusMm > 0.0f ? 1.0f / derivedRadiusMm : 0.0f;
    }
}

[Serializable]
public class Experiment1Condition
{
    public int ConditionId;
    public Experiment1Method Method;
    public float RadiusMm;
    public float HeightMm;
    public float StimulusWidthMm;
    public float ThetaMaxRad;
    public float ThetaMaxDeg;
    public float HalfStimulusWidthMm;
    public float DerivedRadiusMm;
    public float DerivedHeightMm;
    public float DerivedCurvaturePerMm;
    public Experiment1StartType StartType;

    public Experiment1Condition(int conditionId, Experiment1Method method, float stimulusWidthMm, float thetaMaxRad, Experiment1StartType startType)
    {
        ConditionId = conditionId;
        Method = method;
        StimulusWidthMm = Mathf.Max(0.001f, stimulusWidthMm);
        ThetaMaxRad = Mathf.Clamp(thetaMaxRad, 0.0001f, Mathf.PI * 0.5f);
        ThetaMaxDeg = ThetaMaxRad * Mathf.Rad2Deg;
        StartType = startType;

        Experiment1WThetaGeometry.Calculate(
            StimulusWidthMm,
            ThetaMaxRad,
            out HalfStimulusWidthMm,
            out DerivedRadiusMm,
            out DerivedHeightMm,
            out DerivedCurvaturePerMm);

        RadiusMm = DerivedRadiusMm;
        HeightMm = DerivedHeightMm;
    }

    public int FlagLM => Method == Experiment1Method.Position ? 0 : 1;
    public float RadiusM => RadiusMm * 0.001f;
    public float HeightM => HeightMm * 0.001f;
    public float StimulusWidthM => StimulusWidthMm * 0.001f;
    public float HalfStimulusWidthM => HalfStimulusWidthMm * 0.001f;
    public float DerivedRadiusM => DerivedRadiusMm * 0.001f;
    public float DerivedHeightM => DerivedHeightMm * 0.001f;

    public override string ToString()
    {
        return $"{ConditionId}: {Method} W={StimulusWidthMm:F0}mm theta={ThetaMaxDeg:F1}deg {StartType}";
    }
}

public static class Experiment1Time
{
    public static long UnixMilliseconds()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    public static double UnixSeconds()
    {
        return UnixMilliseconds() / 1000.0;
    }

    public static string TimestampForFile()
    {
        return DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", System.Globalization.CultureInfo.InvariantCulture);
    }
}
