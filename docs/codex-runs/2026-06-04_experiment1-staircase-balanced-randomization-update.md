# Experiment1 Staircase Balanced Randomization Update

## Summary

Replaced `Assets/StreamingAssets/Experiment1_Staircase/randomization_master.csv` with a locally balanced randomization table. No staircase logic, tactile send logic, C/F mapping, CSV schema, Undo, or Abort code was changed.

## Edited files

- `Assets/StreamingAssets/Experiment1_Staircase/randomization_master.csv`
  - Regenerated all P001-P020 participant-stage orders with stricter local balance.

## Generated verification output

- `_outputs/experiment1-staircase-randomization-balance-validation.csv`
  - One row per participant-stage, 100 rows total.
  - Includes max run lengths and first18 / last18 balance counts.

## What was kept

- 3600 data rows: `20 participants * 5 stages * 36 tracks`
- `P001` to `P020`
- seeds `260604001` to `260604020`
- all 36 W/theta/method/startType combinations in every participant-stage
- `HighStart -> xStart=0`
- `LowStart -> xStart=1`
- existing schema and column names
- NoAwait500Hz / LatestOnlySingleSender
- tactile geometry
- staircase update logic
- C/F response mapping
- Undo / Abort logic

## Balance constraints implemented

Each participant-stage is built from six 6-row mini-blocks. Each mini-block has:

- method: 3 Position / 3 Strength
- startType: 3 LowStart / 3 HighStart
- W: 2 each for 10, 30, 50
- theta: 2 each for 30, 60, 90

This guarantees:

- each 12-row block has method 6/6, startType 6/6, W 4/4/4, theta 4/4/4
- first18 and last18 have method 9/9, startType 9/9, W 6/6/6, theta 6/6/6

## Validation results

Independent validation found:

- rows: 3600
- participant-stages: 100
- validation errors: 0
- max run length for method: 3
- max run length for startType: 3
- max run length for W: 3
- max run length for theta: 3

Example first18 checks:

- P001 stage 0: method 9/9, startType 9/9, W 6/6/6, theta 6/6/6
- P001 stage 4: method 9/9, startType 9/9, W 6/6/6, theta 6/6/6
- P020 stage 0: method 9/9, startType 9/9, W 6/6/6, theta 6/6/6
- P020 stage 4: method 9/9, startType 9/9, W 6/6/6, theta 6/6/6

## Manual verification steps in Unity

1. Open `Experiment1_OneCurveCurvature_Staircase.unity`.
2. Keep `useRandomizationMaster=true`.
3. Start with P001 and confirm the first stage order follows the regenerated `randomization_master.csv`.
4. Confirm `currentStage` and `stageOrderIndex` still log correctly.
5. Confirm C/F response mapping still works:
   - Keypad7 / C -> IncreaseX
   - Keypad4 / F -> DecreaseX
6. Confirm a new run CSV still has Trial rows matching `randomization_master.csv`.

## Send-call-rate estimate

Not relevant to this change. The randomization table changed only stimulus ordering; the send candidate rate remains unchanged at `5 Hz * 100 = 500 focus candidates/sec`.

## Remaining uncertainty

- Unity Play mode was not rerun because no C# or scene logic changed in this update.
- The existing run CSV from before this update will still reflect the old randomization order; new runs should be checked against the regenerated master CSV.
