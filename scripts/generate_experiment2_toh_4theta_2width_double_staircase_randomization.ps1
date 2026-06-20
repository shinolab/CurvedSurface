$ErrorActionPreference = "Stop"

$ProjectRoot = Split-Path -Parent $PSScriptRoot
$OutputDir = Join-Path $ProjectRoot "Assets/StreamingAssets/Experiment2_ToH_4Theta_2Width_DoubleStaircase"
$CsvPath = Join-Path $OutputDir "randomization_master_experiment2_4theta_2width_double_staircase.csv"
$ReportPath = Join-Path $OutputDir "randomization_validation_report_experiment2_4theta_2width_double_staircase.md"

$WidthsMm = @(10, 30)
$ThetasDeg = @(25, 45, 65, 85)
$StimulusDistanceMinMm = 0.0
$StimulusDistanceMaxMm = 48.0
$LowStartMm = 0.0
$HighStartMm = 24.0
$StepScheduleType = "Distance_2_1_0p5_TargetR6"
$RandomSeed = 260611
$ParticipantCount = 20
$SequenceAssignmentsOneBased = @(5, 2, 2, 1, 7, 6, 7, 5, 3, 4, 3, 7, 6, 8, 4, 5, 1, 4, 2, 8)
$FixedParticipantSequences = @{
    3 = 2 # P003 has already been run. Keep sequence 2 unchanged.
}

function Shuffle-Array([object[]]$Items, [System.Random]$Random) {
    $copy = @($Items)
    for ($i = $copy.Count - 1; $i -gt 0; $i--) {
        $j = $Random.Next($i + 1)
        $tmp = $copy[$i]
        $copy[$i] = $copy[$j]
        $copy[$j] = $tmp
    }
    return $copy
}

function New-WilliamsSequence([int]$Count) {
    if ($Count % 2 -ne 0) {
        throw "Williams sequence requires an even condition count."
    }

    $row = New-Object System.Collections.Generic.List[int]
    $row.Add(0)
    for ($i = 1; $i -lt $Count; $i++) {
        if ($i % 2 -eq 1) {
            $row.Add([int](($i + 1) / 2))
        } else {
            $row.Add([int]($Count - ($i / 2)))
        }
    }
    return $row.ToArray()
}

function Condition-Id([int]$WidthMm, [int]$ThetaDeg) {
    return "W${WidthMm}_T${ThetaDeg}"
}

function Condition-Seed([int]$ParticipantNumber, [int]$OrderIndex, [int]$WidthMm, [int]$ThetaDeg) {
    return 830000 + ($ParticipantNumber * 1000) + ($OrderIndex * 100) + ($WidthMm * 10) + $ThetaDeg
}

New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

$conditions = New-Object System.Collections.Generic.List[object]
foreach ($width in $WidthsMm) {
    foreach ($theta in $ThetasDeg) {
        $conditions.Add([pscustomobject]@{
            width = [int]$width
            theta = [int]$theta
            conditionId = Condition-Id $width $theta
        })
    }
}

$random = [System.Random]::new($RandomSeed)
$labelOrder = Shuffle-Array $conditions.ToArray() $random
$firstSequence = New-WilliamsSequence $labelOrder.Count
$baseSequences = New-Object System.Collections.Generic.List[object]
for ($sequenceIndex = 0; $sequenceIndex -lt $labelOrder.Count; $sequenceIndex++) {
    $sequence = New-Object System.Collections.Generic.List[object]
    foreach ($index in $firstSequence) {
        $conditionIndex = ($index + $sequenceIndex) % $labelOrder.Count
        $sequence.Add($labelOrder[$conditionIndex])
    }
    $baseSequences.Add($sequence.ToArray())
}

if ($SequenceAssignmentsOneBased.Count -ne $ParticipantCount) {
    throw "SequenceAssignmentsOneBased must contain exactly $ParticipantCount entries."
}

foreach ($fixedParticipant in $FixedParticipantSequences.Keys) {
    $expectedSequence = [int]$FixedParticipantSequences[$fixedParticipant]
    $actualSequence = [int]$SequenceAssignmentsOneBased[$fixedParticipant - 1]
    if ($actualSequence -ne $expectedSequence) {
        throw ("P{0:000} must keep sequence {1}, but assignment is {2}." -f $fixedParticipant, $expectedSequence, $actualSequence)
    }
}

