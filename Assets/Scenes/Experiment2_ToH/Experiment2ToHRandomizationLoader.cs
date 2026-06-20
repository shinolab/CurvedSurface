using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

[Serializable]
public struct Experiment2ToHRandomizationEntry
{
    public string ParticipantId;
    public int RandomSeed;
    public int StageIndex;
    public int StageOrderIndex;
    public int TrackOrderId;
    public int ConditionId;
    public Experiment2ToHMethod Method;
    public float ThetaMaxDeg;
    public float ThetaMaxRad;
    public Experiment2ToHStartType StartType;
    public float StimulusWidthMm;
    public float LowStartMm;
    public float HighStartMm;
    public float DMinMm;
    public float DMaxMm;
    public string StepScheduleType;
    public int StageOrderCycle;
}

public sealed class Experiment2ToHRandomizationLoader
{
    public const int LegacyTracksPerStage = 16;
    private const string CsvFileName = "randomization_master.csv";
    private const string LegacyCsvSubfolder = "Experiment2_ToH";
    private const string ThreeThetaCsvSubfolder = "Experiment2_ToH_3Theta";
    private const string PositionOnly4ThetaCsvSubfolder = "Experiment2_ToH_4Theta_PositionOnly";
    private const string LegacyHeaderLine = "participantId,randomSeed,stageIndex,stageOrderIndex,trackOrderId,conditionId,method,thetaMaxDeg,thetaMaxRad,startType,stimulusWidthMm";
    private const string ThreeThetaHeaderLine = "participantId,randomSeed,stageIndex,stageOrderIndex,trackOrderId,conditionId,method,thetaMaxDeg,thetaMaxRad,startType,stimulusWidthMm,highStartMm,dMinMm,dMaxMm,stepScheduleType";
    private const string PositionOnly4ThetaHeaderLine = "participantId,randomSeed,stageIndex,stageOrderIndex,trackOrderId,conditionId,method,thetaMaxDeg,thetaMaxRad,startType,stimulusWidthMm,lowStartMm,highStartMm,dMinMm,dMaxMm,stepScheduleType";

    private readonly Dictionary<int, Dictionary<int, Experiment2ToHRandomizationEntry>> _stageEntriesByTrackOrderId =
        new Dictionary<int, Dictionary<int, Experiment2ToHRandomizationEntry>>();

    private readonly Dictionary<int, Dictionary<int, Experiment2ToHRandomizationEntry>> _stageEntriesByStageOrderIndex =
        new Dictionary<int, Dictionary<int, Experiment2ToHRandomizationEntry>>();

    private Experiment2ToHStaircaseProfile _profile;

    public string CsvPath { get; private set; } = string.Empty;
    public string ParticipantId { get; private set; } = string.Empty;
    public bool IsLoaded { get; private set; }
    public string Error { get; private set; } = string.Empty;
    public int TracksPerStage => Experiment2ToHStaircaseDefaults.TrackCountForProfile(_profile);
    public Experiment2ToHStaircaseProfile Profile => _profile;

    public Experiment2ToHRandomizationLoader()
        : this(Experiment2ToHStaircaseProfile.Legacy4Theta)
    {
    }

    public Experiment2ToHRandomizationLoader(Experiment2ToHStaircaseProfile profile)
    {
        _profile = profile;
    }

    public void SetProfile(Experiment2ToHStaircaseProfile profile)
    {
        if (_profile == profile)
        {
            return;
        }

        _profile = profile;
        Clear();
    }

    public bool LoadForParticipant(string participantId)
    {
        return LoadForParticipant(participantId, DefaultCsvPath(_profile));
    }

