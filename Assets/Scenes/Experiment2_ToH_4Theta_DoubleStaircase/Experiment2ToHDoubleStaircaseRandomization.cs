using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

public struct Experiment2ToHDoubleStaircaseRandomizationRow
{
    public int ParticipantNumber;
    public string ParticipantId;
    public int ConditionOrderIndex;
    public string ConditionId;
    public float ThetaMaxDeg;
    public float ThetaMaxRad;
    public int ConditionSeed;
    public float StimulusWidthMm;
    public float DMinMm;
    public float DMaxMm;
    public float LowStartMm;
    public float HighStartMm;
    public string StepScheduleType;
}

public static class Experiment2ToHDoubleStaircaseRandomization
{
    public const string RelativeDirectory = "Experiment2_ToH_4Theta_DoubleStaircase";
    public const string CsvFileName = "randomization_master_experiment2_4theta_double_staircase.csv";
    public const string MissingOrInvalidMessage = "Randomization CSV is missing or invalid for this participant.";

    public static string FullCsvPath
    {
        get { return Path.Combine(Application.streamingAssetsPath, RelativeDirectory, CsvFileName); }
    }

    public static bool TryLoadForParticipant(
        int participantNumber,
        out List<Experiment2ToHDoubleStaircaseRandomizationRow> rows,
        out string error)
    {
        return TryLoadForParticipant(participantNumber, FullCsvPath, out rows, out error);
    }

