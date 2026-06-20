# Experiment2 4Theta 2Width Double Staircase Implementation

## Edited files

- `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2ToHDoubleStaircaseCondition.cs`
- `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2ToHDoubleStaircaseLogger.cs`
- `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2ToHDoubleStaircaseRandomization.cs`
- `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2ToHDoubleStaircaseTrialManager.cs`
- `Assets/Scenes/Experiment2_ToH_4Theta_2Width_DoubleStaircase/Experiment2_ToH_4Theta_2Width_DoubleStaircase.unity`
- `Assets/Scenes/Experiment2_ToH_4Theta_2Width_DoubleStaircase.meta`
- `Assets/Scenes/Experiment2_ToH_4Theta_2Width_DoubleStaircase/Experiment2_ToH_4Theta_2Width_DoubleStaircase.unity.meta`
- `Assets/StreamingAssets/Experiment2_ToH_4Theta_2Width_DoubleStaircase/randomization_master_experiment2_4theta_2width_double_staircase.csv`
- `Assets/StreamingAssets/Experiment2_ToH_4Theta_2Width_DoubleStaircase/randomization_validation_report_experiment2_4theta_2width_double_staircase.md`
- `Assets/StreamingAssets/Experiment2_ToH_4Theta_2Width_DoubleStaircase.meta`
- `Assets/StreamingAssets/Experiment2_ToH_4Theta_2Width_DoubleStaircase/randomization_master_experiment2_4theta_2width_double_staircase.csv.meta`
- `Assets/StreamingAssets/Experiment2_ToH_4Theta_2Width_DoubleStaircase/randomization_validation_report_experiment2_4theta_2width_double_staircase.md.meta`
- `scripts/generate_experiment2_toh_4theta_2width_double_staircase_randomization.ps1`

## Reason for each change

- Made condition progress dynamic so the same scripts can show `Condition x / 4` or `Condition x / 8`.
- Added scene-configurable experiment profile, randomization CSV location, output folder, log prefix, and break position.
- Extended randomization validation to accept both the existing W=10 four-condition design and the new W=10/W=30 eight-condition design.
- Added width-aware canonical condition indices so W=10 and W=30 conditions are distinct.
- Added a dedicated 8-condition scene configured for `Condition 4 / 8` break timing and separate runtime outputs.
- Added a balanced 8-condition randomization CSV using a Williams balanced Latin square with shuffled condition labels and shuffled participant sequence assignment.

## Verification performed

- Ran the 8-condition randomization generator successfully.
- Confirmed CSV row count is `320` rows: `40 participants x 8 conditions`.
- Confirmed all `8` conditions are present.
- Confirmed each condition appears `5` times at every `conditionOrderIndex`.
- Confirmed each width appears `20` times at every `conditionOrderIndex`.
- Confirmed each theta appears `10` times at every `conditionOrderIndex`.
- Confirmed all `56` directed adjacent condition pairs appear `5` times.
- Confirmed the new scene has the 8-condition profile, CSV path, output folder, log prefix, and `breakAfterConditionCount = 4`.
- Confirmed no remaining hard-coded `Condition {0} / 4` or `completedConditions == 2` logic in the target scripts.

## Manual verification steps in Unity

1. Open `Assets/Scenes/Experiment2_ToH_4Theta_2Width_DoubleStaircase/Experiment2_ToH_4Theta_2Width_DoubleStaircase.unity`.
2. Enter participant `1` and start the session.
3. Confirm the loaded conditions are `W10_T25`, `W30_T85`, `W10_T45`, `W30_T65`, `W10_T65`, `W30_T25`, `W30_T45`, `W10_T85` for P001.
4. Confirm the UI displays `Condition x / 8`.
5. Confirm Break appears after `Condition 4 / 8`.
6. Confirm logs are written under `_outputs/experiment2-toh-4theta-2width-double-staircase/`.
7. Confirm Trial rows include both `stimulusWidthMm = 10` and `stimulusWidthMm = 30`.
8. Confirm Undo and Resume still preserve unique `trialRowId` values.

## Send-call-rate estimate

- AUTD send logic was not changed.
- The expected requested/enqueued point sequence remains `Frequency=5` and `PointsPerCycle=100`, approximately `500` points/s while stimulus is active.
- Adding W=30 conditions changes geometry and session length, not the send-call-rate target.

## Remaining uncertainty

- Unity Editor was not launched in this run, so compile-time and Play Mode behavior still need confirmation.
- W=30 uses the same `d_min=0`, `d_max=48`, `LowStart=0`, `HighStart=24`, and `2 -> 1 -> 0.5 mm` schedule as requested; empirical runtime and threshold behavior should be checked with pilot data.
