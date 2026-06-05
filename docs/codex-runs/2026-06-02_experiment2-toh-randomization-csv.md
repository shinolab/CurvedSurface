# Experiment2_ToH Randomization CSV

## Summary

Generated fixed track priority orders for Experiment2_ToH adaptive staircase stages.
The CSV defines priority order within each reversal stage; it does not define full adaptive trial flow.

## Output file

- CSV: `Assets\StreamingAssets\Experiment2_ToH\randomization_master.csv`
- Generation script: `scripts/generate_experiment2_toh_randomization.py`

## CSV schema

`participantId,randomSeed,stageIndex,stageOrderIndex,trackOrderId,conditionId,method,thetaMaxDeg,thetaMaxRad,startType,stimulusWidthMm`

## Edited files

- `scripts/generate_experiment2_toh_randomization.py`
- `Assets/StreamingAssets/Experiment2_ToH/randomization_master.csv`
- `Assets/StreamingAssets/Experiment2_ToH.meta`
- `Assets/StreamingAssets/Experiment2_ToH/randomization_master.csv.meta`
- `docs/codex-runs/2026-06-02_experiment2-toh-randomization-csv.md`

## Reason for each change

- Added a Python generator so the CSV can be reproduced without changing Unity runtime code.
- Added the Experiment2_ToH StreamingAssets CSV as the fixed stage-local track priority master.
- Added Unity `.meta` files for the new StreamingAssets folder and CSV asset.
- Added this Codex run report with validation results and follow-up notes.

## Generation method

- Participant seeds are `2001` through `2020`.
- For each participant and stage, the script samples up to `8000` candidate orders.
- Invalid candidates are rejected by hard constraints.
- Valid candidates are scored for method alternation, startType alternation, theta variety, and similarity to the previous stage.
- The lowest-score candidate is kept.

## Constraints

- Each participant-stage contains all 16 tracks exactly once.
- `stageOrderIndex` is 1-16 exactly once per participant-stage.
- `trackOrderId` is 1-16 exactly once per participant-stage.
- Adjacent rows do not share the same `conditionId`.
- `method` never has a run of 4 or more.
- `startType` never has a run of 4 or more.
- All 100 participant-stage orders are unique.

## Validation results

| Check | Result |
|---|---:|
| 1600 data rows | Pass |
| P001-P020 participants | Pass |
| 80 rows per participant | Pass |
| stageIndex 0-4 per participant | Pass |
| 16 rows per participant-stage | Pass |
| stageOrderIndex 1-16 once per participant-stage | Pass |
| trackOrderId 1-16 once per participant-stage | Pass |
| 8 conditionIds x 2 startTypes per participant-stage | Pass |
| no adjacent same conditionId | Pass |
| no method run of 4 or more | Pass |
| no startType run of 4 or more | Pass |
| orders vary by participant and stage | Pass |

## Row counts

- Data rows: `1600`
- Header rows: `1`
- Total CSV lines: `1601`

## Participant coverage

- Participants: `20`
- Expected: `P001` through `P020`
- Rows per participant: all participants have `80` rows.

## Stage coverage

- Each participant has `stageIndex` 0, 1, 2, 3, and 4.
- Each participant-stage has `16` rows.

## Track coverage

- Each participant-stage has `trackOrderId` 1-16 exactly once.
- Each participant-stage has all `8 conditionIds x 2 startTypes`.
- Unique participant-stage orders: `100` of `100`.

## Consecutive constraint checks

- Max method run observed: `2`.
- Max startType run observed: `3`.
- Adjacent same `conditionId`: none.

## Manual verification steps in Unity

1. Open the Unity project.
2. Confirm `Assets/StreamingAssets/Experiment2_ToH/randomization_master.csv` is visible in the Project window.
3. Open the CSV and confirm the header matches the schema above.
4. Confirm the future Experiment2_ToH loader uses `participantId`, `stageIndex`, and `stageOrderIndex` as a priority table.
5. Confirm no trial-flow, logger, UI, or staircase behavior has changed in this task.

## Send-call-rate estimate

- Not relevant. This change only creates a CSV and generator script; AUTD send timing and call rate are untouched.

## Remaining uncertainty

- Unity-side loader and staircase selection logic are intentionally not implemented in this task.
- The future loader must treat this CSV as a stage-local priority order, not as a complete fixed trial list.
- When a stage loops because tracks have not yet reached the reversal target, remaining tracks should be re-presented using the same CSV order.

## Next step

- Add a Unity loader that reads this CSV by participant and `stageIndex`.
- During runtime, filter candidate tracks by the current stage and choose the lowest `stageOrderIndex` among active candidates.
- Preserve the current adaptive staircase, undo, logging, and UI behavior unless those changes are explicitly requested.
