using System;
using UnityEngine;

public enum Experiment2ToHRetestReason
{
    CensoredLow,
    CensoredHigh,
    Other,
}

public enum Experiment2ToHRetestState
{
    RetestRegistration,
    RetestReady,
    StimulusActive,
    Finished,
    Aborted,
}

public enum Experiment2ToHRetestThetaChoice
{
    PiOver8,
    PiOver4,
    ThreePiOver8,
    PiOver2,
}

[Serializable]
public struct Experiment2ToHRetestSetup
{
    public string ParticipantId;
    public string SessionId;
    public string RetestId;
    public Experiment2ToHMethod Method;
    public Experiment2ToHRetestThetaChoice ThetaChoice;
    public Experiment2ToHStartType StartType;
    public Experiment2ToHRetestReason RetestReason;
}

public static class Experiment2ToHRetestCondition
{
    public static readonly string[] MethodLabels = { "Position", "Strength" };
    public static readonly string[] ThetaLabels = { "pi/8", "pi/4", "3pi/8", "pi/2" };
    public static readonly string[] StartTypeLabels = { "LowStart", "HighStart" };
    public static readonly string[] ReasonLabels = { "CensoredLow", "CensoredHigh", "Other" };

    public static Experiment2ToHRetestSetup NormalizeSetup(Experiment2ToHRetestSetup setup)
    {
        setup.ParticipantId = NormalizeParticipantId(setup.ParticipantId);
        setup.SessionId = NormalizeId(setup.SessionId, "S001");
        setup.RetestId = NormalizeId(setup.RetestId, "R001");
        return setup;
    }

    public static string NormalizeParticipantId(string rawValue)
    {
        var trimmed = string.IsNullOrWhiteSpace(rawValue) ? string.Empty : rawValue.Trim();
        if (trimmed.Length == 0)
        {
            return string.Empty;
        }

        if ((trimmed[0] == 'P' || trimmed[0] == 'p') && trimmed.Length > 1)
        {
            var numericPart = trimmed.Substring(1);
            if (int.TryParse(numericPart, out var pNumber) && pNumber > 0)
            {
                return $"P{pNumber:000}";
            }

            return "P" + numericPart.ToUpperInvariant();
        }

        if (int.TryParse(trimmed, out var number) && number > 0)
        {
            return $"P{number:000}";
        }

        return trimmed.ToUpperInvariant();
    }

    public static string NormalizeId(string rawValue, string fallback)
    {
        return string.IsNullOrWhiteSpace(rawValue) ? fallback : rawValue.Trim().ToUpperInvariant();
    }

    public static float ThetaRadians(Experiment2ToHRetestThetaChoice thetaChoice)
    {
        switch (thetaChoice)
        {
            case Experiment2ToHRetestThetaChoice.PiOver4:
                return Mathf.PI / 4.0f;
            case Experiment2ToHRetestThetaChoice.ThreePiOver8:
                return 3.0f * Mathf.PI / 8.0f;
            case Experiment2ToHRetestThetaChoice.PiOver2:
                return Mathf.PI / 2.0f;
            case Experiment2ToHRetestThetaChoice.PiOver8:
            default:
                return Mathf.PI / 8.0f;
        }
    }

    public static float ThetaDegrees(Experiment2ToHRetestThetaChoice thetaChoice)
    {
        return ThetaRadians(thetaChoice) * Mathf.Rad2Deg;
    }

    public static int ConditionId(Experiment2ToHMethod method, Experiment2ToHRetestThetaChoice thetaChoice)
    {
        var methodOffset = method == Experiment2ToHMethod.Strength ? 4 : 0;
        return methodOffset + (int)thetaChoice + 1;
    }

    public static int TrackOrderId(int conditionId, Experiment2ToHStartType startType)
    {
        return (conditionId - 1) * 2 + (startType == Experiment2ToHStartType.LowStart ? 1 : 2);
    }

    public static Experiment2ToHTrack CreateTrack(Experiment2ToHRetestSetup rawSetup)
    {
        var setup = NormalizeSetup(rawSetup);
        var conditionId = ConditionId(setup.Method, setup.ThetaChoice);
        var trackOrderId = TrackOrderId(conditionId, setup.StartType);
        return new Experiment2ToHTrack(
            trackOrderId,
            conditionId,
            setup.Method,
            ThetaRadians(setup.ThetaChoice),
            setup.StartType,
            Experiment2ToHStaircaseDefaults.DistanceMinMm,
            Experiment2ToHStaircaseDefaults.DistanceMaxMm)
        {
            TrackOrderId = trackOrderId,
        };
    }

    public static Experiment2ToHCondition CreateCondition(Experiment2ToHRetestSetup rawSetup, float distanceMm)
    {
        var setup = NormalizeSetup(rawSetup);
        return new Experiment2ToHCondition(
            ConditionId(setup.Method, setup.ThetaChoice),
            setup.Method,
            Experiment2ToHStaircaseDefaults.StimulusWidthMm,
            ThetaRadians(setup.ThetaChoice),
            distanceMm);
    }

    public static string ConditionCode(int conditionId)
    {
        return $"C{conditionId:00}";
    }
}
