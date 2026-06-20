using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

public struct Experiment1CurvatureDoubleStaircaseRandomizationRow
{
    public int ParticipantNumber;
    public string ParticipantId;
    public int ConditionOrderIndex;
    public string ConditionId;
    public float StimulusWidthMm;
    public float ThetaMaxDeg;
    public float ThetaMaxRad;
    public int ConditionSeed;
}

public static class Experiment1CurvatureDoubleStaircaseRandomization
{
    public const string RelativeDirectory = "Experiment1_CurvatureDoubleStaircase";
    public const string CsvFileName = "randomization_master_curvature_double_staircase.csv";
    public const string MissingOrInvalidMessage = "Randomization CSV is missing or invalid for this participant.";

    public static string FullCsvPath
    {
        get { return Path.Combine(Application.streamingAssetsPath, RelativeDirectory, CsvFileName); }
    }

    public static bool TryLoadForParticipant(
        int participantNumber,
        out List<Experiment1CurvatureDoubleStaircaseRandomizationRow> rows,
        out string error)
    {
        rows = new List<Experiment1CurvatureDoubleStaircaseRandomizationRow>(8);
        error = string.Empty;

        var csvPath = FullCsvPath;
        if (!File.Exists(csvPath))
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
            "stimulusWidthMm",
            "thetaMaxDeg",
            "thetaMaxRad",
            "conditionSeed"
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
                !TryGetFloat(cells, columnMap, "stimulusWidthMm", out var widthMm) ||
                !TryGetFloat(cells, columnMap, "thetaMaxDeg", out var thetaDeg) ||
                !TryGetFloat(cells, columnMap, "thetaMaxRad", out var thetaRad) ||
                !TryGetInt(cells, columnMap, "conditionSeed", out var conditionSeed))
            {
                error = MissingOrInvalidMessage;
                return false;
            }

            rows.Add(new Experiment1CurvatureDoubleStaircaseRandomizationRow
            {
                ParticipantNumber = rowParticipantNumber,
                ParticipantId = TryGetString(cells, columnMap, "participantId"),
                ConditionOrderIndex = orderIndex,
                ConditionId = TryGetString(cells, columnMap, "conditionId"),
                StimulusWidthMm = widthMm,
                ThetaMaxDeg = thetaDeg,
                ThetaMaxRad = thetaRad,
                ConditionSeed = conditionSeed,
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
        IList<Experiment1CurvatureDoubleStaircaseRandomizationRow> rows,
        out string error)
    {
        error = string.Empty;
        if (rows == null || rows.Count != 8)
        {
            error = MissingOrInvalidMessage;
            return false;
        }

        var expectedParticipantId = string.Format(CultureInfo.InvariantCulture, "P{0:000}", participantNumber);
        var conditionIds = new HashSet<string>();
        var orderIndices = new HashSet<int>();
        var widthCounts = new Dictionary<int, int>();
        var thetaCounts = new Dictionary<int, int>();
        var firstHalfWidthCounts = new Dictionary<int, int>();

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
                (theta != 25 && theta != 45 && theta != 65 && theta != 85))
            {
                error = MissingOrInvalidMessage;
                return false;
            }

            Increment(widthCounts, width);
            Increment(thetaCounts, theta);
            if (i < 4)
            {
                Increment(firstHalfWidthCounts, width);
            }
        }

        if (CountOf(widthCounts, 10) != 4 || CountOf(widthCounts, 30) != 4 ||
            CountOf(firstHalfWidthCounts, 10) != 2 || CountOf(firstHalfWidthCounts, 30) != 2)
        {
            error = MissingOrInvalidMessage;
            return false;
        }

        return CountOf(thetaCounts, 25) == 2 &&
            CountOf(thetaCounts, 45) == 2 &&
            CountOf(thetaCounts, 65) == 2 &&
            CountOf(thetaCounts, 85) == 2;
    }

    public static int CanonicalConditionIndexFor(float stimulusWidthMm, float thetaMaxDeg)
    {
        var width = Mathf.RoundToInt(stimulusWidthMm);
        var theta = Mathf.RoundToInt(thetaMaxDeg);
        var thetaOffset = 0;
        if (theta == 45) thetaOffset = 1;
        else if (theta == 65) thetaOffset = 2;
        else if (theta == 85) thetaOffset = 3;
        return (width == 30 ? 4 : 0) + thetaOffset + 1;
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
}
