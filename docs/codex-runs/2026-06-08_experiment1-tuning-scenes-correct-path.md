# Experiment1 Tuning Scenes Correct Path

## Summary

Recreated the Implementation 1 tuning scenes under the correct Unity project root:

`D:\somei\unity\AUTDv29-CurveSurfaces\CurvedSurface`

The previous implementation was reused and copied into the correct Unity project. The incorrectly placed tuning files under the outer `D:\somei\unity\AUTDv29-CurveSurfaces\Assets` tree were removed to avoid duplicate scene/script paths.

## Correct Unity project root

`D:\somei\unity\AUTDv29-CurveSurfaces\CurvedSurface`

All `Assets/...` paths below are relative to this root.

## Wrong path found, if any

The previous tuning files were found at:

`D:\somei\unity\AUTDv29-CurveSurfaces\Assets\Scenes\Experiment1_OneCurveCurvature_Staircase`

Removed from that wrong path:

- `Experiment1DisplayMmCalibrationHelper.cs`
- `Experiment1DisplayMmCalibrationHelper.cs.meta`
- `Experiment1MovementGuideTuningController.cs`
- `Experiment1MovementGuideTuningController.cs.meta`
- `Experiment1ReferenceCurveExtendedTuningController.cs`
- `Experiment1ReferenceCurveExtendedTuningController.cs.meta`
- `MovementGuideTuning.unity`
- `MovementGuideTuning.unity.meta`
- `ReferenceCurveExtendedTuning.unity`
- `ReferenceCurveExtendedTuning.unity.meta`

Also removed the previous report from the outer, wrong `docs/codex-runs` path.

## Created / moved scenes

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/MovementGuideTuning.unity`
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/MovementGuideTuning.unity.meta`
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/ReferenceCurveExtendedTuning.unity`
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/ReferenceCurveExtendedTuning.unity.meta`

## Created / moved scripts

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1DisplayMmCalibrationHelper.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1DisplayMmCalibrationHelper.cs.meta`
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1MovementGuideTuningController.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1MovementGuideTuningController.cs.meta`
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1ReferenceCurveExtendedTuningController.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1ReferenceCurveExtendedTuningController.cs.meta`

## What was reused from previous implementation

- Shared `Experiment1DisplayMmCalibrationHelper` using `calibrationBarPx = 300` and `calibrationBarMeasuredMm = 83`.
- Movement guide UI:
  - red guide circle
  - `S` / `Keypad0` countdown start
  - 3 second countdown with circular ring
  - ping-pong guide motion
  - virtual finger mouse/touch mapping
  - 50 mm, 70 mm, and guideHalfRange scale markers
  - debug text for mouse, finger, guide, and difference values
- Extended reference curve UI:
  - `R_display = 10-2000 mm`
  - `x = log(R / 10) / log(200)`
  - `FixedWidthArc` for `R >= 25 mm`
  - `SmallSemicircle` for `R < 25 mm`
  - representative jump keys `1` through `8`
  - debug text and calibration markers

## What was not changed

- production staircase flow
- `Experiment1_OneCurveCurvature_Staircase.unity` production logic
- AUTD send backend
- `NoAwait500Hz` / `LatestOnlySingleSender`
- randomization
- CSV/resume
- endpoint censoring
- C/F response mapping
- package versions
- ProjectSettings

Note: the correct project root already had unrelated modified files before this task. They were left untouched.

## Send-call-rate estimate

The recreated tuning scenes do not instantiate or call the AUTD send backend. Estimated AUTD send-call rate is `0 Hz`.

## Manual verification steps

1. Open Unity using project root `D:\somei\unity\AUTDv29-CurveSurfaces\CurvedSurface`.
2. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/MovementGuideTuning.unity`.
3. Press Play.
4. Press `S` or `Keypad0`.
5. Confirm the `3, 2, 1` countdown and circular ring appear.
6. Confirm the red guide circle moves left-right after countdown.
7. Confirm `guideHalfRangeMm`, `guideSpeedMmPerSec`, `guideCircleRadiusMm`, `countdownSec`, and `gapM` can be edited in the Inspector.
8. Confirm mouse/touch input moves the virtual finger.
9. Use a ruler to verify the 50 mm reference line and 70 mm guide range line.
10. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/ReferenceCurveExtendedTuning.unity`.
11. Press Play.
12. Press keys `1` through `8` and confirm `R = 10, 15, 20, 25, 50, 100, 1000, 2000 mm`.
13. Confirm `R < 25 mm` shows small semicircles and `R >= 25 mm` shows the 50 mm fixed-width arc.
14. Confirm `R = 25 mm` is continuous at the display mode boundary.
15. Confirm the displayed x values match `log(R/10)/log(200)`.
16. Open the production `Experiment1_OneCurveCurvature_Staircase.unity` scene and confirm its normal flow is still intact.

## Remaining uncertainty

- Unity Editor Play Mode was not run in this Codex session.
- The on-screen physical mm scale still needs ruler verification on the target display.
- The correct `gapM` value should be tuned on the actual touch display before any production integration.
- Existing unrelated dirty files in the correct project root were not reviewed or changed.
