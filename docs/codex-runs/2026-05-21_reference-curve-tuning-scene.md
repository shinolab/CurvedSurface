# ReferenceCurveTuning Scene

## Purpose

Create a standalone tuning scene for the Experiment1 participant reference arc. The scene has no AUTD output and no trial flow, so the visual curvature range, step size, calibration scale, and saved tuning values can be checked safely before applying values back to the production Experiment1 scene.

## Created Scene

- `Assets/Scenes/Experiment1_OneCurveCurvature/ReferenceCurveTuning.unity`

The scene contains a white-background camera and a `ReferenceCurveTuning` GameObject with:

- `Experiment1ReferenceCurveController`
- `ReferenceCurveTuningController`

## Created / Edited Files

- `Assets/Scenes/Experiment1_OneCurveCurvature/ReferenceCurveTuning.unity`
  - New standalone tuning scene.
- `Assets/Scenes/Experiment1_OneCurveCurvature/ReferenceCurveTuning.unity.meta`
  - Unity meta for the new scene.
- `Assets/Scenes/Experiment1_OneCurveCurvature/ReferenceCurveTuningController.cs`
  - New tuning controller for keyboard control, on-screen values, and CSV saving.
- `Assets/Scenes/Experiment1_OneCurveCurvature/ReferenceCurveTuningController.cs.meta`
  - Unity meta for the new script.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceCurveController.cs`
  - Added read-only tuning getters and `SetReferenceRadiusVirtualMm(...)`.
  - No AUTD, condition table, trial state, or CSV trial logging behavior was changed.

No production 1Curve or 2Curves files were edited by this task. A pre-existing tracked change remains visible in `Assets/Scenes/1Curve/Manager1C2D.cs`; it was left untouched. `Packages/`, `ProjectSettings/`, and `UserSettings/` were not edited.

## Operation

- `UpArrow`: increase curvature, `R_ref = R_ref / adjustmentStepRatio`
- `DownArrow`: decrease curvature, `R_ref = R_ref * adjustmentStepRatio`
- Hold `UpArrow` / `DownArrow`: repeats after `keyRepeatDelaySec`, then every `keyRepeatIntervalSec`
- `R`: reset to LowStart reference radius
- `H`: reset to HighStart reference radius
- `M`: set `R_ref` to `R_ref_min`
- `P`: set `R_ref` to `R_ref_max`
- `S`: save current tuning values to CSV

## Default Tuning Values

Serialized in `ReferenceCurveTuning.unity` on `Experiment1ReferenceCurveController`:

- `R_ref_min`: `2.0 mm`
- `R_ref_max`: `150.0 mm`
- `arcHalfWidth`: `1.8 mm`
- `LowStartReferenceRadius`: `80.0 mm`
- `HighStartReferenceRadius`: `6.0 mm`
- `adjustmentStepRatio`: `1.10`
- `adjustmentMode`: `LogRadius`
- `displayScalePxPerVirtualMm`: `100`
- `calibrationBarPx`: `300`
- `calibrationBarMeasuredMm`: `50`
- `clampArcHalfWidthToRadius`: enabled
- reference arc color: pink
- background: white

## Log Radius Step Rule

The tuning scene uses the simple log-radius rule:

- Increase curvature: `R_ref_next = R_ref_current / adjustmentStepRatio`
- Decrease curvature: `R_ref_next = R_ref_current * adjustmentStepRatio`
- Clamp after each step: `R_ref_min <= R_ref <= R_ref_max`

With `adjustmentStepRatio = 1.10`, DownArrow moves toward the flatter side faster than the earlier smaller step ratio.

## Calibration Calculation

The same values used by `Experiment1ReferenceCurveController` are displayed on screen:

- `screenMmPerPx = calibrationBarMeasuredMm / calibrationBarPx`
- `physicalScale = displayScalePxPerVirtualMm * screenMmPerPx`
- `R_display_mm = R_ref_virtual_mm * physicalScale`
- `matchedVisualCurvature = 1 / R_display_mm`

The calibration bar is drawn by the reused reference curve component. Measure the displayed `calibrationBarPx` bar with a ruler, then enter that measured value into `calibrationBarMeasuredMm` in the Inspector.

## Saved CSV Items

Pressing `S` writes a CSV file under:

`_outputs/reference-curve-tuning/`

Columns:

- `timestamp`
- `R_ref_min`
- `R_ref_max`
- `arcHalfWidth`
- `LowStartReferenceRadius`
- `HighStartReferenceRadius`
- `adjustmentStepRatio`
- `displayScalePxPerVirtualMm`
- `calibrationBarPx`
- `calibrationBarMeasuredMm`
- `screenMmPerPx`
- `physicalScale`
- `current_R_ref_virtual`
- `current_R_display`
- `current_matchedVisualCurvature`
- `arcHalfWidth_over_R_ref`

## Inspector Items To Copy Back Later

When tuning values are decided, copy these from the tuning scene's `Experiment1ReferenceCurveController` to the production Experiment1 scene:

- `referenceRadiusMinMm`
- `referenceRadiusMaxMm`
- `lowStartInitialRadiusMm`
- `highStartInitialRadiusMm`
- `arcHalfWidthMm`
- `adjustmentMode`
- `adjustmentStepRatio`
- `displayScalePxPerVirtualMm`
- `calibrationBarPx`
- `calibrationBarMeasuredMm`
- `lineThicknessPx`
- `panelBackgroundColor`
- `arcColor`
- `showCalibrationBar`
- `clampArcHalfWidthToRadius`
- participant panel anchors and `arcCenterOffsetPx`, if the placement is also being tuned

## Manual Unity Verification

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/ReferenceCurveTuning.unity`.
2. Confirm there are no compile errors.
3. Enter Play Mode.
4. Confirm the background is white and the reference curve is a thick pink upward-convex arc.
5. Press `UpArrow` and confirm `R_ref` decreases and the arc becomes steeper.
6. Press `DownArrow` and confirm `R_ref` increases and the arc becomes flatter.
7. Hold `DownArrow` and confirm the flatter side is reached faster than before.
8. Press `M` and confirm the maximum-curvature side can approach a semicircle-like shape.
9. Confirm `arcHalfWidth / R_ref` is shown on screen.
10. Confirm the calibration bar is visible near the lower area of the reference panel.
11. Change `calibrationBarMeasuredMm` in the Inspector and confirm `screenMmPerPx`, `physicalScale`, `R_display_mm`, and `matchedVisualCurvature` update.
12. Press `S` and confirm a CSV is created under `_outputs/reference-curve-tuning/`.
13. Confirm the production `Experiment1_OneCurveCurvature.unity`, existing 1Curve scenes, and 2Curves scenes were not modified by this task.

## Send-Call-Rate Estimate

Not applicable. This scene does not use AUTD and does not change send logic.

## Remaining Uncertainty

- Unity Editor Play Mode was not run inside Codex, so scene opening, TMP rendering, and visual layout need final confirmation in Unity.
- The exact participant-facing min/max curvature range still needs empirical tuning with the target display and viewing setup.
- If the manually authored scene YAML is normalized by Unity on first save, Unity may rewrite serialized formatting while preserving the same objects and values.
