using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

public sealed class Experiment1StaircaseRandomizationRow
{
    public string ParticipantId;
    public int RandomSeed;
    public int StageIndex;
    public int StageOrderIndex;
    public int TrackOrderId;
    public int TrackId;
    public int ConditionId;
    public Experiment1Method Method;
    public float StimulusWidthMm;
    public float ThetaMaxDeg;
    public float ThetaMaxRad;
    public Experiment1StartType StartType;
    public float XStart;
    public float XMin;
    public float XMax;
    public float StepInitial;
    public float StepAfterFirstReversal;
    public float StepAfterSecondReversal;
    public int TargetReversals;
    public float VisualReferenceWidthMm;
    public string ReferenceDisplayMode;
    public float ReferenceDisplayWidthMm;
    public float GuideRangeMm;
    public float GuideHalfRangeMm;
    public float GuideSpeedMmPerSec;
    public int GuideCycles;
    public float GuideRoundTrips;
    public float HapticFocusSec;
    public float HapticFocusSecThisTrial;
    public string HapticFocusProfile;
    public float EndpointPauseSec;
    public float RDisplayMinMm;
    public float RDisplayMinExtendedMm;
    public float RDisplaySemicircleMm;
    public float RDisplayMaxMm;
    public float RDisplayLowStartMm;
    public float FingerRadiusMm;
    public float GapM;
    public string PlaneYz;

    public string CombinationKey =>
        $"{StimulusWidthMm:G9}|{ThetaMaxDeg:G9}|{Method}|{StartType}";
}

public sealed class Experiment1StaircaseRandomizationPlan
{
    private readonly List<Experiment1StaircaseRandomizationRow> _rows;
    private readonly List<Experiment1StaircaseRandomizationRow>[] _stageRows;
    private readonly Dictionary<int, Experiment1StaircaseRandomizationRow> _firstRowsByTrackId;

    public Experiment1StaircaseRandomizationPlan(
        string participantId,
        int randomSeed,
        List<Experiment1StaircaseRandomizationRow> rows)
    {
        ParticipantId = participantId;
        RandomSeed = randomSeed;
        _rows = rows ?? new List<Experiment1StaircaseRandomizationRow>();
        _stageRows = new List<Experiment1StaircaseRandomizationRow>[Experiment1StaircaseDefaults.TargetReversals];
        _firstRowsByTrackId = new Dictionary<int, Experiment1StaircaseRandomizationRow>();

        for (var i = 0; i < _stageRows.Length; i++)
        {
            _stageRows[i] = new List<Experiment1StaircaseRandomizationRow>(Experiment1StaircaseDefaults.TrackCount);
        }

        for (var i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            if (row.StageIndex >= 0 && row.StageIndex < _stageRows.Length)
            {
                _stageRows[row.StageIndex].Add(row);
            }

            if (!_firstRowsByTrackId.ContainsKey(row.TrackId))
            {
                _firstRowsByTrackId.Add(row.TrackId, row);
            }
        }

        for (var i = 0; i < _stageRows.Length; i++)
        {
            _stageRows[i].Sort((a, b) => a.StageOrderIndex.CompareTo(b.StageOrderIndex));
        }
    }

    public string ParticipantId { get; }
    public int RandomSeed { get; }
    public IReadOnlyList<Experiment1StaircaseRandomizationRow> Rows => _rows;

    public IReadOnlyList<Experiment1StaircaseRandomizationRow> GetStageRows(int stageIndex)
    {
        if (stageIndex < 0 || stageIndex >= _stageRows.Length)
        {
            return Array.Empty<Experiment1StaircaseRandomizationRow>();
        }

        return _stageRows[stageIndex];
    }

    public bool TryGetRow(int trackId, out Experiment1StaircaseRandomizationRow row)
    {
        return _firstRowsByTrackId.TryGetValue(trackId, out row);
    }

    public bool TryGetStageOrderIndex(int stageIndex, int trackId, out int stageOrderIndex)
    {
        var rows = GetStageRows(stageIndex);
        for (var i = 0; i < rows.Count; i++)
        {
            if (rows[i].TrackId == trackId)
            {
                stageOrderIndex = rows[i].StageOrderIndex;
                return true;
            }
        }

        stageOrderIndex = 0;
        return false;
    }

