# Experiment2 Tempo Guide Speed 30 mm/s

## Edited files

- `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2ToHDoubleStaircaseCondition.cs`

## Reason for each change

- Changed the Experiment 2 double-staircase tempo guide speed from `40 mm/s` to `30 mm/s`.
- The tempo guide reads this shared default, so the change applies to both the 4-condition scene and the new 8-condition W10/W30 scene.

## Verification performed

- Confirmed `Experiment2ToHDoubleStaircaseDefaults.TempoGuideSpeedMmPerSec` is now `30.0f`.
- Confirmed the tempo guide view still reads speed from `Experiment2ToHDoubleStaircaseDefaults.TempoGuideSpeedMmPerSec`.

## Manual verification steps in Unity

1. Open either Experiment 2 double-staircase scene.
2. Enter a Practice 2/3 response or Main response screen.
3. Confirm the tempo guide dot moves across the fixed 30 mm range at 30 mm/s.
4. Confirm Trial CSV rows save `tempoGuideSpeedMmPerSec = 30`.

## Send-call-rate estimate

- AUTD send logic was not changed.
- The expected requested/enqueued point sequence remains approximately `500` points/s while stimulus is active.
- This change only alters the visual tempo guide motion speed.

## Remaining uncertainty

- Unity Editor was not launched in this run, so visual speed still needs Play Mode confirmation.
