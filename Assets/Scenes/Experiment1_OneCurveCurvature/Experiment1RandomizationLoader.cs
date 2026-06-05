using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

public static class Experiment1RandomizationLoader
{
    private const int ExpectedTrialCount = 48;
    private const string RelativeMasterPath = "Experiment1/randomization_master.csv";

    private static readonly string[] ExpectedHeader =
    {
        "participantId",
        "trialIndex",
        "randomSeed",
        "conditionId",
        "tactileConditionId",
        "pairOrder",
        "method",
        "stimulusWidthMm",
        "thetaMaxDeg",
        "thetaMaxRad",
        "startType"
    };

    public static bool TryLoadParticipant(
        string participantId,
        out List<Experiment1Condition> conditions,
        out int randomSeed,
        out string sourcePath,
        out string errorMessage)
    {
        conditions = new List<Experiment1Condition>(ExpectedTrialCount);
        randomSeed = 0;
        sourcePath = Path.Combine(Application.streamingAssetsPath, RelativeMasterPath);
        errorMessage = string.Empty;

        if (!File.Exists(sourcePath))
        {
            errorMessage = $"randomization_master.csv not found: {sourcePath}";
            return false;
        }

        string[] lines;
        try
        {
            lines = File.ReadAllLines(sourcePath, Encoding.UTF8);
        }
        catch (Exception e)
        {
            errorMessage = $"failed to read randomization_master.csv: {e.Message}";
            return false;
        }

        if (lines.Length < 2)
        {
            errorMessage = "randomization_master.csv has no data rows.";
            return false;
        }

        var header = SplitCsvLine(lines[0]);
        if (!ValidateHeader(header, out errorMessage))
        {
            return false;
        }

        var selectedRows = new List<RandomizationRow>(ExpectedTrialCount);
        for (var lineIndex = 1; lineIndex < lines.Length; lineIndex++)
        {
            var line = lines[lineIndex];
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var columns = SplitCsvLine(line);
            if (columns.Count != ExpectedHeader.Length)
            {
                errorMessage = $"randomization_master.csv line {lineIndex + 1} has {columns.Count} columns; expected {ExpectedHeader.Length}.";
                return false;
            }

            var rowParticipantId = columns[0].Trim();
            if (!string.Equals(rowParticipantId, participantId, StringComparison.Ordinal))
            {
                continue;
            }

            if (!TryParseRow(columns, lineIndex + 1, out var row, out errorMessage))
            {
                return false;
            }

            selectedRows.Add(row);
        }

        if (selectedRows.Count == 0)
        {
            errorMessage = $"participantId {participantId} not found in randomization_master.csv.";
            return false;
        }

        if (selectedRows.Count != ExpectedTrialCount)
        {
            errorMessage = $"participantId {participantId} has {selectedRows.Count} trials; expected {ExpectedTrialCount}.";
            return false;
        }

        selectedRows.Sort((a, b) => a.TrialIndex.CompareTo(b.TrialIndex));

        if (!ValidateRows(participantId, selectedRows, out randomSeed, out errorMessage))
        {
            return false;
        }

        foreach (var row in selectedRows)
        {
            conditions.Add(new Experiment1Condition(
                row.ConditionId,
                row.Method,
                row.StimulusWidthMm,
                row.ThetaMaxRad,
                row.StartType));
        }

        return true;
    }

    private static bool ValidateHeader(IReadOnlyList<string> header, out string errorMessage)
    {
        errorMessage = string.Empty;
        if (header.Count != ExpectedHeader.Length)
        {
            errorMessage = $"randomization_master.csv header has {header.Count} columns; expected {ExpectedHeader.Length}.";
            return false;
        }

        for (var i = 0; i < ExpectedHeader.Length; i++)
        {
            var actual = NormalizeHeaderCell(header[i]);
            if (!string.Equals(actual, ExpectedHeader[i], StringComparison.Ordinal))
            {
                errorMessage = $"randomization_master.csv header mismatch at column {i + 1}: expected '{ExpectedHeader[i]}', got '{actual}'.";
                return false;
            }
        }

        return true;
    }

