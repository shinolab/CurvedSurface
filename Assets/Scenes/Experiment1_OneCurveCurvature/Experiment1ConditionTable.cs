using System;
using System.Collections.Generic;
using UnityEngine;

public static class Experiment1ConditionTable
{
    private static readonly float[] StimulusWidthsMm = { 10.0f, 30.0f, 50.0f };
    private static readonly float[] ThetaMaxRad =
    {
        Mathf.PI / 8.0f,
        Mathf.PI / 4.0f,
        3.0f * Mathf.PI / 8.0f,
        Mathf.PI / 2.0f
    };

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

    public static List<Experiment1Condition> CreateDefaultConditions()
    {
        var conditions = new List<Experiment1Condition>(48);
        var conditionId = 1;

        foreach (var method in Methods)
        {
            foreach (var stimulusWidthMm in StimulusWidthsMm)
            {
                foreach (var thetaMaxRad in ThetaMaxRad)
                {
                    foreach (var startType in StartTypes)
                    {
                        conditions.Add(new Experiment1Condition(conditionId, method, stimulusWidthMm, thetaMaxRad, startType));
                        conditionId++;
                    }
                }
            }
        }

        return conditions;
    }

    public static List<Experiment1Condition> CreateRandomizedDefaultConditions(int seed)
    {
        var conditions = CreateDefaultConditions();
        Shuffle(conditions, seed);
        return conditions;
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