    public static bool TryLoadForParticipant(
        int participantNumber,
        string csvPath,
        out List<Experiment2ToHDoubleStaircaseRandomizationRow> rows,
        out string error)
    {
        rows = new List<Experiment2ToHDoubleStaircaseRandomizationRow>(8);
        error = string.Empty;

        if (string.IsNullOrEmpty(csvPath) || !File.Exists(csvPath))
        {
            error = MissingOrInvalidMessage;
            return false;
        }

        string[] lines;
        try
        {
            lines = File.ReadAllLines(csvPath);
        }
        catch (Exception)
        {
            error = MissingOrInvalidMessage;
            return false;
        }

        if (lines.Length < 2)
        {
            error = MissingOrInvalidMessage;
            return false;
        }

        var columnMap = BuildColumnMap(lines[0]);
        var required = new[]
        {
            "participantNumber",
            "participantId",
            "conditionOrderIndex",
            "conditionId",
            "thetaMaxDeg",
            "thetaMaxRad",
            "conditionSeed",
            "stimulusWidthMm",
            "dMinMm",
            "dMaxMm",
            "lowStartMm",
            "highStartMm",
            "stepScheduleType",
        };

        for (var i = 0; i < required.Length; i++)
        {
            if (!columnMap.ContainsKey(required[i]))
            {
                error = MissingOrInvalidMessage;
                return false;
            }
        }

        for (var i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i]))
            {
                continue;
            }

            var cells = SplitCsvLine(lines[i]);
            if (!TryGetInt(cells, columnMap, "participantNumber", out var rowParticipantNumber) ||
                rowParticipantNumber != participantNumber)
            {
                continue;
            }

            if (!TryGetInt(cells, columnMap, "conditionOrderIndex", out var orderIndex) ||
                !TryGetFloat(cells, columnMap, "thetaMaxDeg", out var thetaDeg) ||
                !TryGetFloat(cells, columnMap, "thetaMaxRad", out var thetaRad) ||
                !TryGetInt(cells, columnMap, "conditionSeed", out var conditionSeed) ||
                !TryGetFloat(cells, columnMap, "stimulusWidthMm", out var stimulusWidthMm) ||
                !TryGetFloat(cells, columnMap, "dMinMm", out var dMinMm) ||
                !TryGetFloat(cells, columnMap, "dMaxMm", out var dMaxMm) ||
                !TryGetFloat(cells, columnMap, "lowStartMm", out var lowStartMm) ||
                !TryGetFloat(cells, columnMap, "highStartMm", out var highStartMm))
            {
                error = MissingOrInvalidMessage;
                return false;
            }

            rows.Add(new Experiment2ToHDoubleStaircaseRandomizationRow
            {
                ParticipantNumber = rowParticipantNumber,
                ParticipantId = TryGetString(cells, columnMap, "participantId"),
                ConditionOrderIndex = orderIndex,
                ConditionId = TryGetString(cells, columnMap, "conditionId"),
                ThetaMaxDeg = thetaDeg,
                ThetaMaxRad = thetaRad,
                ConditionSeed = conditionSeed,
                StimulusWidthMm = stimulusWidthMm,
                DMinMm = dMinMm,
                DMaxMm = dMaxMm,
                LowStartMm = lowStartMm,
                HighStartMm = highStartMm,
                StepScheduleType = TryGetString(cells, columnMap, "stepScheduleType"),
            });
        }

        rows.Sort((a, b) => a.ConditionOrderIndex.CompareTo(b.ConditionOrderIndex));
        if (!ValidateParticipantRows(participantNumber, rows, out error))
        {
            error = MissingOrInvalidMessage;
            return false;
        }

        return true;
    }

    public static bool ValidateParticipantRows(
        int participantNumber,
        IList<Experiment2ToHDoubleStaircaseRandomizationRow> rows,
        out string error)
    {
        error = string.Empty;
        if (rows == null || (rows.Count != 4 && rows.Count != 8))
        {
            error = MissingOrInvalidMessage;
            return false;
        }

        var expectedParticipantId = string.Format(CultureInfo.InvariantCulture, "P{0:000}", participantNumber);
        var thetaCounts = new Dictionary<int, int>();
        var widthCounts = new Dictionary<int, int>();
        var conditionPairCounts = new Dictionary<string, int>();
        var conditionIds = new HashSet<string>();
        var orderIndices = new HashSet<int>();

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.ParticipantNumber != participantNumber ||
                row.ParticipantId != expectedParticipantId ||
                row.ConditionOrderIndex != i + 1 ||
                !orderIndices.Add(row.ConditionOrderIndex) ||
                string.IsNullOrEmpty(row.ConditionId) ||
                !conditionIds.Add(row.ConditionId))
            {
                error = MissingOrInvalidMessage;
                return false;
            }

            var width = Mathf.RoundToInt(row.StimulusWidthMm);
            var theta = Mathf.RoundToInt(row.ThetaMaxDeg);
            if ((width != 10 && width != 30) ||
                (theta != 25 && theta != 45 && theta != 65 && theta != 85) ||
                Mathf.Abs(row.DMinMm - Experiment2ToHDoubleStaircaseDefaults.DistanceMinMm) > 0.0001f ||
                Mathf.Abs(row.DMaxMm - Experiment2ToHDoubleStaircaseDefaults.DistanceMaxMm) > 0.0001f ||
                Mathf.Abs(row.LowStartMm - Experiment2ToHDoubleStaircaseDefaults.LowStartMm) > 0.0001f ||
                Mathf.Abs(row.HighStartMm - Experiment2ToHDoubleStaircaseDefaults.HighStartMm) > 0.0001f ||
                row.StepScheduleType != Experiment2ToHDoubleStaircaseDefaults.StepScheduleType)
            {
                error = MissingOrInvalidMessage;
                return false;
            }

            Increment(thetaCounts, theta);
            Increment(widthCounts, width);
            Increment(conditionPairCounts, WidthThetaKey(width, theta));
        }

        if (rows.Count == 4)
        {
            return CountOf(widthCounts, 10) == 4 &&
                CountOf(widthCounts, 30) == 0 &&
                CountOf(thetaCounts, 25) == 1 &&
                CountOf(thetaCounts, 45) == 1 &&
                CountOf(thetaCounts, 65) == 1 &&
                CountOf(thetaCounts, 85) == 1;
        }

        return CountOf(widthCounts, 10) == 4 &&
            CountOf(widthCounts, 30) == 4 &&
            CountOf(thetaCounts, 25) == 2 &&
            CountOf(thetaCounts, 45) == 2 &&
            CountOf(thetaCounts, 65) == 2 &&
            CountOf(thetaCounts, 85) == 2 &&
            CountOf(conditionPairCounts, WidthThetaKey(10, 25)) == 1 &&
            CountOf(conditionPairCounts, WidthThetaKey(10, 45)) == 1 &&
            CountOf(conditionPairCounts, WidthThetaKey(10, 65)) == 1 &&
            CountOf(conditionPairCounts, WidthThetaKey(10, 85)) == 1 &&
            CountOf(conditionPairCounts, WidthThetaKey(30, 25)) == 1 &&
            CountOf(conditionPairCounts, WidthThetaKey(30, 45)) == 1 &&
            CountOf(conditionPairCounts, WidthThetaKey(30, 65)) == 1 &&
            CountOf(conditionPairCounts, WidthThetaKey(30, 85)) == 1;
    }

    public static int CanonicalConditionIndexFor(float thetaMaxDeg)
    {
        return CanonicalConditionIndexFor(Experiment2ToHDoubleStaircaseDefaults.StimulusWidthMm, thetaMaxDeg);
    }

    public static int CanonicalConditionIndexFor(float stimulusWidthMm, float thetaMaxDeg)
    {
        var theta = Mathf.RoundToInt(thetaMaxDeg);
        var thetaIndex = 1;
        if (theta == 45) thetaIndex = 2;
        else if (theta == 65) thetaIndex = 3;
        else if (theta == 85) thetaIndex = 4;

        var width = Mathf.RoundToInt(stimulusWidthMm);
        return width >= 30 ? thetaIndex + 4 : thetaIndex;
    }

    public static string FullCsvPathFor(string relativeDirectory, string csvFileName)
    {
        var safeDirectory = string.IsNullOrWhiteSpace(relativeDirectory)
            ? RelativeDirectory
            : relativeDirectory.Trim();
        var safeFileName = string.IsNullOrWhiteSpace(csvFileName)
            ? CsvFileName
            : csvFileName.Trim();
        return Path.Combine(Application.streamingAssetsPath, safeDirectory, safeFileName);
    }

    private static Dictionary<string, int> BuildColumnMap(string headerLine)
    {
        var cells = SplitCsvLine(headerLine);
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < cells.Length; i++)
        {
            map[cells[i].Trim()] = i;
        }

        return map;
    }

    private static string[] SplitCsvLine(string line)
    {
        if (string.IsNullOrEmpty(line))
        {
            return new string[0];
        }

        var cells = new List<string>();
        var current = string.Empty;
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current += '"';
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (ch == ',' && !inQuotes)
            {
                cells.Add(current);
                current = string.Empty;
            }
            else
            {
                current += ch;
            }
        }

        cells.Add(current);
        return cells.ToArray();
    }

    private static bool TryGetInt(
        string[] cells,
        Dictionary<string, int> columnMap,
        string column,
        out int value)
    {
        value = 0;
        return columnMap.TryGetValue(column, out var index) &&
            index >= 0 &&
            index < cells.Length &&
            int.TryParse(cells[index].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    private static bool TryGetFloat(
        string[] cells,
        Dictionary<string, int> columnMap,
        string column,
        out float value)
    {
        value = 0.0f;
        return columnMap.TryGetValue(column, out var index) &&
            index >= 0 &&
            index < cells.Length &&
            float.TryParse(cells[index].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private static string TryGetString(string[] cells, Dictionary<string, int> columnMap, string column)
    {
        return columnMap.TryGetValue(column, out var index) && index >= 0 && index < cells.Length
            ? cells[index].Trim()
            : string.Empty;
    }

    private static void Increment(IDictionary<int, int> counts, int key)
    {
        counts[key] = CountOf(counts, key) + 1;
    }

    private static int CountOf(IDictionary<int, int> counts, int key)
    {
        return counts != null && counts.TryGetValue(key, out var count) ? count : 0;
    }

    private static void Increment(IDictionary<string, int> counts, string key)
    {
        counts[key] = CountOf(counts, key) + 1;
    }

    private static int CountOf(IDictionary<string, int> counts, string key)
    {
        return counts != null && counts.TryGetValue(key, out var count) ? count : 0;
    }

    private static string WidthThetaKey(int width, int theta)
    {
        return string.Format(CultureInfo.InvariantCulture, "W{0}_T{1}", width, theta);
    }
}