$rows = New-Object System.Collections.Generic.List[object]
for ($participantNumber = 1; $participantNumber -le $ParticipantCount; $participantNumber++) {
    $participantId = "P{0:000}" -f $participantNumber
    $sequenceIndexOneBased = [int]$SequenceAssignmentsOneBased[$participantNumber - 1]
    $sequence = $baseSequences[$sequenceIndexOneBased - 1]
    for ($orderIndex = 1; $orderIndex -le $sequence.Count; $orderIndex++) {
        $condition = $sequence[$orderIndex - 1]
        $thetaRad = [Math]::PI * [double]$condition.theta / 180.0
        $rows.Add([pscustomobject]@{
            participantNumber = $participantNumber
            participantId = $participantId
            conditionOrderIndex = $orderIndex
            conditionId = $condition.conditionId
            thetaMaxDeg = $condition.theta
            thetaMaxRad = "{0:F9}" -f $thetaRad
            conditionSeed = Condition-Seed $participantNumber $orderIndex $condition.width $condition.theta
            stimulusWidthMm = "{0:F1}" -f [double]$condition.width
            dMinMm = "{0:F1}" -f $StimulusDistanceMinMm
            dMaxMm = "{0:F1}" -f $StimulusDistanceMaxMm
            lowStartMm = "{0:F1}" -f $LowStartMm
            highStartMm = "{0:F1}" -f $HighStartMm
            stepScheduleType = $StepScheduleType
            sequenceIndex = $sequenceIndexOneBased
        })
    }
}

$header = @(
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
    "sequenceIndex"
)

$csvLines = New-Object System.Collections.Generic.List[string]
$csvLines.Add(($header -join ","))
foreach ($row in $rows) {
    $cells = foreach ($name in $header) {
        [string]$row.$name
    }
    $csvLines.Add(($cells -join ","))
}
[IO.File]::WriteAllLines($CsvPath, $csvLines, [Text.UTF8Encoding]::new($false))

$errors = New-Object System.Collections.Generic.List[string]
$conditionIds = @($conditions | ForEach-Object { $_.conditionId })
$byParticipant = $rows | Group-Object participantNumber
if ($byParticipant.Count -ne $ParticipantCount) {
    $errors.Add("Expected $ParticipantCount participants, found $($byParticipant.Count).")
}

foreach ($participantGroup in $byParticipant) {
    $participantRows = @($participantGroup.Group | Sort-Object conditionOrderIndex)
    if ($participantRows.Count -ne 8) {
        $errors.Add("P{0:000}: expected 8 rows, found {1}." -f [int]$participantGroup.Name, $participantRows.Count)
        continue
    }
    $seen = @($participantRows | ForEach-Object { $_.conditionId } | Sort-Object)
    $expected = @($conditionIds | Sort-Object)
    if (($seen -join ";") -ne ($expected -join ";")) {
        $errors.Add("P{0:000}: condition set mismatch." -f [int]$participantGroup.Name)
    }
    for ($i = 0; $i -lt $participantRows.Count; $i++) {
        if ([int]$participantRows[$i].conditionOrderIndex -ne ($i + 1)) {
            $errors.Add("P{0:000}: conditionOrderIndex mismatch." -f [int]$participantGroup.Name)
        }
    }
}

$positionCounts = @{}
$adjacencyCounts = @{}
$sequenceCounts = @{}
foreach ($row in $rows) {
    $positionKey = "$($row.conditionOrderIndex)|$($row.conditionId)"
    if (!$positionCounts.ContainsKey($positionKey)) { $positionCounts[$positionKey] = 0 }
    $positionCounts[$positionKey]++

    $sequenceKey = [int]$row.sequenceIndex
    if (!$sequenceCounts.ContainsKey($sequenceKey)) { $sequenceCounts[$sequenceKey] = 0 }
    if ([int]$row.conditionOrderIndex -eq 1) { $sequenceCounts[$sequenceKey]++ }
}

foreach ($participantGroup in $byParticipant) {
    $participantRows = @($participantGroup.Group | Sort-Object conditionOrderIndex)
    for ($i = 0; $i -lt $participantRows.Count - 1; $i++) {
        $adjacencyKey = "$($participantRows[$i].conditionId)>$($participantRows[$i + 1].conditionId)"
        if (!$adjacencyCounts.ContainsKey($adjacencyKey)) { $adjacencyCounts[$adjacencyKey] = 0 }
        $adjacencyCounts[$adjacencyKey]++
    }
}

foreach ($orderIndex in 1..8) {
    foreach ($conditionId in $conditionIds) {
        $key = "$orderIndex|$conditionId"
        $count = if ($positionCounts.ContainsKey($key)) { $positionCounts[$key] } else { 0 }
        if ($count -lt 2 -or $count -gt 3) {
            $errors.Add("Position $orderIndex condition $conditionId appears $count times, expected 2 or 3.")
        }
    }
}

foreach ($sequenceIndex in 1..8) {
    $count = if ($sequenceCounts.ContainsKey($sequenceIndex)) { $sequenceCounts[$sequenceIndex] } else { 0 }
    if ($count -lt 2 -or $count -gt 3) {
        $errors.Add("Sequence $sequenceIndex assigned $count times, expected 2 or 3.")
    }
}

