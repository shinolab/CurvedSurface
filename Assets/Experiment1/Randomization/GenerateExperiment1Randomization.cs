#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

public static class GenerateExperiment1Randomization
{
    private const string MenuPath = "Tools/Experiment1/Generate Randomization Master";
    private const string OutputDirectoryAssetPath = "Assets/StreamingAssets/Experiment1";
    private const string CsvFileName = "randomization_master.csv";
    private const string ValidationReportFileName = "randomization_validation_report.md";

    private const int ParticipantCount = 20;
    private const int TrialsPerParticipant = 48;
    private const int TactileConditionCount = 24;
    private const int ConditionCount = 48;
    private const int BaseSeed = 260601000;
    private const int CandidateCountPerParticipant = 20000;
    private const int LowHighMinimumDistance = 8;
    private const int EarlyTrialCount = 12;

    private static readonly int[] StimulusWidthsMm = { 10, 30, 50 };
    private static readonly float[] ThetaMaxDeg = { 22.5f, 45.0f, 67.5f, 90.0f };
    private static readonly Experiment1Method[] Methods =
    {
        Experiment1Method.Position,
        Experiment1Method.Strength
    };

    private enum PairOrder
    {
        LowFirst,
        HighFirst
    }

    [MenuItem(MenuPath)]
    public static void GenerateRandomizationMaster()
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var tactileDefinitions = CreateTactileDefinitions();
            var firstMethodTargets = CreateBalancedFirstMethodTargets();
            var pairOrderMatrix = CreateBalancedPairOrderMatrix();
            var rows = GenerateAllRows(tactileDefinitions, pairOrderMatrix, firstMethodTargets);
            var validation = Validate(rows, firstMethodTargets);

            if (!validation.AllHardChecksPassed)
            {
                throw new InvalidOperationException(validation.HardFailureMessage);
            }

            var outputDirectory = GetOutputDirectoryAbsolutePath();
            Directory.CreateDirectory(outputDirectory);

            var csvPath = Path.Combine(outputDirectory, CsvFileName);
            var reportPath = Path.Combine(outputDirectory, ValidationReportFileName);

            stopwatch.Stop();
            File.WriteAllText(csvPath, BuildCsv(rows), new UTF8Encoding(false));
            File.WriteAllText(reportPath, BuildValidationReport(rows, validation, stopwatch.Elapsed), new UTF8Encoding(false));

            AssetDatabase.Refresh();

            Debug.Log(
                $"Experiment1 randomization generated: {rows.Count} rows, " +
                $"{ParticipantCount} participants, elapsed {stopwatch.Elapsed.TotalSeconds:F2}s.\n" +
                $"{OutputDirectoryAssetPath}/{CsvFileName}\n" +
                $"{OutputDirectoryAssetPath}/{ValidationReportFileName}");