    public List<Experiment1StaircaseTrack> CreateTracks()
    {
        var rows = new List<Experiment1StaircaseRandomizationRow>(_firstRowsByTrackId.Values);
        rows.Sort((a, b) => a.TrackId.CompareTo(b.TrackId));

        var tracks = new List<Experiment1StaircaseTrack>(rows.Count);
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            tracks.Add(new Experiment1StaircaseTrack(
                row.TrackId,
                row.ConditionId,
                row.Method,
                row.StimulusWidthMm,
                row.ThetaMaxDeg,
                row.StartType,
                row.TrackOrderId));
            tracks[tracks.Count - 1].ConfigureProfile(
                row.VisualReferenceWidthMm,
                row.RDisplayMinMm,
                row.RDisplaySemicircleMm,
                row.RDisplayMaxMm,
                row.RDisplaySemicircleMm,
                row.RDisplayLowStartMm,
                row.StepInitial,
                row.StepAfterFirstReversal,
                row.StepAfterSecondReversal,
                row.XStart,
                true);
            tracks[tracks.Count - 1].ConfigureGuideProfile(
                row.GuideRangeMm,
                row.GuideHalfRangeMm,
                row.GuideSpeedMmPerSec,
                row.GuideRoundTrips,
                row.HapticFocusSec,
                row.EndpointPauseSec);
        }

        return tracks;
    }
}

public static class Experiment1StaircaseRandomization
{
    public const string DefaultRelativePath = "Experiment1_Staircase/randomization_master.csv";

    public static bool LoadForParticipant(
        string participantId,
        out Experiment1StaircaseRandomizationPlan plan,
        out string message,
        string relativePath = DefaultRelativePath)
    {
        plan = null;
        var path = Path.Combine(Application.streamingAssetsPath, relativePath);
        if (!File.Exists(path))
        {
            message = $"Randomization CSV not found: {path}";
            return false;
        }

        var rows = new List<Experiment1StaircaseRandomizationRow>(
            Experiment1StaircaseDefaults.TrackCount * Experiment1StaircaseDefaults.TargetReversals);
        var lines = File.ReadAllLines(path);
        if (lines.Length <= 1)
        {
            message = $"Randomization CSV is empty: {path}";
            return false;
        }

        var headers = SplitCsvLine(lines[0]);
        var headerIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < headers.Count; i++)
        {
            headerIndex[headers[i]] = i;
        }

        if (!ValidateHeader(headerIndex, out message))
        {
            return false;
        }

