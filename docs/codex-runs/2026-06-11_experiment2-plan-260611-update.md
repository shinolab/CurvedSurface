# Experiment2 Plan 260611 Update

Date: 2026-06-11

## Edited files

- `G:/マイドライブ/Research/conference/ToH2026/Plan/Expt2/Expt2-Plan-260611.md`
- `CurvedSurface/docs/codex-runs/2026-06-11_experiment2-plan-260611-update.md`

## Reason for each change

- Updated the plan document from the older W=10-only, 4-condition description to the current 4 theta x 2 width, 8-condition design.
- Changed the tempo guide specification from 40 mm/s to 30 mm/s.
- Updated progress and break descriptions from `Condition x / 4` and break after Condition 2 to `Condition x / 8` and break after Condition 4.
- Added width-aware condition IDs such as `W10_T25` and `W30_T25`.
- Added the balanced 8-condition randomization plan based on a Williams balanced Latin square.
- Updated the analysis plan from `thresholdMm ~ Theta` to `thresholdMm ~ Width * Theta`.
- Clarified that Practice currently uses W=10 mm only.
- Preserved Undo/Resume analysis identifiers, including `trialRowId`, `undoTargetTrialRowId`, `csvRowIndex`, and `nextTrialRowId`.

## Manual verification steps in Unity

1. Open `CurvedSurface/Assets/Scenes/Experiment2_ToH_4Theta_2Width_DoubleStaircase/Experiment2_ToH_4Theta_2Width_DoubleStaircase.unity`.
2. Confirm the scene uses the 8-condition randomization CSV under `Assets/StreamingAssets/Experiment2_ToH_4Theta_2Width_DoubleStaircase/`.
3. Start a participant and confirm the UI shows `Condition x / 8`.
4. Confirm Break appears after `Condition 4 / 8`.
5. Confirm the debug overlay or CSV shows `stimulusWidthMm` as either 10 or 30 according to `conditionId`.
6. Confirm Trial rows still contain `trialRowId`, and Undo rows contain `undoTargetTrialRowId`.
7. Confirm `tempoGuideSpeedMmPerSec` is logged as 30.

## Send-call-rate estimate

No implementation code was changed in this task. The expected requested/enqueued point sequence remains about 500 points/s while stimulus is active.

## Remaining uncertainty

- This task updated the external planning document only; Unity was not launched.
- The plan now reflects the current implementation and recent decisions, but final participant-facing timing should still be checked with a full pilot run of the 8-condition scene.