            EditorUtility.DisplayDialog(
                "Experiment1 Randomization",
                $"Generated {rows.Count} rows.\n\nCSV:\n{OutputDirectoryAssetPath}/{CsvFileName}\n\nValidation:\n{OutputDirectoryAssetPath}/{ValidationReportFileName}",
                "OK");
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            Debug.LogError("Experiment1 randomization generation failed. No CSV was written for this run.\n" + ex);
            EditorUtility.DisplayDialog(
                "Experiment1 Randomization Failed",
                "Hard constraint validation failed or generation could not complete. No CSV was written for this run.\n\n" + ex.Message,
                "OK");
        }
    }

    private static List<TrialRow> GenerateAllRows(
        TactileDefinition[] tactileDefinitions,
        PairOrder[,] pairOrderMatrix,
        Experiment1Method[] firstMethodTargets)
    {
        var allRows = new List<TrialRow>(ParticipantCount * TrialsPerParticipant);

        for (var participantIndex = 0; participantIndex < ParticipantCount; participantIndex++)
        {
            var randomSeed = BaseSeed + participantIndex + 1;
            var participantRows = GenerateParticipantRows(
                participantIndex,
                randomSeed,
                tactileDefinitions,
                pairOrderMatrix,
                firstMethodTargets[participantIndex]);

            allRows.AddRange(participantRows);
        }

        return allRows;
    }

    private static List<TrialRow> GenerateParticipantRows(
        int participantIndex,
        int randomSeed,
        TactileDefinition[] tactileDefinitions,
        PairOrder[,] pairOrderMatrix,
        Experiment1Method firstMethodTarget)
    {
        var random = new System.Random(randomSeed);
        List<TrialRow> bestRows = null;
        ScoreSummary bestScore = null;

        for (var candidateIndex = 0; candidateIndex < CandidateCountPerParticipant; candidateIndex++)
        {
            var firstHalfOrder = CreateShuffledTactileOrder(random);
            var secondHalfOrder = CreateDistanceConstrainedSecondHalfOrder(firstHalfOrder, random);

            if (secondHalfOrder == null)
            {
                continue;
            }

            var candidateRows = BuildParticipantRows(
                participantIndex,
                randomSeed,
                tactileDefinitions,
                pairOrderMatrix,
                firstHalfOrder,
                secondHalfOrder);

            if (!ParticipantDistanceConstraintPasses(candidateRows))
            {
                continue;
            }

            var candidateScore = ScoreParticipant(candidateRows, firstMethodTarget);
            if (bestRows == null || candidateScore.TotalScore < bestScore.TotalScore)
            {
                bestRows = candidateRows;
                bestScore = candidateScore;
            }
        }

        if (bestRows == null)
        {
            throw new InvalidOperationException(
                $"Could not generate a valid order for {ParticipantId(participantIndex)} after {CandidateCountPerParticipant} candidates.");
        }

        return bestRows;
    }

    private static List<TrialRow> BuildParticipantRows(
        int participantIndex,
        int randomSeed,
        TactileDefinition[] tactileDefinitions,
        PairOrder[,] pairOrderMatrix,
        int[] firstHalfOrder,
        int[] secondHalfOrder)
    {
        var rows = new List<TrialRow>(TrialsPerParticipant);
        var participantId = ParticipantId(participantIndex);

        for (var i = 0; i < firstHalfOrder.Length; i++)
        {
            AddTrialRow(
                rows,
                participantId,
                randomSeed,
                tactileDefinitions[firstHalfOrder[i] - 1],
                pairOrderMatrix[participantIndex, firstHalfOrder[i] - 1],
                true);
        }

        for (var i = 0; i < secondHalfOrder.Length; i++)
        {
            AddTrialRow(
                rows,
                participantId,
                randomSeed,
                tactileDefinitions[secondHalfOrder[i] - 1],
                pairOrderMatrix[participantIndex, secondHalfOrder[i] - 1],
                false);
        }

        return rows;
    }

    private static void AddTrialRow(
        List<TrialRow> rows,
        string participantId,
        int randomSeed,
        TactileDefinition tactileDefinition,
        PairOrder pairOrder,
        bool isFirstOccurrence)
    {
        var startType = StartTypeForOccurrence(pairOrder, isFirstOccurrence);
        var startIndex = startType == Experiment1StartType.LowStart ? 1 : 2;

        rows.Add(new TrialRow
        {
            ParticipantId = participantId,
            TrialIndex = rows.Count + 1,
            RandomSeed = randomSeed,
            ConditionId = (tactileDefinition.TactileConditionId - 1) * 2 + startIndex,
            TactileConditionId = tactileDefinition.TactileConditionId,
            PairOrder = pairOrder,
            Method = tactileDefinition.Method,
            StimulusWidthMm = tactileDefinition.StimulusWidthMm,
            ThetaMaxDeg = tactileDefinition.ThetaMaxDeg,
            ThetaMaxRad = tactileDefinition.ThetaMaxRad,
            StartType = startType
        });
    }

    private static Experiment1StartType StartTypeForOccurrence(PairOrder pairOrder, bool isFirstOccurrence)
    {
        if (pairOrder == PairOrder.LowFirst)
        {
            return isFirstOccurrence ? Experiment1StartType.LowStart : Experiment1StartType.HighStart;
        }

        return isFirstOccurrence ? Experiment1StartType.HighStart : Experiment1StartType.LowStart;
    }

    private static TactileDefinition[] CreateTactileDefinitions()
    {
        var definitions = new List<TactileDefinition>(TactileConditionCount);
        var tactileConditionId = 1;

        foreach (var method in Methods)
        {
            foreach (var widthMm in StimulusWidthsMm)
            {
                foreach (var thetaDeg in ThetaMaxDeg)
                {
                    definitions.Add(new TactileDefinition
                    {
                        TactileConditionId = tactileConditionId,
                        Method = method,
                        StimulusWidthMm = widthMm,
                        ThetaMaxDeg = thetaDeg,
                        ThetaMaxRad = thetaDeg * Mathf.Deg2Rad
                    });

                    tactileConditionId++;
                }
            }
        }

        return definitions.ToArray();
    }

    private static PairOrder[,] CreateBalancedPairOrderMatrix()
    {
        var random = new System.Random(BaseSeed + 7001);
        var participantOrder = Enumerable.Range(0, ParticipantCount).ToArray();
        Shuffle(participantOrder, random);

        var participantRank = new int[ParticipantCount];
        for (var rank = 0; rank < participantOrder.Length; rank++)
        {
            participantRank[participantOrder[rank]] = rank;
        }

        var matrix = new PairOrder[ParticipantCount, TactileConditionCount];

        for (var participantIndex = 0; participantIndex < ParticipantCount; participantIndex++)
        {
            for (var tactileIndex = 0; tactileIndex < TactileConditionCount; tactileIndex++)
            {
                var lowFirst = (participantRank[participantIndex] + tactileIndex) % 2 == 0;
                matrix[participantIndex, tactileIndex] = lowFirst ? PairOrder.LowFirst : PairOrder.HighFirst;
            }
        }

        return matrix;
    }

    private static Experiment1Method[] CreateBalancedFirstMethodTargets()
    {
        var random = new System.Random(BaseSeed + 9001);
        var participantOrder = Enumerable.Range(0, ParticipantCount).ToArray();
        Shuffle(participantOrder, random);

        var targets = new Experiment1Method[ParticipantCount];
        for (var i = 0; i < participantOrder.Length; i++)
        {
            targets[participantOrder[i]] = i < ParticipantCount / 2
                ? Experiment1Method.Position
                : Experiment1Method.Strength;
        }

        return targets;
    }

    private static int[] CreateShuffledTactileOrder(System.Random random)
    {
        var order = Enumerable.Range(1, TactileConditionCount).ToArray();
        Shuffle(order, random);
        return order;
    }

    private static int[] CreateDistanceConstrainedSecondHalfOrder(int[] firstHalfOrder, System.Random random)
    {
        var firstPositionByTactileId = new int[TactileConditionCount + 1];
        for (var i = 0; i < firstHalfOrder.Length; i++)
        {
            firstPositionByTactileId[firstHalfOrder[i]] = i;
        }

        var remaining = new List<int>(firstHalfOrder);
        var secondHalfOrder = new int[TactileConditionCount];

        for (var secondIndex = 0; secondIndex < secondHalfOrder.Length; secondIndex++)
        {
            var eligibleRemainingIndexes = new List<int>();

            for (var i = 0; i < remaining.Count; i++)
            {
                var tactileId = remaining[i];
                var distance = TactileConditionCount + secondIndex - firstPositionByTactileId[tactileId];
                if (distance >= LowHighMinimumDistance)
                {
                    eligibleRemainingIndexes.Add(i);
                }
            }

            if (eligibleRemainingIndexes.Count == 0)
            {
                return null;
            }

            var chosenRemainingIndex = eligibleRemainingIndexes[random.Next(eligibleRemainingIndexes.Count)];
            secondHalfOrder[secondIndex] = remaining[chosenRemainingIndex];
            remaining.RemoveAt(chosenRemainingIndex);
        }

        return secondHalfOrder;
    }

    private static bool ParticipantDistanceConstraintPasses(List<TrialRow> rows)
    {
        var lowPositions = new int[TactileConditionCount + 1];
        var highPositions = new int[TactileConditionCount + 1];

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.StartType == Experiment1StartType.LowStart)
            {
                lowPositions[row.TactileConditionId] = row.TrialIndex;
            }
            else
            {
                highPositions[row.TactileConditionId] = row.TrialIndex;
            }
        }

        for (var tactileId = 1; tactileId <= TactileConditionCount; tactileId++)
        {
            if (lowPositions[tactileId] == 0 || highPositions[tactileId] == 0)
            {
                return false;
            }

            if (Math.Abs(lowPositions[tactileId] - highPositions[tactileId]) < LowHighMinimumDistance)
            {
                return false;
            }
        }

        return true;
    }

    private static ScoreSummary ScoreParticipant(List<TrialRow> rows, Experiment1Method firstMethodTarget)
    {
        var summary = new ScoreSummary
        {
            MaxRunMethod = MaxRun(rows, row => row.Method.ToString()),
            MaxRunW = MaxRun(rows, row => row.StimulusWidthMm.ToString(CultureInfo.InvariantCulture)),
            MaxRunTheta = MaxRun(rows, row => row.ThetaMaxDeg.ToString("0.0", CultureInfo.InvariantCulture)),
            MaxRunStart = MaxRun(rows, row => row.StartType.ToString()),
            EarlyWCounts = CountEarlyW(rows),
            EarlyThetaCounts = CountEarlyTheta(rows),
            FirstMethodPenalty = rows[0].Method == firstMethodTarget ? 0 : 5000
        };

        summary.RunPenalty =
            RunPenalty(summary.MaxRunMethod) +
            RunPenalty(summary.MaxRunW) +
            RunPenalty(summary.MaxRunTheta) +
            RunPenalty(summary.MaxRunStart);

        summary.EarlyWPenalty = EarlyWPenalty(summary.EarlyWCounts);
        summary.EarlyThetaPenalty = EarlyThetaPenalty(summary.EarlyThetaCounts);
        summary.TotalScore =
            summary.RunPenalty +
            summary.EarlyWPenalty +
            summary.EarlyThetaPenalty +
            summary.FirstMethodPenalty;

        return summary;
    }

    private static int RunPenalty(int maxRun)
    {
        if (maxRun <= 4)
        {
            return maxRun;
        }

        var excess = maxRun - 4;
        return maxRun + excess * excess * 100;
    }

    private static int EarlyWPenalty(Dictionary<int, int> counts)
    {
        var penalty = 0;
        foreach (var widthMm in StimulusWidthsMm)
        {
            var count = counts[widthMm];
            if (count < 2)
            {
                penalty += (2 - count) * 200;
            }

            penalty += Math.Abs(count - 4) * 5;
        }

        return penalty;
    }

    private static int EarlyThetaPenalty(Dictionary<string, int> counts)
    {
        var penalty = 0;
        foreach (var thetaDeg in ThetaMaxDeg)
        {
            var key = ThetaKey(thetaDeg);
            var count = counts[key];
            if (count < 1)
            {
                penalty += (1 - count) * 200;
            }

            penalty += Math.Abs(count - 3) * 5;
        }

        return penalty;
    }

    private static ValidationData Validate(List<TrialRow> rows, Experiment1Method[] firstMethodTargets)
    {
        var validation = new ValidationData();
        validation.HardChecks.Add("Each participant has 48 trials", true);
        validation.HardChecks.Add("Each participant has all 48 conditionIds exactly once", true);
        validation.HardChecks.Add("Each participant has all 24 tactileConditionIds exactly twice", true);
        validation.HardChecks.Add("Each tactileConditionId has one LowStart and one HighStart per participant", true);
        validation.HardChecks.Add("Method counts per participant are 24 / 24", true);
        validation.HardChecks.Add("Start counts per participant are 24 / 24", true);
        validation.HardChecks.Add("W counts per participant are 16 / 16 / 16", true);
        validation.HardChecks.Add("Theta counts per participant are 12 / 12 / 12 / 12", true);
        validation.HardChecks.Add("Low/High distance >= 8 for each tactileConditionId", true);
        validation.HardChecks.Add("LowFirst / HighFirst is 10 / 10 for each tactileConditionId across 20 participants", true);

        validation.ConditionFirstHalfCounts = new int[ConditionCount + 1];
        validation.ConditionSecondHalfCounts = new int[ConditionCount + 1];
        validation.TactileLowFirstCounts = new int[TactileConditionCount + 1];
        validation.TactileHighFirstCounts = new int[TactileConditionCount + 1];

        for (var participantIndex = 0; participantIndex < ParticipantCount; participantIndex++)
        {
            var participantId = ParticipantId(participantIndex);
            var participantRows = rows
                .Where(row => row.ParticipantId == participantId)
                .OrderBy(row => row.TrialIndex)
                .ToList();

            ValidateParticipant(participantIndex, participantRows, firstMethodTargets[participantIndex], validation);
        }

        foreach (var row in rows)
        {
            if (row.TrialIndex <= TrialsPerParticipant / 2)
            {
                validation.ConditionFirstHalfCounts[row.ConditionId]++;
            }
            else
            {
                validation.ConditionSecondHalfCounts[row.ConditionId]++;
            }
        }

        for (var tactileId = 1; tactileId <= TactileConditionCount; tactileId++)
        {
            if (validation.TactileLowFirstCounts[tactileId] != ParticipantCount / 2 ||
                validation.TactileHighFirstCounts[tactileId] != ParticipantCount / 2)
            {
                validation.HardChecks["LowFirst / HighFirst is 10 / 10 for each tactileConditionId across 20 participants"] = false;
            }
        }

        validation.FirstTrialPositionCount = validation.ParticipantSummaries.Count(summary => summary.FirstTrialMethod == Experiment1Method.Position);
        validation.FirstTrialStrengthCount = validation.ParticipantSummaries.Count(summary => summary.FirstTrialMethod == Experiment1Method.Strength);

        BuildWarnings(validation);
        return validation;
    }

    private static void ValidateParticipant(
        int participantIndex,
        List<TrialRow> rows,
        Experiment1Method firstMethodTarget,
        ValidationData validation)
    {
        var conditionCounts = new int[ConditionCount + 1];
        var tactileCounts = new int[TactileConditionCount + 1];
        var tactileLowCounts = new int[TactileConditionCount + 1];
        var tactileHighCounts = new int[TactileConditionCount + 1];
        var lowPositions = new int[TactileConditionCount + 1];
        var highPositions = new int[TactileConditionCount + 1];
        var methodPositionCount = 0;
        var methodStrengthCount = 0;
        var lowStartCount = 0;
        var highStartCount = 0;
        var widthCounts = CreateWidthCountDictionary();
        var thetaCounts = CreateThetaCountDictionary();

        if (rows.Count != TrialsPerParticipant)
        {
            validation.HardChecks["Each participant has 48 trials"] = false;
        }

        foreach (var row in rows)
        {
            if (row.ConditionId >= 1 && row.ConditionId <= ConditionCount)
            {
                conditionCounts[row.ConditionId]++;
            }

            if (row.TactileConditionId >= 1 && row.TactileConditionId <= TactileConditionCount)
            {
                tactileCounts[row.TactileConditionId]++;
            }

            if (row.Method == Experiment1Method.Position)
            {
                methodPositionCount++;
            }
            else
            {
                methodStrengthCount++;
            }

            if (row.StartType == Experiment1StartType.LowStart)
            {
                lowStartCount++;
                tactileLowCounts[row.TactileConditionId]++;
                lowPositions[row.TactileConditionId] = row.TrialIndex;
            }
            else
            {
                highStartCount++;
                tactileHighCounts[row.TactileConditionId]++;
                highPositions[row.TactileConditionId] = row.TrialIndex;
            }

            widthCounts[row.StimulusWidthMm]++;
            thetaCounts[ThetaKey(row.ThetaMaxDeg)]++;
        }

        for (var conditionId = 1; conditionId <= ConditionCount; conditionId++)
        {
            if (conditionCounts[conditionId] != 1)
            {
                validation.HardChecks["Each participant has all 48 conditionIds exactly once"] = false;
            }
        }

        var minLowHighDistance = int.MaxValue;
        for (var tactileId = 1; tactileId <= TactileConditionCount; tactileId++)
        {
            if (tactileCounts[tactileId] != 2)
            {
                validation.HardChecks["Each participant has all 24 tactileConditionIds exactly twice"] = false;
            }

            if (tactileLowCounts[tactileId] != 1 || tactileHighCounts[tactileId] != 1)
            {
                validation.HardChecks["Each tactileConditionId has one LowStart and one HighStart per participant"] = false;
            }

            var distance = Math.Abs(lowPositions[tactileId] - highPositions[tactileId]);
            minLowHighDistance = Math.Min(minLowHighDistance, distance);
            if (lowPositions[tactileId] == 0 || highPositions[tactileId] == 0 || distance < LowHighMinimumDistance)
            {
                validation.HardChecks["Low/High distance >= 8 for each tactileConditionId"] = false;
            }

            if (lowPositions[tactileId] < highPositions[tactileId])
            {
                validation.TactileLowFirstCounts[tactileId]++;
            }
            else
            {
                validation.TactileHighFirstCounts[tactileId]++;
            }
        }

        if (methodPositionCount != 24 || methodStrengthCount != 24)
        {
            validation.HardChecks["Method counts per participant are 24 / 24"] = false;
        }

        if (lowStartCount != 24 || highStartCount != 24)
        {
            validation.HardChecks["Start counts per participant are 24 / 24"] = false;
        }

        foreach (var widthMm in StimulusWidthsMm)
        {
            if (widthCounts[widthMm] != 16)
            {
                validation.HardChecks["W counts per participant are 16 / 16 / 16"] = false;
            }
        }

        foreach (var thetaDeg in ThetaMaxDeg)
        {
            if (thetaCounts[ThetaKey(thetaDeg)] != 12)
            {
                validation.HardChecks["Theta counts per participant are 12 / 12 / 12 / 12"] = false;
            }
        }

        var score = ScoreParticipant(rows, firstMethodTarget);
        validation.ParticipantSummaries.Add(new ParticipantSummary
        {
            ParticipantId = ParticipantId(participantIndex),
            RandomSeed = BaseSeed + participantIndex + 1,
            MaxRunMethod = score.MaxRunMethod,
            MaxRunW = score.MaxRunW,
            MaxRunTheta = score.MaxRunTheta,
            MaxRunStart = score.MaxRunStart,
            MinLowHighDistance = minLowHighDistance,
            FirstTrialMethod = rows[0].Method,
            EarlyWCounts = score.EarlyWCounts,
            EarlyThetaCounts = score.EarlyThetaCounts,
            Score = score.TotalScore
        });
    }

    private static void BuildWarnings(ValidationData validation)
    {
        foreach (var summary in validation.ParticipantSummaries)
        {
            if (summary.MaxRunMethod > 4)
            {
                validation.Warnings.Add($"{summary.ParticipantId} has maxRunMethod = {summary.MaxRunMethod}");
            }

            if (summary.MaxRunW > 4)
            {
                validation.Warnings.Add($"{summary.ParticipantId} has maxRunW = {summary.MaxRunW}");
            }

            if (summary.MaxRunTheta > 4)
            {
                validation.Warnings.Add($"{summary.ParticipantId} has maxRunTheta = {summary.MaxRunTheta}");
            }

            if (summary.MaxRunStart > 4)
            {
                validation.Warnings.Add($"{summary.ParticipantId} has maxRunStart = {summary.MaxRunStart}");
            }

            foreach (var widthMm in StimulusWidthsMm)
            {
                if (summary.EarlyWCounts[widthMm] < 2)
                {
                    validation.Warnings.Add($"{summary.ParticipantId} has early W={widthMm} count = {summary.EarlyWCounts[widthMm]}");
                }
            }

            foreach (var thetaDeg in ThetaMaxDeg)
            {
                var key = ThetaKey(thetaDeg);
                if (summary.EarlyThetaCounts[key] < 1)
                {
                    validation.Warnings.Add($"{summary.ParticipantId} has early theta={key} count = {summary.EarlyThetaCounts[key]}");
                }
            }
        }

        if (validation.FirstTrialPositionCount != ParticipantCount / 2 ||
            validation.FirstTrialStrengthCount != ParticipantCount / 2)
        {
            validation.Warnings.Add(
                $"First trial method balance is Position={validation.FirstTrialPositionCount}, Strength={validation.FirstTrialStrengthCount}");
        }

        for (var conditionId = 1; conditionId <= ConditionCount; conditionId++)
        {
            if (validation.ConditionFirstHalfCounts[conditionId] != ParticipantCount / 2 ||
                validation.ConditionSecondHalfCounts[conditionId] != ParticipantCount / 2)
            {
                validation.Warnings.Add(
                    $"conditionId={conditionId} half balance is firstHalf={validation.ConditionFirstHalfCounts[conditionId]}, " +
                    $"secondHalf={validation.ConditionSecondHalfCounts[conditionId]}");
            }
        }
    }

    private static string BuildCsv(List<TrialRow> rows)
    {
        var builder = new StringBuilder();
        builder.AppendLine("participantId,trialIndex,randomSeed,conditionId,tactileConditionId,pairOrder,method,stimulusWidthMm,thetaMaxDeg,thetaMaxRad,startType");

        foreach (var row in rows.OrderBy(row => row.ParticipantId).ThenBy(row => row.TrialIndex))
        {
            builder.Append(row.ParticipantId).Append(',');
            builder.Append(row.TrialIndex.ToString(CultureInfo.InvariantCulture)).Append(',');
            builder.Append(row.RandomSeed.ToString(CultureInfo.InvariantCulture)).Append(',');
            builder.Append(row.ConditionId.ToString(CultureInfo.InvariantCulture)).Append(',');
            builder.Append(row.TactileConditionId.ToString(CultureInfo.InvariantCulture)).Append(',');
            builder.Append(row.PairOrder).Append(',');
            builder.Append(row.Method).Append(',');
            builder.Append(row.StimulusWidthMm.ToString(CultureInfo.InvariantCulture)).Append(',');
            builder.Append(row.ThetaMaxDeg.ToString("0.0", CultureInfo.InvariantCulture)).Append(',');
            builder.Append(row.ThetaMaxRad.ToString("0.#######", CultureInfo.InvariantCulture)).Append(',');
            builder.Append(row.StartType);
            builder.AppendLine();
        }

        return builder.ToString();
    }

    private static string BuildValidationReport(List<TrialRow> rows, ValidationData validation, TimeSpan elapsed)
    {
        var builder = new StringBuilder();

        builder.AppendLine("# Experiment1 Randomization Validation Report");
        builder.AppendLine();
        builder.AppendLine("## Summary");
        builder.AppendLine();
        builder.AppendLine($"Generated at: {DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture)}");
        builder.AppendLine($"Total participants: {ParticipantCount}");
        builder.AppendLine($"Trials per participant: {TrialsPerParticipant}");
        builder.AppendLine($"Total rows: {rows.Count}");
        builder.AppendLine($"Base seed: {BaseSeed}");
        builder.AppendLine($"Candidate count per participant: {CandidateCountPerParticipant}");
        builder.AppendLine($"Minimum Low/High distance: {LowHighMinimumDistance}");
        builder.AppendLine($"Elapsed seconds: {elapsed.TotalSeconds.ToString("0.00", CultureInfo.InvariantCulture)}");
        builder.AppendLine($"Output CSV path: {OutputDirectoryAssetPath}/{CsvFileName}");
        builder.AppendLine($"Output validation report path: {OutputDirectoryAssetPath}/{ValidationReportFileName}");
        builder.AppendLine();
        builder.AppendLine("Scoring: lower is better. The score includes max-run penalties, early W/theta balance penalties, and a first-trial-method target penalty. Half-balance is enforced by design because one start from each tactile condition is placed in trials 1-24 and the other in trials 25-48.");
        builder.AppendLine();

        builder.AppendLine("## Hard Constraint Check");
        builder.AppendLine();
        builder.AppendLine("| Check | Result |");
        builder.AppendLine("|---|---:|");
        foreach (var check in validation.HardChecks)
        {
            builder.AppendLine($"| {check.Key} | {(check.Value ? "Pass" : "Fail")} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Participant-Level Summary");
        builder.AppendLine();
        builder.AppendLine("| participantId | randomSeed | maxRunMethod | maxRunW | maxRunTheta | maxRunStart | minLowHighDistance | firstTrialMethod | earlyWCounts | earlyThetaCounts | score |");
        builder.AppendLine("|---|---:|---:|---:|---:|---:|---:|---|---|---|---:|");
        foreach (var summary in validation.ParticipantSummaries)
        {
            builder.AppendLine(
                $"| {summary.ParticipantId} | {summary.RandomSeed} | {summary.MaxRunMethod} | {summary.MaxRunW} | " +
                $"{summary.MaxRunTheta} | {summary.MaxRunStart} | {summary.MinLowHighDistance} | {summary.FirstTrialMethod} | " +
                $"{FormatEarlyWCounts(summary.EarlyWCounts)} | {FormatEarlyThetaCounts(summary.EarlyThetaCounts)} | {summary.Score} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Across-Participant Summary");
        builder.AppendLine();
        builder.AppendLine("### First Trial Method Counts");
        builder.AppendLine();
        builder.AppendLine($"Position: {validation.FirstTrialPositionCount}");
        builder.AppendLine($"Strength: {validation.FirstTrialStrengthCount}");
        builder.AppendLine();
        builder.AppendLine("### Condition Half Counts");
        builder.AppendLine();
        builder.AppendLine("| conditionId | firstHalfCount | secondHalfCount |");
        builder.AppendLine("|---:|---:|---:|");
        for (var conditionId = 1; conditionId <= ConditionCount; conditionId++)
        {
            builder.AppendLine(
                $"| {conditionId} | {validation.ConditionFirstHalfCounts[conditionId]} | {validation.ConditionSecondHalfCounts[conditionId]} |");
        }

        builder.AppendLine();
        builder.AppendLine("### Tactile Pair-Order Counts");
        builder.AppendLine();
        builder.AppendLine("| tactileConditionId | LowFirst count | HighFirst count |");
        builder.AppendLine("|---:|---:|---:|");
        for (var tactileId = 1; tactileId <= TactileConditionCount; tactileId++)
        {
            builder.AppendLine(
                $"| {tactileId} | {validation.TactileLowFirstCounts[tactileId]} | {validation.TactileHighFirstCounts[tactileId]} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Warnings");
        builder.AppendLine();
        if (validation.Warnings.Count == 0)
        {
            builder.AppendLine("None.");
        }
        else
        {
            foreach (var warning in validation.Warnings)
            {
                builder.AppendLine($"- Warning: {warning}");
            }
        }

        return builder.ToString();
    }

    private static int MaxRun<T>(List<TrialRow> rows, Func<TrialRow, T> selector)
    {
        var maxRun = 0;
        var currentRun = 0;
        var hasPrevious = false;
        T previous = default(T);
        var comparer = EqualityComparer<T>.Default;

        foreach (var row in rows)
        {
            var current = selector(row);
            if (hasPrevious && comparer.Equals(previous, current))
            {
                currentRun++;
            }
            else
            {
                currentRun = 1;
                previous = current;
                hasPrevious = true;
            }

            maxRun = Math.Max(maxRun, currentRun);
        }

        return maxRun;
    }

    private static Dictionary<int, int> CountEarlyW(List<TrialRow> rows)
    {
        var counts = CreateWidthCountDictionary();
        for (var i = 0; i < Math.Min(EarlyTrialCount, rows.Count); i++)
        {
            counts[rows[i].StimulusWidthMm]++;
        }

        return counts;
    }

    private static Dictionary<string, int> CountEarlyTheta(List<TrialRow> rows)
    {
        var counts = CreateThetaCountDictionary();
        for (var i = 0; i < Math.Min(EarlyTrialCount, rows.Count); i++)
        {
            counts[ThetaKey(rows[i].ThetaMaxDeg)]++;
        }

        return counts;
    }

    private static Dictionary<int, int> CreateWidthCountDictionary()
    {
        var counts = new Dictionary<int, int>();
        foreach (var widthMm in StimulusWidthsMm)
        {
            counts[widthMm] = 0;
        }

        return counts;
    }

    private static Dictionary<string, int> CreateThetaCountDictionary()
    {
        var counts = new Dictionary<string, int>();
        foreach (var thetaDeg in ThetaMaxDeg)
        {
            counts[ThetaKey(thetaDeg)] = 0;
        }

        return counts;
    }

    private static string FormatEarlyWCounts(Dictionary<int, int> counts)
    {
        return string.Join(
            "; ",
            StimulusWidthsMm.Select(widthMm => $"{widthMm}:{counts[widthMm]}").ToArray());
    }

    private static string FormatEarlyThetaCounts(Dictionary<string, int> counts)
    {
        return string.Join(
            "; ",
            ThetaMaxDeg.Select(thetaDeg =>
            {
                var key = ThetaKey(thetaDeg);
                return $"{key}:{counts[key]}";
            }).ToArray());
    }

    private static string ThetaKey(float thetaDeg)
    {
        return thetaDeg.ToString("0.0", CultureInfo.InvariantCulture);
    }

    private static string ParticipantId(int participantIndex)
    {
        return "P" + (participantIndex + 1).ToString("000", CultureInfo.InvariantCulture);
    }

    private static string GetOutputDirectoryAbsolutePath()
    {
        return Path.Combine(Application.dataPath, "StreamingAssets", "Experiment1");
    }

    private static void Shuffle<T>(IList<T> list, System.Random random)
    {
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            var temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }

    private sealed class TactileDefinition
    {
        public int TactileConditionId;
        public Experiment1Method Method;
        public int StimulusWidthMm;
        public float ThetaMaxDeg;
        public float ThetaMaxRad;
    }

    private sealed class TrialRow
    {
        public string ParticipantId;
        public int TrialIndex;
        public int RandomSeed;
        public int ConditionId;
        public int TactileConditionId;
        public PairOrder PairOrder;
        public Experiment1Method Method;
        public int StimulusWidthMm;
        public float ThetaMaxDeg;
        public float ThetaMaxRad;
        public Experiment1StartType StartType;
    }

    private sealed class ScoreSummary
    {
        public int MaxRunMethod;
        public int MaxRunW;
        public int MaxRunTheta;
        public int MaxRunStart;
        public Dictionary<int, int> EarlyWCounts;
        public Dictionary<string, int> EarlyThetaCounts;
        public int RunPenalty;
        public int EarlyWPenalty;
        public int EarlyThetaPenalty;
        public int FirstMethodPenalty;
        public int TotalScore;
    }

    private sealed class ParticipantSummary
    {
        public string ParticipantId;
        public int RandomSeed;
        public int MaxRunMethod;
        public int MaxRunW;
        public int MaxRunTheta;
        public int MaxRunStart;
        public int MinLowHighDistance;
        public Experiment1Method FirstTrialMethod;
        public Dictionary<int, int> EarlyWCounts;
        public Dictionary<string, int> EarlyThetaCounts;
        public int Score;
    }

    private sealed class ValidationData
    {
        public readonly Dictionary<string, bool> HardChecks = new Dictionary<string, bool>();
        public readonly List<ParticipantSummary> ParticipantSummaries = new List<ParticipantSummary>();
        public readonly List<string> Warnings = new List<string>();
        public int[] ConditionFirstHalfCounts;
        public int[] ConditionSecondHalfCounts;
        public int[] TactileLowFirstCounts;
        public int[] TactileHighFirstCounts;
        public int FirstTrialPositionCount;
        public int FirstTrialStrengthCount;

        public bool AllHardChecksPassed
        {
            get { return HardChecks.Values.All(value => value); }
        }

        public string HardFailureMessage
        {
            get
            {
                var failedChecks = HardChecks
                    .Where(check => !check.Value)
                    .Select(check => check.Key)
                    .ToArray();

                if (failedChecks.Length == 0)
                {
                    return "No hard constraint failures.";
                }

                return "Hard constraint failures: " + string.Join("; ", failedChecks);
            }
        }
    }
}
#endif