        for (var i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i]))
            {
                continue;
            }

            var cells = SplitCsvLine(lines[i]);
            var rowParticipantId = Get(cells, headerIndex, "participantId");
            if (!string.Equals(rowParticipantId, participantId, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!TryParseRow(cells, headerIndex, out var row, out message))
            {
                message = $"Randomization parse failed at CSV line {i + 1}: {message}";
                return false;
            }

            rows.Add(row);
        }

        if (rows.Count == 0)
        {
            message = $"No randomization rows for participantId={participantId}";
            return false;
        }

        if (!ValidateParticipantRows(participantId, rows, out message))
        {
            return false;
        }

        plan = new Experiment1StaircaseRandomizationPlan(participantId, rows[0].RandomSeed, rows);
        message = $"Loaded {rows.Count} randomization rows for {participantId}";
        return true;
    }

    private static bool ValidateHeader(Dictionary<string, int> headerIndex, out string message)
    {
        var required = new[]
        {
            "participantId",
            "randomSeed",
            "stageIndex",
            "stageOrderIndex",
            "trackOrderId",
            "trackId",
            "conditionId",
            "method",
            "stimulusWidthMm",
            "thetaMaxDeg",
            "thetaMaxRad",
            "startType",
            "xStart",
            "xMin",
            "xMax",
            "stepInitial",
            "stepAfterFirstReversal",
            "stepAfterSecondReversal",
            "targetReversals",
        };

        for (var i = 0; i < required.Length; i++)
        {
            if (!headerIndex.ContainsKey(required[i]))
            {
                message = $"Randomization CSV is missing required column: {required[i]}";
                return false;
            }
        }

        message = string.Empty;
        return true;
    }

    private static bool TryParseRow(
        List<string> cells,
        Dictionary<string, int> headerIndex,
        out Experiment1StaircaseRandomizationRow row,
        out string message)
    {
        row = new Experiment1StaircaseRandomizationRow();
        row.ParticipantId = Get(cells, headerIndex, "participantId");

        if (!TryParseInt(cells, headerIndex, "randomSeed", out row.RandomSeed, out message) ||
            !TryParseInt(cells, headerIndex, "stageIndex", out row.StageIndex, out message) ||
            !TryParseInt(cells, headerIndex, "stageOrderIndex", out row.StageOrderIndex, out message) ||
            !TryParseInt(cells, headerIndex, "trackOrderId", out row.TrackOrderId, out message) ||
            !TryParseInt(cells, headerIndex, "trackId", out row.TrackId, out message) ||
            !TryParseInt(cells, headerIndex, "conditionId", out row.ConditionId, out message) ||
            !TryParseFloat(cells, headerIndex, "stimulusWidthMm", out row.StimulusWidthMm, out message) ||
            !TryParseFloat(cells, headerIndex, "thetaMaxDeg", out row.ThetaMaxDeg, out message) ||
            !TryParseFloat(cells, headerIndex, "thetaMaxRad", out row.ThetaMaxRad, out message) ||
            !TryParseFloat(cells, headerIndex, "xStart", out row.XStart, out message) ||
            !TryParseFloat(cells, headerIndex, "xMin", out row.XMin, out message) ||
            !TryParseFloat(cells, headerIndex, "xMax", out row.XMax, out message) ||
            !TryParseFloat(cells, headerIndex, "stepInitial", out row.StepInitial, out message) ||
            !TryParseFloat(cells, headerIndex, "stepAfterFirstReversal", out row.StepAfterFirstReversal, out message) ||
            !TryParseFloat(cells, headerIndex, "stepAfterSecondReversal", out row.StepAfterSecondReversal, out message) ||
            !TryParseInt(cells, headerIndex, "targetReversals", out row.TargetReversals, out message))
        {
            return false;
        }

        if (!Enum.TryParse(Get(cells, headerIndex, "method"), true, out row.Method))
        {
            message = $"Invalid method: {Get(cells, headerIndex, "method")}";
            return false;
        }

        if (!Enum.TryParse(Get(cells, headerIndex, "startType"), true, out row.StartType))
        {
            message = $"Invalid startType: {Get(cells, headerIndex, "startType")}";
            return false;
        }

        row.RDisplayMinMm = GetOptionalFloat(
            cells,
            headerIndex,
            "RDisplayMinMm",
            GetOptionalFloat(cells, headerIndex, "RDisplayMinExtendedMm", Experiment1StaircaseDefaults.DisplayRadiusMinMm));
        row.RDisplayMinExtendedMm = GetOptionalFloat(cells, headerIndex, "RDisplayMinExtendedMm", row.RDisplayMinMm);
        row.RDisplaySemicircleMm = GetOptionalFloat(cells, headerIndex, "RDisplaySemicircleMm", Experiment1StaircaseDefaults.DisplayRadiusSemicircleMm);
        row.RDisplayMaxMm = GetOptionalFloat(cells, headerIndex, "RDisplayMaxMm", Experiment1StaircaseDefaults.DisplayRadiusMaxMm);
        row.RDisplayLowStartMm = GetOptionalFloat(cells, headerIndex, "RDisplayLowStartMm", Experiment1StaircaseDefaults.LowStartRDisplayMm);
        row.VisualReferenceWidthMm = GetOptionalFloat(
            cells,
            headerIndex,
            "visualReferenceWidthMm",
            row.RDisplaySemicircleMm * 2.0f);

        var rDisplayAtStart = Experiment1StaircaseTrack.RadiusDisplayMmFromX(
            row.XStart,
            row.RDisplayMinMm,
            row.RDisplayMaxMm);
        row.ReferenceDisplayMode = GetOptional(cells, headerIndex, "referenceDisplayMode");
        if (string.IsNullOrEmpty(row.ReferenceDisplayMode))
        {
            row.ReferenceDisplayMode = Experiment1StaircaseDefaults.ReferenceDisplayMode(
                rDisplayAtStart,
                row.RDisplaySemicircleMm);
        }

        row.ReferenceDisplayWidthMm = GetOptionalFloat(
            cells,
            headerIndex,
            "referenceDisplayWidthMm",
            Experiment1StaircaseDefaults.ReferenceDisplayWidthMm(
                rDisplayAtStart,
                row.RDisplaySemicircleMm));
        row.GuideRangeMm = GetOptionalFloat(
            cells,
            headerIndex,
            "guideRangeMm",
            Experiment1StaircaseDefaults.WMatchedGuideRangeMm(row.StimulusWidthMm));
        row.GuideHalfRangeMm = GetOptionalFloat(
            cells,
            headerIndex,
            "guideHalfRangeMm",
            row.GuideRangeMm * 0.5f);
        row.GuideSpeedMmPerSec = GetOptionalFloat(cells, headerIndex, "guideSpeedMmPerSec", Experiment1StaircaseDefaults.WMatchedGuideSpeedMmPerSec);
        row.GuideCycles = GetOptionalInt(cells, headerIndex, "guideCycles", Mathf.CeilToInt(Experiment1StaircaseDefaults.WMatchedGuideRoundTrips));
        row.GuideRoundTrips = GetOptionalFloat(cells, headerIndex, "guideRoundTrips", row.GuideCycles);
        row.HapticFocusSec = GetOptionalFloat(
            cells,
            headerIndex,
            "hapticFocusSec",
            Experiment1StaircaseDefaults.WMatchedHapticFocusSec(row.StimulusWidthMm));
        row.HapticFocusSecThisTrial = GetOptionalFloat(cells, headerIndex, "hapticFocusSecThisTrial", row.HapticFocusSec);
        row.HapticFocusProfile = GetOptional(cells, headerIndex, "hapticFocusProfile");
        if (string.IsNullOrWhiteSpace(row.HapticFocusProfile))
        {
            row.HapticFocusProfile = "ByW_3_4p5_6";
        }
        row.EndpointPauseSec = GetOptionalFloat(cells, headerIndex, "endpointPauseSec", Experiment1StaircaseDefaults.WMatchedEndpointPauseSec);
        row.FingerRadiusMm = GetOptionalFloat(cells, headerIndex, "fingerRadiusMm", 7.8f);
        row.GapM = GetOptionalFloat(cells, headerIndex, "gapM", -0.006f);
        row.PlaneYz = GetOptional(cells, headerIndex, "planeYz");

        message = string.Empty;
        return true;
    }

    private static bool ValidateParticipantRows(
        string participantId,
        List<Experiment1StaircaseRandomizationRow> rows,
        out string message)
    {
        var randomSeed = rows[0].RandomSeed;
        var uniqueTrackIds = new HashSet<int>();
        var uniqueCombos = new HashSet<string>();
        var firstRowsByTrackId = new Dictionary<int, Experiment1StaircaseRandomizationRow>();

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.RandomSeed != randomSeed)
            {
                message = $"participantId={participantId} has inconsistent randomSeed values";
                return false;
            }

            if (row.TargetReversals != Experiment1StaircaseDefaults.TargetReversals)
            {
                message = $"participantId={participantId} has targetReversals={row.TargetReversals}";
                return false;
            }

            if (!Approximately(row.XMin, 0.0f) || !Approximately(row.XMax, 1.0f))
            {
                message = $"participantId={participantId} has invalid xMin/xMax for trackId={row.TrackId}";
                return false;
            }

            if (row.RDisplayMinMm <= 0.0f ||
                row.RDisplaySemicircleMm < row.RDisplayMinMm ||
                row.RDisplayMaxMm < row.RDisplaySemicircleMm ||
                row.RDisplayLowStartMm < row.RDisplayMinMm ||
                row.RDisplayLowStartMm > row.RDisplayMaxMm)
            {
                message = $"participantId={participantId} has invalid display range for trackId={row.TrackId}";
                return false;
            }

            if (row.GuideRangeMm <= 0.0f ||
                row.GuideHalfRangeMm <= 0.0f ||
                row.GuideSpeedMmPerSec <= 0.0f ||
                row.GuideRoundTrips < 0.5f ||
                row.HapticFocusSec < 0.0f ||
                row.EndpointPauseSec < 0.0f)
            {
                message = $"participantId={participantId} has invalid guide profile for trackId={row.TrackId}";
                return false;
            }

            var expectedStartRadius = row.StartType == Experiment1StartType.HighStart
                ? row.RDisplaySemicircleMm
                : row.RDisplayLowStartMm;
            var expectedXStart = Experiment1StaircaseTrack.XFromRDisplayMm(
                expectedStartRadius,
                row.RDisplayMinMm,
                row.RDisplayMaxMm);
            if (!Approximately(row.XStart, expectedXStart))
            {
                message = $"participantId={participantId} has xStart mismatch for trackId={row.TrackId}";
                return false;
            }

            if (row.Method != Experiment1Method.Position)
            {
                message = $"participantId={participantId} has non-Position method for trackId={row.TrackId}";
                return false;
            }

            if (!Approximately(row.RDisplayMinExtendedMm, row.RDisplayMinMm))
            {
                message = $"participantId={participantId} has RDisplayMinExtendedMm/RDisplayMinMm mismatch for trackId={row.TrackId}";
                return false;
            }

            if (UsesWMatchedRowProfile(row) && !ValidateWMatchedRuntimeProfile(row, out var runtimeProfileError))
            {
                message = $"participantId={participantId} {runtimeProfileError} trackId={row.TrackId}";
                return false;
            }

            uniqueTrackIds.Add(row.TrackId);
            if (!firstRowsByTrackId.ContainsKey(row.TrackId))
            {
                firstRowsByTrackId.Add(row.TrackId, row);
                uniqueCombos.Add(row.CombinationKey);
            }
            else
            {
                var first = firstRowsByTrackId[row.TrackId];
                if (!string.Equals(first.CombinationKey, row.CombinationKey, StringComparison.Ordinal))
                {
                    message = $"participantId={participantId} has inconsistent rows for trackId={row.TrackId}";
                    return false;
                }
            }
        }

        if (uniqueTrackIds.Count != Experiment1StaircaseDefaults.TrackCount ||
            uniqueCombos.Count != Experiment1StaircaseDefaults.TrackCount)
        {
            message = $"participantId={participantId} expected {Experiment1StaircaseDefaults.TrackCount} unique tracks/combinations but found tracks={uniqueTrackIds.Count}, combos={uniqueCombos.Count}";
            return false;
        }

        for (var stage = 0; stage < Experiment1StaircaseDefaults.TargetReversals; stage++)
        {
            var stageTrackIds = new HashSet<int>();
            var stageOrderIndexes = new HashSet<int>();
            var stageCount = 0;

            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.StageIndex != stage)
                {
                    continue;
                }

                stageCount++;
                stageTrackIds.Add(row.TrackId);
                stageOrderIndexes.Add(row.StageOrderIndex);
            }

            if (stageCount != Experiment1StaircaseDefaults.TrackCount ||
                stageTrackIds.Count != Experiment1StaircaseDefaults.TrackCount ||
                stageOrderIndexes.Count != Experiment1StaircaseDefaults.TrackCount)
            {
                message = $"participantId={participantId} stage={stage} expected {Experiment1StaircaseDefaults.TrackCount} unique rows but found count={stageCount}, trackIds={stageTrackIds.Count}, orderIndexes={stageOrderIndexes.Count}";
                return false;
            }
        }

        message = string.Empty;
        return true;
    }

    private static bool UsesWMatchedRowProfile(Experiment1StaircaseRandomizationRow row)
    {
        return Approximately(row.VisualReferenceWidthMm, Experiment1StaircaseDefaults.CanonicalizeStimulusWidthMm(row.StimulusWidthMm)) &&
               Approximately(row.RDisplayMinMm, Experiment1StaircaseDefaults.WMatchedRDisplayMinMm(row.StimulusWidthMm)) &&
               Approximately(row.RDisplaySemicircleMm, Experiment1StaircaseDefaults.WMatchedRDisplaySemicircleMm(row.StimulusWidthMm)) &&
               Approximately(row.RDisplayMaxMm, Experiment1StaircaseDefaults.WMatchedRDisplayMaxMm(row.StimulusWidthMm));
    }

    private static bool ValidateWMatchedRuntimeProfile(Experiment1StaircaseRandomizationRow row, out string message)
    {
        if (!Approximately(row.StepInitial, Experiment1StaircaseDefaults.WMatchedStepInitialX) ||
            !Approximately(row.StepAfterFirstReversal, Experiment1StaircaseDefaults.WMatchedStepAfterFirstReversalX) ||
            !Approximately(row.StepAfterSecondReversal, Experiment1StaircaseDefaults.WMatchedStepAfterSecondReversalX))
        {
            message = "has WMatched step schedule mismatch.";
            return false;
        }

        if (!Approximately(row.GuideRangeMm, Experiment1StaircaseDefaults.WMatchedGuideRangeMm(row.StimulusWidthMm)) ||
            !Approximately(row.GuideHalfRangeMm, Experiment1StaircaseDefaults.WMatchedGuideHalfRangeMm(row.StimulusWidthMm)) ||
            !Approximately(row.GuideSpeedMmPerSec, Experiment1StaircaseDefaults.WMatchedGuideSpeedMmPerSec) ||
            !Approximately(row.GuideRoundTrips, Experiment1StaircaseDefaults.WMatchedGuideRoundTrips) ||
            !Approximately(row.HapticFocusSec, Experiment1StaircaseDefaults.WMatchedHapticFocusSec(row.StimulusWidthMm)) ||
            !Approximately(row.HapticFocusSecThisTrial, Experiment1StaircaseDefaults.WMatchedHapticFocusSec(row.StimulusWidthMm)) ||
            !string.Equals(row.HapticFocusProfile, "ByW_3_4p5_6", StringComparison.Ordinal) ||
            !Approximately(row.EndpointPauseSec, Experiment1StaircaseDefaults.WMatchedEndpointPauseSec))
        {
            message = "has WMatched guide/focus profile mismatch.";
            return false;
        }

        message = string.Empty;
        return true;
    }

    private static List<string> SplitCsvLine(string line)
    {
        var cells = new List<string>();
        var current = string.Empty;
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current += "\"";
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                cells.Add(current);
                current = string.Empty;
            }
            else
            {
                current += c;
            }
        }

        cells.Add(current);
        return cells;
    }

    private static string Get(List<string> cells, Dictionary<string, int> headerIndex, string column)
    {
        if (!headerIndex.TryGetValue(column, out var index) || index < 0 || index >= cells.Count)
        {
            return string.Empty;
        }

        return cells[index];
    }

    private static string GetOptional(List<string> cells, Dictionary<string, int> headerIndex, string column)
    {
        return headerIndex.ContainsKey(column) ? Get(cells, headerIndex, column) : string.Empty;
    }

    private static int GetOptionalInt(
        List<string> cells,
        Dictionary<string, int> headerIndex,
        string column,
        int fallback)
    {
        return headerIndex.ContainsKey(column) &&
               int.TryParse(Get(cells, headerIndex, column), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : fallback;
    }

    private static float GetOptionalFloat(
        List<string> cells,
        Dictionary<string, int> headerIndex,
        string column,
        float fallback)
    {
        return headerIndex.ContainsKey(column) &&
               float.TryParse(Get(cells, headerIndex, column), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : fallback;
    }

    private static bool TryParseInt(
        List<string> cells,
        Dictionary<string, int> headerIndex,
        string column,
        out int value,
        out string message)
    {
        if (int.TryParse(Get(cells, headerIndex, column), NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
        {
            message = string.Empty;
            return true;
        }

        message = $"Invalid integer in {column}: {Get(cells, headerIndex, column)}";
        return false;
    }

    private static bool TryParseFloat(
        List<string> cells,
        Dictionary<string, int> headerIndex,
        string column,
        out float value,
        out string message)
    {
        if (float.TryParse(Get(cells, headerIndex, column), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
        {
            message = string.Empty;
            return true;
        }

        message = $"Invalid float in {column}: {Get(cells, headerIndex, column)}";
        return false;
    }

    private static bool Approximately(float a, float b)
    {
        return Mathf.Abs(a - b) <= 0.0001f;
    }
}