    private static bool TryParseRow(
        IReadOnlyList<string> columns,
        int lineNumber,
        out RandomizationRow row,
        out string errorMessage)
    {
        row = new RandomizationRow();
        errorMessage = string.Empty;

        if (!TryParseInt(columns[1], out var trialIndex) ||
            !TryParseInt(columns[2], out var randomSeed) ||
            !TryParseInt(columns[3], out var conditionId))
        {
            errorMessage = $"randomization_master.csv line {lineNumber} has an invalid integer value.";
            return false;
        }

        if (!Enum.TryParse(columns[6].Trim(), out Experiment1Method method))
        {
            errorMessage = $"randomization_master.csv line {lineNumber} has invalid method '{columns[6]}'.";
            return false;
        }

        if (!TryParseFloat(columns[7], out var stimulusWidthMm) ||
            !TryParseFloat(columns[8], out var thetaMaxDeg) ||
            !TryParseFloat(columns[9], out var thetaMaxRad))
        {
            errorMessage = $"randomization_master.csv line {lineNumber} has an invalid float value.";
            return false;
        }

        if (!Enum.TryParse(columns[10].Trim(), out Experiment1StartType startType))
        {
            errorMessage = $"randomization_master.csv line {lineNumber} has invalid startType '{columns[10]}'.";
            return false;
        }

        row = new RandomizationRow
        {
            TrialIndex = trialIndex,
            RandomSeed = randomSeed,
            ConditionId = conditionId,
            Method = method,
            StimulusWidthMm = stimulusWidthMm,
            ThetaMaxDeg = thetaMaxDeg,
            ThetaMaxRad = thetaMaxRad,
            StartType = startType
        };

        return true;
    }

    private static bool ValidateRows(
        string participantId,
        IReadOnlyList<RandomizationRow> rows,
        out int randomSeed,
        out string errorMessage)
    {
        var resolvedRandomSeed = rows[0].RandomSeed;
        randomSeed = resolvedRandomSeed;
        errorMessage = string.Empty;

        if (!ValidateUniqueRange(rows.Select(row => row.TrialIndex), 1, ExpectedTrialCount, "trialIndex", out errorMessage))
        {
            return false;
        }

        if (!ValidateUniqueRange(rows.Select(row => row.ConditionId), 1, ExpectedTrialCount, "conditionId", out errorMessage))
        {
            return false;
        }

        if (rows.Any(row => row.RandomSeed != resolvedRandomSeed))
        {
            errorMessage = $"participantId {participantId} has inconsistent randomSeed values.";
            return false;
        }

        foreach (var row in rows)
        {
            if (!IsExpectedWidth(row.StimulusWidthMm))
            {
                errorMessage = $"participantId {participantId} trialIndex {row.TrialIndex} has invalid stimulusWidthMm {row.StimulusWidthMm}.";
                return false;
            }

            if (!IsExpectedThetaDeg(row.ThetaMaxDeg))
            {
                errorMessage = $"participantId {participantId} trialIndex {row.TrialIndex} has invalid thetaMaxDeg {row.ThetaMaxDeg}.";
                return false;
            }

            var thetaDegFromRad = row.ThetaMaxRad * Mathf.Rad2Deg;
            if (Mathf.Abs(thetaDegFromRad - row.ThetaMaxDeg) > 0.02f)
            {
                errorMessage = $"participantId {participantId} trialIndex {row.TrialIndex} thetaMaxRad does not match thetaMaxDeg.";
                return false;
            }
        }

        if (rows.Count(row => row.Method == Experiment1Method.Position) != 24 ||
            rows.Count(row => row.Method == Experiment1Method.Strength) != 24)
        {
            errorMessage = $"participantId {participantId} method counts are not Position=24 and Strength=24.";
            return false;
        }

        if (rows.Count(row => row.StartType == Experiment1StartType.LowStart) != 24 ||
            rows.Count(row => row.StartType == Experiment1StartType.HighStart) != 24)
        {
            errorMessage = $"participantId {participantId} start counts are not LowStart=24 and HighStart=24.";
            return false;
        }

        if (CountApprox(rows, row => row.StimulusWidthMm, 10.0f) != 16 ||
            CountApprox(rows, row => row.StimulusWidthMm, 30.0f) != 16 ||
            CountApprox(rows, row => row.StimulusWidthMm, 50.0f) != 16)
        {
            errorMessage = $"participantId {participantId} width counts are not 10/30/50 mm = 16/16/16.";
            return false;
        }

        if (CountApprox(rows, row => row.ThetaMaxDeg, 22.5f) != 12 ||
            CountApprox(rows, row => row.ThetaMaxDeg, 45.0f) != 12 ||
            CountApprox(rows, row => row.ThetaMaxDeg, 67.5f) != 12 ||
            CountApprox(rows, row => row.ThetaMaxDeg, 90.0f) != 12)
        {
            errorMessage = $"participantId {participantId} theta counts are not 22.5/45.0/67.5/90.0 deg = 12 each.";
            return false;
        }

        return true;
    }

