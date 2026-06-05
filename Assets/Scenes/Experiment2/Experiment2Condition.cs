using System;
using UnityEngine;

public enum Experiment2Method
{
    Position,
    Strength
}

public enum Experiment2Protocol
{
    AscendingUntilTwo,
    OneUpOneDownStaircase
}

public enum Experiment2Response
{
    None,
    One,
    Two
}

public enum Experiment2TrialState
{
    Idle,
    Setup,
    TrialReady,
    StimulusActive,
    ResponseConfirmed,
    InterTrial,
    ConditionComplete,
    Finished,
    Aborted
}

[Serializable]
public class Experiment2Condition
{
    public int ConditionId;
    public Experiment2Method Method;
    public Experiment2Protocol Protocol;
    public float RadiusMm;
    public float HeightMm;
    public float StartDistanceMm;

    public Experiment2Condition(
        int conditionId,
        Experiment2Method method,
        Experiment2Protocol protocol,
        float radiusMm,
        float heightMm,
        float startDistanceMm)
    {
        ConditionId = conditionId;
        Method = method;
        Protocol = protocol;
        RadiusMm = radiusMm;
        HeightMm = heightMm;
        StartDistanceMm = startDistanceMm;
    }

    public int FlagLM => Method == Experiment2Method.Position ? 0 : 1;
    public string LegacyMethodLabel => Method == Experiment2Method.Position ? "CPC" : "CSC";
    public float RadiusM => RadiusMm * 0.001f;
    public float HeightM => HeightMm * 0.001f;
    public float StartDistanceM => StartDistanceMm * 0.001f;

    public override string ToString()
    {
        return $"{ConditionId}: {Method}/{Protocol} r={RadiusMm:F1}mm h={HeightMm:F1}mm";
    }
}

public static class Experiment2Time
{
    public static long UnixMilliseconds()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    public static string IsoUtcNow()
    {
        return DateTimeOffset.UtcNow.ToString("o", System.Globalization.CultureInfo.InvariantCulture);
    }

    public static string TimestampForFile()
    {
        return DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", System.Globalization.CultureInfo.InvariantCulture);
    }

    public static string IsoUtcFromUnixMilliseconds(long unixMilliseconds)
    {
        return DateTimeOffset.FromUnixTimeMilliseconds(unixMilliseconds)
            .UtcDateTime
            .ToString("o", System.Globalization.CultureInfo.InvariantCulture);
    }
}