    public bool LoadForParticipant(string participantId, string csvPath)
    {
        Clear();
        CsvPath = csvPath;
        ParticipantId = NormalizeParticipantId(participantId);

        if (string.IsNullOrEmpty(ParticipantId))
        {
            return Fail("participantId is empty.");
        }

        if (string.IsNullOrEmpty(CsvPath) || !File.Exists(CsvPath))
        {
            return Fail($"randomization_master.csv was not found at {CsvPath}");
        }

        string[] lines;
        try
        {
            lines = File.ReadAllLines(CsvPath);
        }
        catch (Exception ex)
        {
            return Fail($"failed to read randomization_master.csv: {ex.Message}");
        }

        if (lines.Length == 0)
        {
            return Fail("randomization_master.csv is empty.");
        }

        if (!string.Equals(lines[0].Trim('\uFEFF'), HeaderLineForProfile(_profile), StringComparison.Ordinal))
        {
            return Fail("randomization_master.csv header does not match the expected schema.");
        }

        var rowsForParticipant = new List<Experiment2ToHRandomizationEntry>();
        var rowNumber = 1;
        int? participantRandomSeed = null;
        var expectedColumnCount = ExpectedColumnCountForProfile(_profile);

        for (var i = 1; i < lines.Length; i++)
        {
            rowNumber++;
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var cells = ParseCsvLine(line);
            if (cells.Count != expectedColumnCount)
            {
                return Fail($"row {rowNumber}: expected {expectedColumnCount} columns but found {cells.Count}.");
            }

            var rowParticipantId = NormalizeParticipantId(cells[0]);
            if (!string.Equals(rowParticipantId, ParticipantId, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!TryParseInt(cells[1], out var rowRandomSeed))
            {
                return Fail($"row {rowNumber}: randomSeed is invalid.");
            }

            if (!TryParseInt(cells[2], out var stageIndex))
            {
                return Fail($"row {rowNumber}: stageIndex is invalid.");
            }

            if (!TryParseInt(cells[3], out var stageOrderIndex))
            {
                return Fail($"row {rowNumber}: stageOrderIndex is invalid.");
            }

            if (!TryParseInt(cells[4], out var trackOrderId))
            {
                return Fail($"row {rowNumber}: trackOrderId is invalid.");
            }

            if (!TryParseInt(cells[5], out var conditionId))
            {
                return Fail($"row {rowNumber}: conditionId is invalid.");
            }

            if (!TryParseMethod(cells[6], out var method))
            {
                return Fail($"row {rowNumber}: method must be Position or Strength.");
            }

            if (!TryParseFloat(cells[7], out var thetaMaxDeg))
            {
                return Fail($"row {rowNumber}: thetaMaxDeg is invalid.");
            }

            if (!TryParseFloat(cells[8], out var thetaMaxRad))
            {
                return Fail($"row {rowNumber}: thetaMaxRad is invalid.");
            }

            if (!TryParseStartType(cells[9], out var startType))
            {
                return Fail($"row {rowNumber}: startType must be LowStart or HighStart.");
            }

            if (!TryParseFloat(cells[10], out var stimulusWidthMm))
            {
                return Fail($"row {rowNumber}: stimulusWidthMm is invalid.");
            }

            var lowStartMm = Experiment2ToHTrack.LowStartForMethod(method, _profile);
            var highStartMm = Experiment2ToHTrack.HighStartForMethod(method, _profile);
            var dMinMm = Experiment2ToHStaircaseDefaults.DistanceMinMm;
            var dMaxMm = Experiment2ToHStaircaseDefaults.DistanceMaxMmForProfile(_profile);
            var stepScheduleType = Experiment2ToHTrack.StepScheduleTypeFor(method, _profile);

            if (_profile == Experiment2ToHStaircaseProfile.ThreeThetaMethodSpecific)
            {
                if (!TryParseFloat(cells[11], out highStartMm))
                {
                    return Fail($"row {rowNumber}: highStartMm is invalid.");
                }

                if (!TryParseFloat(cells[12], out dMinMm))
                {
                    return Fail($"row {rowNumber}: dMinMm is invalid.");
                }

                if (!TryParseFloat(cells[13], out dMaxMm))
                {
                    return Fail($"row {rowNumber}: dMaxMm is invalid.");
                }

                stepScheduleType = cells[14] != null ? cells[14].Trim() : string.Empty;
            }
            else if (_profile == Experiment2ToHStaircaseProfile.PositionOnly4Theta)
            {
                if (!TryParseFloat(cells[11], out lowStartMm))
                {
                    return Fail($"row {rowNumber}: lowStartMm is invalid.");
                }

                if (!TryParseFloat(cells[12], out highStartMm))
                {
                    return Fail($"row {rowNumber}: highStartMm is invalid.");
                }

                if (!TryParseFloat(cells[13], out dMinMm))
                {
                    return Fail($"row {rowNumber}: dMinMm is invalid.");
                }

                if (!TryParseFloat(cells[14], out dMaxMm))
                {
                    return Fail($"row {rowNumber}: dMaxMm is invalid.");
                }

                stepScheduleType = cells[15] != null ? cells[15].Trim() : string.Empty;
            }

            if (participantRandomSeed.HasValue && participantRandomSeed.Value != rowRandomSeed)
            {
                return Fail($"row {rowNumber}: randomSeed differs within participant {ParticipantId}.");
            }

            participantRandomSeed = rowRandomSeed;

            var entry = new Experiment2ToHRandomizationEntry
            {
                ParticipantId = rowParticipantId,
                RandomSeed = rowRandomSeed,
                StageIndex = stageIndex,
                StageOrderIndex = stageOrderIndex,
                TrackOrderId = trackOrderId,
                ConditionId = conditionId,
                Method = method,
                ThetaMaxDeg = thetaMaxDeg,
                ThetaMaxRad = thetaMaxRad,
                StartType = startType,
                StimulusWidthMm = stimulusWidthMm,
                LowStartMm = lowStartMm,
                HighStartMm = highStartMm,
                DMinMm = dMinMm,
                DMaxMm = dMaxMm,
                StepScheduleType = stepScheduleType,
                StageOrderCycle = 1,
            };

            var validationError = ValidateEntryMapping(entry, rowNumber);
            if (!string.IsNullOrEmpty(validationError))
            {
                return Fail(validationError);
            }

            rowsForParticipant.Add(entry);
        }

        if (rowsForParticipant.Count == 0)
        {
            return Fail($"participant {ParticipantId} not found in randomization_master.csv");
        }

        var stageBuckets = new Dictionary<int, List<Experiment2ToHRandomizationEntry>>();
        for (var i = 0; i < rowsForParticipant.Count; i++)
        {
            var entry = rowsForParticipant[i];
            if (!stageBuckets.TryGetValue(entry.StageIndex, out var bucket))
            {
                bucket = new List<Experiment2ToHRandomizationEntry>(TracksPerStage);
                stageBuckets.Add(entry.StageIndex, bucket);
            }

            bucket.Add(entry);
        }

        if (_profile == Experiment2ToHStaircaseProfile.PositionOnly4Theta)
        {
            return LoadSingleStageOrderForAllStages(stageBuckets);
        }

        for (var stageIndex = 0; stageIndex < Experiment2ToHStaircaseDefaults.StageCount; stageIndex++)
        {
            if (!stageBuckets.TryGetValue(stageIndex, out var stageRows))
            {
                return Fail($"participant {ParticipantId} is missing stageIndex {stageIndex}.");
            }

            if (stageRows.Count != TracksPerStage)
            {
                return Fail($"participant {ParticipantId} stageIndex {stageIndex} has {stageRows.Count} rows; expected {TracksPerStage}.");
            }

            var byTrackOrderId = new Dictionary<int, Experiment2ToHRandomizationEntry>(TracksPerStage);
            var byStageOrderIndex = new Dictionary<int, Experiment2ToHRandomizationEntry>(TracksPerStage);

            for (var i = 0; i < stageRows.Count; i++)
            {
                var entry = stageRows[i];
                if (byTrackOrderId.ContainsKey(entry.TrackOrderId))
                {
                    return Fail($"participant {ParticipantId} stageIndex {stageIndex} has duplicate trackOrderId {entry.TrackOrderId}.");
                }

                if (byStageOrderIndex.ContainsKey(entry.StageOrderIndex))
                {
                    return Fail($"participant {ParticipantId} stageIndex {stageIndex} has duplicate stageOrderIndex {entry.StageOrderIndex}.");
                }

                byTrackOrderId.Add(entry.TrackOrderId, entry);
                byStageOrderIndex.Add(entry.StageOrderIndex, entry);
            }

            for (var expected = 1; expected <= TracksPerStage; expected++)
            {
                if (!byTrackOrderId.ContainsKey(expected))
                {
                    return Fail($"participant {ParticipantId} stageIndex {stageIndex} is missing trackOrderId {expected}.");
                }

                if (!byStageOrderIndex.ContainsKey(expected))
                {
                    return Fail($"participant {ParticipantId} stageIndex {stageIndex} is missing stageOrderIndex {expected}.");
                }
            }

            var orderValidationError = ValidateStageOrdering(stageIndex, byStageOrderIndex);
            if (!string.IsNullOrEmpty(orderValidationError))
            {
                return Fail(orderValidationError);
            }

            _stageEntriesByTrackOrderId.Add(stageIndex, byTrackOrderId);
            _stageEntriesByStageOrderIndex.Add(stageIndex, byStageOrderIndex);
        }

        foreach (var stageIndex in stageBuckets.Keys)
        {
            if (stageIndex < 0 || stageIndex >= Experiment2ToHStaircaseDefaults.StageCount)
            {
                return Fail($"participant {ParticipantId} has unsupported stageIndex {stageIndex}.");
            }
        }

        Error = string.Empty;
        IsLoaded = true;
        return true;
    }

    private bool LoadSingleStageOrderForAllStages(
        Dictionary<int, List<Experiment2ToHRandomizationEntry>> stageBuckets)
    {
        foreach (var stageIndex in stageBuckets.Keys)
        {
            if (stageIndex != 0)
            {
                return Fail($"participant {ParticipantId} has unsupported stageIndex {stageIndex}; {Experiment2ToHStaircaseProfile.PositionOnly4Theta} expects only stageIndex 0.");
            }
        }

        if (!stageBuckets.TryGetValue(0, out var stageRows))
        {
            return Fail($"participant {ParticipantId} is missing stageIndex 0.");
        }

        if (stageRows.Count != TracksPerStage)
        {
            return Fail($"participant {ParticipantId} stageIndex 0 has {stageRows.Count} rows; expected {TracksPerStage}.");
        }

        var baseByTrackOrderId = new Dictionary<int, Experiment2ToHRandomizationEntry>(TracksPerStage);
        var baseByStageOrderIndex = new Dictionary<int, Experiment2ToHRandomizationEntry>(TracksPerStage);

        for (var i = 0; i < stageRows.Count; i++)
        {
            var entry = stageRows[i];
            if (baseByTrackOrderId.ContainsKey(entry.TrackOrderId))
            {
                return Fail($"participant {ParticipantId} stageIndex 0 has duplicate trackOrderId {entry.TrackOrderId}.");
            }

            if (baseByStageOrderIndex.ContainsKey(entry.StageOrderIndex))
            {
                return Fail($"participant {ParticipantId} stageIndex 0 has duplicate stageOrderIndex {entry.StageOrderIndex}.");
            }

            baseByTrackOrderId.Add(entry.TrackOrderId, entry);
            baseByStageOrderIndex.Add(entry.StageOrderIndex, entry);
        }

        for (var expected = 1; expected <= TracksPerStage; expected++)
        {
            if (!baseByTrackOrderId.ContainsKey(expected))
            {
                return Fail($"participant {ParticipantId} stageIndex 0 is missing trackOrderId {expected}.");
            }

            if (!baseByStageOrderIndex.ContainsKey(expected))
            {
                return Fail($"participant {ParticipantId} stageIndex 0 is missing stageOrderIndex {expected}.");
            }
        }

        var orderValidationError = ValidateStageOrdering(0, baseByStageOrderIndex);
        if (!string.IsNullOrEmpty(orderValidationError))
        {
            return Fail(orderValidationError);
        }

        for (var stageIndex = 0; stageIndex < Experiment2ToHStaircaseDefaults.StageCount; stageIndex++)
        {
            var byTrackOrderId = new Dictionary<int, Experiment2ToHRandomizationEntry>(TracksPerStage);
            var byStageOrderIndex = new Dictionary<int, Experiment2ToHRandomizationEntry>(TracksPerStage);

            foreach (var pair in baseByTrackOrderId)
            {
                var entry = pair.Value;
                entry.StageIndex = stageIndex;
                byTrackOrderId.Add(pair.Key, entry);
            }

            foreach (var pair in baseByStageOrderIndex)
            {
                var entry = pair.Value;
                entry.StageIndex = stageIndex;
                byStageOrderIndex.Add(pair.Key, entry);
            }

            _stageEntriesByTrackOrderId.Add(stageIndex, byTrackOrderId);
            _stageEntriesByStageOrderIndex.Add(stageIndex, byStageOrderIndex);
        }

        Error = string.Empty;
        IsLoaded = true;
        return true;
    }

    public bool TryGetEntry(int stageIndex, int trackOrderId, out Experiment2ToHRandomizationEntry entry)
    {
        entry = default(Experiment2ToHRandomizationEntry);
        if (!IsLoaded)
        {
            return false;
        }

        return _stageEntriesByTrackOrderId.TryGetValue(stageIndex, out var stage)
            && stage.TryGetValue(trackOrderId, out entry);
    }

    public bool TrySelectTrack(
        int stageIndex,
        IList<Experiment2ToHTrack> candidates,
        out Experiment2ToHTrack selectedTrack,
        out Experiment2ToHRandomizationEntry selectedEntry)
    {
        selectedTrack = null;
        selectedEntry = default(Experiment2ToHRandomizationEntry);

        if (!IsLoaded)
        {
            Error = "randomization was not loaded.";
            return false;
        }

        if (candidates == null || candidates.Count == 0)
        {
            Error = "no candidate tracks are available.";
            return false;
        }

        if (!_stageEntriesByTrackOrderId.TryGetValue(stageIndex, out var stage))
        {
            Error = $"randomization for stageIndex {stageIndex} was not found.";
            return false;
        }

        var minStageTrialCount = int.MaxValue;
        for (var i = 0; i < candidates.Count; i++)
        {
            var candidate = candidates[i];
            if (candidate == null)
            {
                continue;
            }

            if (candidate.TrialCountInStage < minStageTrialCount)
            {
                minStageTrialCount = candidate.TrialCountInStage;
            }
        }

        if (minStageTrialCount == int.MaxValue)
        {
            Error = "no non-null candidate tracks are available.";
            return false;
        }

        var bestStageOrderIndex = int.MaxValue;
        for (var i = 0; i < candidates.Count; i++)
        {
            var candidate = candidates[i];
            if (candidate == null || candidate.TrialCountInStage != minStageTrialCount)
            {
                continue;
            }

            if (!stage.TryGetValue(candidate.TrackOrderId, out var entry))
            {
                Error = $"trackOrderId {candidate.TrackOrderId} was not found in randomization stageIndex {stageIndex}.";
                return false;
            }

            if (entry.StageOrderIndex < bestStageOrderIndex)
            {
                bestStageOrderIndex = entry.StageOrderIndex;
                selectedTrack = candidate;
                entry.StageOrderCycle = minStageTrialCount + 1;
                selectedEntry = entry;
            }
        }

        if (selectedTrack == null)
        {
            Error = "no randomized candidate track could be selected.";
            return false;
        }

        Error = string.Empty;
        return true;
    }

    public void Clear()
    {
        _stageEntriesByTrackOrderId.Clear();
        _stageEntriesByStageOrderIndex.Clear();
        ParticipantId = string.Empty;
        Error = string.Empty;
        IsLoaded = false;
    }

    public static string DefaultCsvPath()
    {
        return DefaultCsvPath(Experiment2ToHStaircaseProfile.Legacy4Theta);
    }

    public static string DefaultCsvPath(Experiment2ToHStaircaseProfile profile)
    {
        string subfolder;
        switch (profile)
        {
            case Experiment2ToHStaircaseProfile.ThreeThetaMethodSpecific:
                subfolder = ThreeThetaCsvSubfolder;
                break;
            case Experiment2ToHStaircaseProfile.PositionOnly4Theta:
                subfolder = PositionOnly4ThetaCsvSubfolder;
                break;
            case Experiment2ToHStaircaseProfile.Legacy4Theta:
            default:
                subfolder = LegacyCsvSubfolder;
                break;
        }

        return Path.Combine(Application.streamingAssetsPath, subfolder, CsvFileName);
    }

    public static bool TryGetExpectedMapping(
        int trackOrderId,
        out int conditionId,
        out Experiment2ToHMethod method,
        out float thetaMaxRad,
        out Experiment2ToHStartType startType)
    {
        conditionId = 0;
        method = Experiment2ToHMethod.Position;
        thetaMaxRad = 0.0f;
        startType = Experiment2ToHStartType.LowStart;

        return TryGetExpectedMapping(
            Experiment2ToHStaircaseProfile.Legacy4Theta,
            trackOrderId,
            out conditionId,
            out method,
            out thetaMaxRad,
            out startType);
    }

    public static bool TryGetExpectedMapping(
        Experiment2ToHStaircaseProfile profile,
        int trackOrderId,
        out int conditionId,
        out Experiment2ToHMethod method,
        out float thetaMaxRad,
        out Experiment2ToHStartType startType)
    {
        conditionId = 0;
        method = Experiment2ToHMethod.Position;
        thetaMaxRad = 0.0f;
        startType = Experiment2ToHStartType.LowStart;

        var tracksPerStage = Experiment2ToHStaircaseDefaults.TrackCountForProfile(profile);
        if (trackOrderId < 1 || trackOrderId > tracksPerStage)
        {
            return false;
        }

        var zeroBased = trackOrderId - 1;
        var thetaCount = Experiment2ToHStaircaseDefaults.ThetaCountForProfile(profile);
        var tracksPerMethod = thetaCount * 2;
        var methodIndex = zeroBased / tracksPerMethod;
        var conditionOffset = (zeroBased % tracksPerMethod) / 2;
        method = methodIndex == 0 ? Experiment2ToHMethod.Position : Experiment2ToHMethod.Strength;
        conditionId = methodIndex * thetaCount + conditionOffset + 1;
        thetaMaxRad = ThetaForConditionOffset(profile, conditionOffset);
        startType = (zeroBased % 2) == 0 ? Experiment2ToHStartType.LowStart : Experiment2ToHStartType.HighStart;
        return true;
    }

    private string ValidateEntryMapping(Experiment2ToHRandomizationEntry entry, int rowNumber)
    {
        if (entry.StageIndex < 0 || entry.StageIndex >= Experiment2ToHStaircaseDefaults.StageCount)
        {
            return $"row {rowNumber}: unsupported stageIndex {entry.StageIndex}.";
        }

        if (entry.StageOrderIndex < 1 || entry.StageOrderIndex > TracksPerStage)
        {
            return $"row {rowNumber}: stageOrderIndex must be 1..{TracksPerStage}.";
        }

        if (!TryGetExpectedMapping(_profile, entry.TrackOrderId, out var expectedConditionId, out var expectedMethod, out var expectedThetaRad, out var expectedStartType))
        {
            return $"row {rowNumber}: trackOrderId must be 1..{TracksPerStage}.";
        }

        if (entry.ConditionId != expectedConditionId)
        {
            return $"row {rowNumber}: conditionId {entry.ConditionId} does not match trackOrderId {entry.TrackOrderId}.";
        }

        if (entry.Method != expectedMethod)
        {
            return $"row {rowNumber}: method {entry.Method} does not match trackOrderId {entry.TrackOrderId}.";
        }

        if (entry.StartType != expectedStartType)
        {
            return $"row {rowNumber}: startType {entry.StartType} does not match trackOrderId {entry.TrackOrderId}.";
        }

        if (Mathf.Abs(entry.ThetaMaxRad - expectedThetaRad) > 0.0005f)
        {
            return $"row {rowNumber}: thetaMaxRad does not match trackOrderId {entry.TrackOrderId}.";
        }

        if (Mathf.Abs(entry.ThetaMaxDeg - expectedThetaRad * Mathf.Rad2Deg) > 0.05f)
        {
            return $"row {rowNumber}: thetaMaxDeg does not match trackOrderId {entry.TrackOrderId}.";
        }

        if (Mathf.Abs(entry.StimulusWidthMm - Experiment2ToHStaircaseDefaults.StimulusWidthMm) > 0.001f)
        {
            return $"row {rowNumber}: stimulusWidthMm must be {Experiment2ToHStaircaseDefaults.StimulusWidthMm:F1}.";
        }

        if (_profile == Experiment2ToHStaircaseProfile.ThreeThetaMethodSpecific)
        {
            var expectedHighStartMm = Experiment2ToHTrack.HighStartForMethod(entry.Method, _profile);
            var expectedDMaxMm = Experiment2ToHStaircaseDefaults.DistanceMaxMmForProfile(_profile);
            var expectedStepScheduleType = Experiment2ToHTrack.StepScheduleTypeFor(entry.Method, _profile);

            if (Mathf.Abs(entry.HighStartMm - expectedHighStartMm) > 0.001f)
            {
                return $"row {rowNumber}: highStartMm must be {expectedHighStartMm:F1}.";
            }

            if (Mathf.Abs(entry.DMinMm - Experiment2ToHStaircaseDefaults.DistanceMinMm) > 0.001f)
            {
                return $"row {rowNumber}: dMinMm must be {Experiment2ToHStaircaseDefaults.DistanceMinMm:F1}.";
            }

            if (Mathf.Abs(entry.DMaxMm - expectedDMaxMm) > 0.001f)
            {
                return $"row {rowNumber}: dMaxMm must be {expectedDMaxMm:F1}.";
            }

            if (!string.Equals(entry.StepScheduleType, expectedStepScheduleType, StringComparison.Ordinal))
            {
                return $"row {rowNumber}: stepScheduleType must be {expectedStepScheduleType}.";
            }
        }
        else if (_profile == Experiment2ToHStaircaseProfile.PositionOnly4Theta)
        {
            if (entry.Method != Experiment2ToHMethod.Position)
            {
                return $"row {rowNumber}: method must be Position for {Experiment2ToHStaircaseProfile.PositionOnly4Theta}.";
            }

            var expectedLowStartMm = Experiment2ToHTrack.LowStartForMethod(entry.Method, _profile);
            var expectedHighStartMm = Experiment2ToHTrack.HighStartForMethod(entry.Method, _profile);
            var expectedDMaxMm = Experiment2ToHStaircaseDefaults.DistanceMaxMmForProfile(_profile);
            var expectedStepScheduleType = Experiment2ToHTrack.StepScheduleTypeFor(entry.Method, _profile);

            if (Mathf.Abs(entry.LowStartMm - expectedLowStartMm) > 0.001f)
            {
                return $"row {rowNumber}: lowStartMm must be {expectedLowStartMm:F1}.";
            }

            if (Mathf.Abs(entry.HighStartMm - expectedHighStartMm) > 0.001f)
            {
                return $"row {rowNumber}: highStartMm must be {expectedHighStartMm:F1}.";
            }

            if (Mathf.Abs(entry.DMinMm - Experiment2ToHStaircaseDefaults.DistanceMinMm) > 0.001f)
            {
                return $"row {rowNumber}: dMinMm must be {Experiment2ToHStaircaseDefaults.DistanceMinMm:F1}.";
            }

            if (Mathf.Abs(entry.DMaxMm - expectedDMaxMm) > 0.001f)
            {
                return $"row {rowNumber}: dMaxMm must be {expectedDMaxMm:F1}.";
            }

            if (!string.Equals(entry.StepScheduleType, expectedStepScheduleType, StringComparison.Ordinal))
            {
                return $"row {rowNumber}: stepScheduleType must be {expectedStepScheduleType}.";
            }
        }

        return string.Empty;
    }

    private string ValidateStageOrdering(
        int stageIndex,
        Dictionary<int, Experiment2ToHRandomizationEntry> byStageOrderIndex)
    {
        if (_profile == Experiment2ToHStaircaseProfile.Legacy4Theta)
        {
            return string.Empty;
        }

        Experiment2ToHRandomizationEntry? previous = null;
        for (var stageOrderIndex = 1; stageOrderIndex <= TracksPerStage; stageOrderIndex++)
        {
            if (!byStageOrderIndex.TryGetValue(stageOrderIndex, out var current))
            {
                return $"participant {ParticipantId} stageIndex {stageIndex} is missing stageOrderIndex {stageOrderIndex}.";
            }

            if (previous.HasValue)
            {
                var prior = previous.Value;
                if (prior.ConditionId == current.ConditionId)
                {
                    return $"participant {ParticipantId} stageIndex {stageIndex} has consecutive conditionId {current.ConditionId}.";
                }
            }

            previous = current;
        }

        return string.Empty;
    }

    private static float ThetaForConditionOffset(
        Experiment2ToHStaircaseProfile profile,
        int conditionOffset)
    {
        var thetaValues = Experiment2ToHStaircaseDefaults.ThetaValuesForProfile(profile);
        if (conditionOffset >= 0 && conditionOffset < thetaValues.Length)
        {
            return thetaValues[conditionOffset];
        }

        return thetaValues[thetaValues.Length - 1];
    }

    private static string HeaderLineForProfile(Experiment2ToHStaircaseProfile profile)
    {
        switch (profile)
        {
            case Experiment2ToHStaircaseProfile.ThreeThetaMethodSpecific:
                return ThreeThetaHeaderLine;
            case Experiment2ToHStaircaseProfile.PositionOnly4Theta:
                return PositionOnly4ThetaHeaderLine;
            case Experiment2ToHStaircaseProfile.Legacy4Theta:
            default:
                return LegacyHeaderLine;
        }
    }

    private static int ExpectedColumnCountForProfile(Experiment2ToHStaircaseProfile profile)
    {
        switch (profile)
        {
            case Experiment2ToHStaircaseProfile.ThreeThetaMethodSpecific:
                return 15;
            case Experiment2ToHStaircaseProfile.PositionOnly4Theta:
                return 16;
            case Experiment2ToHStaircaseProfile.Legacy4Theta:
            default:
                return 11;
        }
    }

    private bool Fail(string error)
    {
        Error = $"Randomization CSV error: {error}";
        IsLoaded = false;
        _stageEntriesByTrackOrderId.Clear();
        _stageEntriesByStageOrderIndex.Clear();
        return false;
    }

    private static string NormalizeParticipantId(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();
    }

    private static bool TryParseInt(string value, out int parsed)
    {
        return int.TryParse(value != null ? value.Trim() : string.Empty, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed);
    }

    private static bool TryParseFloat(string value, out float parsed)
    {
        return float.TryParse(value != null ? value.Trim() : string.Empty, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed);
    }

    private static bool TryParseMethod(string value, out Experiment2ToHMethod method)
    {
        method = Experiment2ToHMethod.Position;
        var trimmed = value != null ? value.Trim() : string.Empty;
        if (string.Equals(trimmed, nameof(Experiment2ToHMethod.Position), StringComparison.Ordinal))
        {
            method = Experiment2ToHMethod.Position;
            return true;
        }

        if (string.Equals(trimmed, nameof(Experiment2ToHMethod.Strength), StringComparison.Ordinal))
        {
            method = Experiment2ToHMethod.Strength;
            return true;
        }

        return false;
    }

    private static bool TryParseStartType(string value, out Experiment2ToHStartType startType)
    {
        startType = Experiment2ToHStartType.LowStart;
        var trimmed = value != null ? value.Trim() : string.Empty;
        if (string.Equals(trimmed, nameof(Experiment2ToHStartType.LowStart), StringComparison.Ordinal))
        {
            startType = Experiment2ToHStartType.LowStart;
            return true;
        }

        if (string.Equals(trimmed, nameof(Experiment2ToHStartType.HighStart), StringComparison.Ordinal))
        {
            startType = Experiment2ToHStartType.HighStart;
            return true;
        }

        return false;
    }

    private static List<string> ParseCsvLine(string line)
    {
        var cells = new List<string>();
        var current = new System.Text.StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (ch == ',' && !inQuotes)
            {
                cells.Add(current.ToString());
                current.Length = 0;
            }
            else
            {
                current.Append(ch);
            }
        }

        cells.Add(current.ToString());
        return cells;
    }
}
