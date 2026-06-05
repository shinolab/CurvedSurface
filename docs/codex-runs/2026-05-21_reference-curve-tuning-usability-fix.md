# ReferenceCurveTuning Usability Fix

## Purpose

Improve the standalone `ReferenceCurveTuning` scene after Unity Play Mode checks: make calibration easier to see/edit, show CSV save feedback, add edge-aligned arc display, and split single-press and hold adjustment ratios.

## Modified Files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceCurveController.cs`
  - Added `ArcVerticalAlignment`.
  - Added edge-aligned arc vertex calculation.
  - Added tuning getters and `SetCalibrationBarMeasuredMm(...)`.
- `Assets/Scenes/Experiment1_OneCurveCurvature/ReferenceCurveTuningController.cs`
  - Added `[ / ]` calibration adjustment keys.
  - Added separate `singlePressStepRatio` and `holdStepRatio`.
  - Added save status and last saved path display.
  - Added new CSV columns.
- `Assets/Scenes/Experiment1_OneCurveCurvature/ReferenceCurveTuning.unity`
  - Updated tuning defaults only.

No production 1Curve or 2Curves files were edited by this task. The production `Experiment1_OneCurveCurvature.unity` scene file was not edited for this tuning pass. A pre-existing tracked change remains visible in `Assets/Scenes/1Curve/Manager1C2D.cs`; it was left untouched. `Packages/`, `ProjectSettings/`, and `UserSettings/` were not edited.

## calibrationBarMeasuredMm

Location in Inspector:

`ReferenceCurveTuning` GameObject > `Experiment1ReferenceCurveController` > `Display Calibration` > `calibrationBarMeasuredMm`

The tuning scene now displays this location on screen and shows:

- `CALIBRATION measured mm`
- `calibrationBarMeasuredMm`
- calculated `screenMmPerPx`
- calculated `physicalScale`

Default in `ReferenceCurveTuning.unity` is now `83.0 mm`, matching the measured calibration bar length.

Runtime adjustment keys:

- `[`: `calibrationBarMeasuredMm -= 1 mm`
- `]`: `calibrationBarMeasuredMm += 1 mm`

## CSV Save Path Display

Pressing `S` still saves under:

`_outputs/reference-curve-tuning/`

The UI now shows:

- permanent `last saved path`
- temporary success message for several seconds, for example `Saved: _outputs/reference-curve-tuning/reference_curve_tuning_...csv`
- temporary failure message with the exception text if saving fails

## Edge-Aligned Arc

Added:

```csharp
public enum ArcVerticalAlignment
{
    CenterAligned,
    EdgeAligned
}
```

The tuning scene is serialized with:

`arcVerticalAlignment: EdgeAligned`

Edge-aligned virtual arc formula:

```text
a = effective arcHalfWidth
y = sqrt(R_ref^2 - x^2) - sqrt(R_ref^2 - a^2)
```

With `x = -a` and `x = +a`, `y = 0`, so the endpoints stay aligned. With `x = 0`, `y` is maximum, so the center rises as curvature increases. `arcHalfWidth` is still safely clamped below `R_ref` when `clampArcHalfWidthToRadius` is enabled.

## Step Ratio Rules

The tuning scene no longer uses one ratio for both press styles. It applies the same simple radius-multiplication rule with different ratios:

- Single Up: `R_ref = R_ref / singlePressStepRatio`
- Single Down: `R_ref = R_ref * singlePressStepRatio`
- Hold Up: `R_ref = R_ref / holdStepRatio`
- Hold Down: `R_ref = R_ref * holdStepRatio`

Defaults:

- `singlePressStepRatio`: `1.02`
- `holdStepRatio`: `1.08`
- `keyRepeatDelaySec`: `0.35`
- `keyRepeatIntervalSec`: `0.05`

## Default Values

Reference curve defaults in `ReferenceCurveTuning.unity`:

- `R_ref_min`: `2.0 mm`
- `R_ref_max`: `150.0 mm`
- `arcHalfWidth`: `1.8 mm`
- `LowStartReferenceRadius`: `80.0 mm`
- `HighStartReferenceRadius`: `6.0 mm`
- `arcVerticalAlignment`: `EdgeAligned`
- `displayScalePxPerVirtualMm`: `100`
- `calibrationBarPx`: `300`
- `calibrationBarMeasuredMm`: `83.0 mm`
- `singlePressStepRatio`: `1.02`
- `holdStepRatio`: `1.08`

## Saved CSV Items

Existing columns are kept, and these columns were added:

- `arcVerticalAlignment`
- `singlePressStepRatio`
- `holdStepRatio`
- `keyRepeatDelaySec`
- `keyRepeatIntervalSec`
- `lastSavedPath`

Full current CSV header:

```text
timestamp,R_ref_min,R_ref_max,arcHalfWidth,LowStartReferenceRadius,HighStartReferenceRadius,adjustmentStepRatio,arcVerticalAlignment,singlePressStepRatio,holdStepRatio,keyRepeatDelaySec,keyRepeatIntervalSec,displayScalePxPerVirtualMm,calibrationBarPx,calibrationBarMeasuredMm,screenMmPerPx,physicalScale,current_R_ref_virtual,current_R_display,current_matchedVisualCurvature,arcHalfWidth_over_R_ref,lastSavedPath
```

## Manual Unity Verification

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/ReferenceCurveTuning.unity`.
2. Confirm there are no compile errors.
3. Enter Play Mode.
4. Confirm `calibrationBarMeasuredMm` is shown on screen and defaults to `83.0 mm`.
5. Press `[` and `]` and confirm the measured calibration value changes by `1 mm`.
6. Confirm `screenMmPerPx`, `physicalScale`, `R_display_mm`, and `matchedVisualCurvature` update.
7. Press `S` and confirm the UI shows `Saved: _outputs/reference-curve-tuning/...`.
8. Confirm the CSV file exists under `_outputs/reference-curve-tuning/`.
9. Confirm the arc is edge-aligned: left/right endpoints remain at the same height.
10. Press `UpArrow` and confirm the endpoints stay aligned while the center rises.
11. Press `DownArrow` and confirm the endpoints stay aligned while the center flattens.
12. Confirm a short press changes the arc more finely than before.
13. Hold Up/Down and confirm continuous movement uses the larger hold ratio.
14. Confirm the new step settings are displayed and saved in CSV.
15. Confirm the production Experiment1 scene, existing 1Curve scenes, and 2Curves scenes were not changed by this task.

## Send-Call-Rate Estimate

Not applicable. This tuning scene does not use AUTD and does not change send logic.

## Remaining Uncertainty

- Unity Editor Play Mode was not run inside Codex for this pass, so final visual alignment and TMP layout should be checked in Unity.
- If `[` or `]` keys differ on the experiment PC keyboard layout, change `decreaseCalibrationMeasuredMmKey` / `increaseCalibrationMeasuredMmKey` in the `ReferenceCurveTuningController` Inspector.