foreach ($from in $conditionIds) {
    foreach ($to in $conditionIds) {
        if ($from -eq $to) { continue }
        $key = "$from>$to"
        $count = if ($adjacencyCounts.ContainsKey($key)) { $adjacencyCounts[$key] } else { 0 }
        if ($count -lt 2 -or $count -gt 3) {
            $errors.Add("Adjacency $key appears $count times, expected 2 or 3.")
        }
    }
}

foreach ($orderIndex in 1..8) {
    $rowsAtPosition = @($rows | Where-Object { [int]$_.conditionOrderIndex -eq $orderIndex })
    foreach ($width in $WidthsMm) {
        $count = @($rowsAtPosition | Where-Object { [int][double]$_.stimulusWidthMm -eq [int]$width }).Count
        if ([Math]::Abs($count - 10) -gt 1) {
            $errors.Add("Position $orderIndex width $width appears $count times, expected 9-11.")
        }
    }

    foreach ($theta in $ThetasDeg) {
        $count = @($rowsAtPosition | Where-Object { [int]$_.thetaMaxDeg -eq [int]$theta }).Count
        if ([Math]::Abs($count - 5) -gt 1) {
            $errors.Add("Position $orderIndex theta $theta appears $count times, expected 4-6.")
        }
    }
}

foreach ($fixedParticipant in $FixedParticipantSequences.Keys) {
    $participantRows = @($rows | Where-Object { [int]$_.participantNumber -eq [int]$fixedParticipant } | Sort-Object conditionOrderIndex)
    $actualSequence = [int]$participantRows[0].sequenceIndex
    $expectedSequence = [int]$FixedParticipantSequences[$fixedParticipant]
    if ($actualSequence -ne $expectedSequence) {
        $errors.Add("P{0:000}: expected fixed sequence {1}, found {2}." -f [int]$fixedParticipant, $expectedSequence, $actualSequence)
    }
}

$report = New-Object System.Collections.Generic.List[string]
$report.Add("# Experiment2 ToH 4Theta 2Width Double Staircase Randomization Validation")
$report.Add("")
$report.Add("- Participants: $ParticipantCount (P001-P{0:000})" -f $ParticipantCount)
$report.Add("- Conditions per participant: 8")
$report.Add("- Width values: 10, 30 mm")
$report.Add("- Theta values: 25, 45, 65, 85 deg")
$report.Add("- Stimulus distance range: 0.0-48.0 mm")
$report.Add("- Starts: Low=0.0 mm, High=24.0 mm")
$report.Add("- Step schedule: $StepScheduleType")
$report.Add("- Randomization seed: $RandomSeed")
$report.Add("- Strategy: Williams balanced Latin square with shuffled condition labels and fixed 20-participant sequence assignment")
$report.Add("- Position near-balance: each condition appears 2 or 3 times at each conditionOrderIndex")
$report.Add("- Width position balance target: each width appears 9-11 times at each conditionOrderIndex")
$report.Add("- Theta position balance target: each theta appears 4-6 times at each conditionOrderIndex")
$report.Add("- First-order carryover near-balance: each directed adjacent condition pair appears 2 or 3 times")
$report.Add("- Fixed assignment: P003 keeps sequence 2")
$report.Add("")
$report.Add("## Base sequences")
$report.Add("")
for ($sequenceIndex = 0; $sequenceIndex -lt $baseSequences.Count; $sequenceIndex++) {
    $sequenceText = ($baseSequences[$sequenceIndex] | ForEach-Object { $_.conditionId }) -join ", "
    $report.Add(("- Sequence {0}: {1}" -f ($sequenceIndex + 1), $sequenceText))
}
$report.Add("")
$report.Add("## Participant sequence assignments")
$report.Add("")
for ($participantNumber = 1; $participantNumber -le $ParticipantCount; $participantNumber++) {
    $report.Add(("- P{0:000}: Sequence {1}" -f $participantNumber, [int]$SequenceAssignmentsOneBased[$participantNumber - 1]))
}
$report.Add("")
$report.Add("## Result")
$report.Add("")
if ($errors.Count -eq 0) {
    $report.Add("PASSED")
} else {
    $report.Add("FAILED")
    $report.Add("")
    foreach ($errorMessage in $errors) {
        $report.Add("- $errorMessage")
    }
}
$report.Add("")
[IO.File]::WriteAllLines($ReportPath, $report, [Text.UTF8Encoding]::new($false))

if ($errors.Count -gt 0) {
    throw "Randomization validation failed."
}

Write-Output "Wrote $CsvPath"
Write-Output "Wrote $ReportPath"