    private static bool ValidateUniqueRange(IEnumerable<int> values, int minInclusive, int maxInclusive, string label, out string errorMessage)
    {
        errorMessage = string.Empty;
        var seen = new bool[maxInclusive + 1];

        foreach (var value in values)
        {
            if (value < minInclusive || value > maxInclusive)
            {
                errorMessage = $"{label} contains out-of-range value {value}; expected {minInclusive}..{maxInclusive}.";
                return false;
            }

            if (seen[value])
            {
                errorMessage = $"{label} contains duplicate value {value}.";
                return false;
            }

            seen[value] = true;
        }

        for (var value = minInclusive; value <= maxInclusive; value++)
        {
            if (!seen[value])
            {
                errorMessage = $"{label} is missing value {value}.";
                return false;
            }
        }

        return true;
    }

    private static int CountApprox<T>(IEnumerable<T> rows, Func<T, float> selector, float expected)
    {
        return rows.Count(row => Mathf.Abs(selector(row) - expected) < 0.01f);
    }

    private static bool IsExpectedWidth(float value)
    {
        return Mathf.Abs(value - 10.0f) < 0.01f ||
               Mathf.Abs(value - 30.0f) < 0.01f ||
               Mathf.Abs(value - 50.0f) < 0.01f;
    }

    private static bool IsExpectedThetaDeg(float value)
    {
        return Mathf.Abs(value - 22.5f) < 0.01f ||
               Mathf.Abs(value - 45.0f) < 0.01f ||
               Mathf.Abs(value - 67.5f) < 0.01f ||
               Mathf.Abs(value - 90.0f) < 0.01f;
    }

    private static bool TryParseInt(string value, out int parsed)
    {
        return int.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed);
    }

    private static bool TryParseFloat(string value, out float parsed)
    {
        return float.TryParse(value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out parsed);
    }

    private static string NormalizeHeaderCell(string value)
    {
        return (value ?? string.Empty).Trim().TrimStart('\uFEFF');
    }

    private static List<string> SplitCsvLine(string line)
    {
        var cells = new List<string>();
        var builder = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    builder.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                cells.Add(builder.ToString());
                builder.Length = 0;
            }
            else
            {
                builder.Append(c);
            }
        }

        cells.Add(builder.ToString());
        return cells;
    }

    private struct RandomizationRow
    {
        public int TrialIndex;
        public int RandomSeed;
        public int ConditionId;
        public Experiment1Method Method;
        public float StimulusWidthMm;
        public float ThetaMaxDeg;
        public float ThetaMaxRad;
        public Experiment1StartType StartType;
    }
}
