# Experiment2 P002 Width Check

Date: 2026-06-11

## Request

Check whether the P002 run used W=10 mm or W=30 mm, because the subjective sensation felt like W=10 mm.

## Files inspected

- `CurvedSurface/_outputs/experiment2-toh-4theta-2width-double-staircase/experiment2_toh_4theta_2width_double_staircase_P002_S001_2026-06-11_14-10-28.csv`
- `CurvedSurface/_outputs/experiment2-toh-4theta-2width-double-staircase/experiment2_toh_4theta_2width_double_staircase_P002_S001_2026-06-11_14-10-28.resume.json`
- `CurvedSurface/Assets/StreamingAssets/Experiment2_ToH_4Theta_2Width_DoubleStaircase/randomization_master_experiment2_4theta_2width_double_staircase.csv`
- `CurvedSurface/Assets/Scenes/Experiment2_ToH/Experiment2ToHManager2C2D.cs`
- `CurvedSurface/Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2ToHDoubleStaircaseCondition.cs`

## Edited files

- `CurvedSurface/docs/codex-runs/2026-06-11_experiment2-p002-width-check.md`

## Reason for change

Record the P002 width check and the remaining uncertainty without changing experiment code or scene assets.

## Findings

The P002 run's main experiment Condition 1 is logged as `W30_T45`.

The two completed trial rows in the CSV are:

| csvRowIndex | globalTrialIndex | conditionId | conditionProgressText | stimulusWidthMm | thetaMaxDeg | trackStartType | distanceBeforeResponseMm |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 1 | W30_T45 | Condition 1 / 8 | 30 | 45 | LowStart | 0 |
| 2 | 2 | W30_T45 | Condition 1 / 8 | 30 | 45 | HighStart | 24 |

The P002 randomization order is:

| conditionOrderIndex | conditionId | stimulusWidthMm | thetaMaxDeg |
| --- | --- | --- | --- |
| 1 | W30_T45 | 30.0 | 45 |
| 2 | W10_T65 | 10.0 | 65 |
| 3 | W10_T85 | 10.0 | 85 |
| 4 | W10_T45 | 10.0 | 45 |
| 5 | W30_T25 | 30.0 | 25 |
| 6 | W10_T25 | 10.0 | 25 |
| 7 | W30_T65 | 30.0 | 65 |
| 8 | W30_T85 | 30.0 | 85 |

The resume snapshot also stores Condition 1 as `W30_T45`, `stimulusWidthMm: 30.0`, and `thetaMaxDeg: 45.0`.

The code path applies the condition width to the haptic manager:

- `Experiment2ToHDoubleStaircaseCondition.ToHapticCondition(...)` passes `StimulusWidthMm` into `Experiment2ToHCondition`.
- `Experiment2ToHManager2C2D.ApplyCondition(...)` assigns `stimulusWidthMm = condition.StimulusWidthMm`.

## Manual verification steps in Unity

1. Open `Assets/Scenes/Experiment2_ToH_4Theta_2Width_DoubleStaircase/Experiment2_ToH_4Theta_2Width_DoubleStaircase.unity`.
2. Run participant `P002`, session `S001`.
3. On Condition 1, enable or observe the debug text from `Experiment2ToHManager2C2D`; it should show `W: 30.0 mm` and `theta_max: 45.0 deg`.
4. After one or two trials, check the CSV columns `conditionId`, `stimulusWidthMm`, and `thetaMaxDeg`.
5. Remember that Practice remains W=10 mm by design, so only main Trial rows should be used to judge the 8-condition schedule.

## Send-call-rate estimate

Unchanged. The checked CSV reports an actual loop rate of about 500 Hz and an effective LM frequency of about 5 Hz for the completed trials.

## Remaining uncertainty

The saved CSV, resume snapshot, randomization table, and code path all indicate that P002 Condition 1 requested W=30 mm. This confirms the intended software-side condition selection. It does not independently prove the subjective percept or hardware output shape; if the felt width still seems like W=10 mm, the next check should be a live Unity debug display or a temporary experimenter-visible overlay showing `conditionId`, `W`, `theta`, and distance during each trial.
