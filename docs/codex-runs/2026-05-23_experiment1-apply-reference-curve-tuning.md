# Experiment1 Apply Reference Curve Tuning

## Referenced CSV

`_outputs/reference-curve-tuning/reference_curve_tuning_20260523_193153.csv`

The saved tuning row was used as the source of truth for the production Experiment1 reference curve settings.

## Applied Values

- `adjustmentMode = ExponentialControl`
- `referenceRadiusMinMm = 2`
- `referenceRadiusMaxMm = 150`
- `arcHalfWidthMm = 2`
- `lowStartInitialRadiusMm = 80`
- `highStartInitialRadiusMm = 6`
- `exponentialControlBeta = 6.5`
- `singlePressControlStep = 0.01`
- `holdControlStep = 0.015`
- `singlePressStepRatio = 1.02`
- `holdStepRatio = 1.08`
- `keyRepeatDelaySec = 0.35`
- `keyRepeatIntervalSec = 0.07`
- `displayScalePxPerVirtualMm = 100`
- `calibrationBarPx = 300`
- `calibrationBarMeasuredMm = 83`
- `arcVerticalAlignment = EdgeAligned`
- `clampArcHalfWidthToRadius = true`

The expected calibration-derived values are:

- `screenMmPerPx = 83 / 300 = 0.276666...`
- `physicalScale = 100 * screenMmPerPx = 27.6666...`

## Modified Files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceCurveController.cs`
  - Added production-ready ExponentialControl parameters and input handling.
  - Keeps LogRadius behavior for comparison/fallback.
  - Synchronizes `controlU` whenever `R_ref` is directly set.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1TrialManager.cs`
  - Passes single-press vs hold input to the reference controller.
  - Sets production repeat interval default to `0.07`.
  - Adds ExponentialControl and arc-width values to experimenter debug text and trial log entries.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1Logger.cs`
  - Appends ExponentialControl and arc clamp fields to the existing CSV schema.
  - Existing column names/order before `notes` are unchanged.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`
  - Serialized the production scene values listed above.

No production 1Curve or 2Curves files were edited by this task. `Packages/`, `ProjectSettings/`, and `UserSettings/` were not edited. A pre-existing tracked change remains visible in `Assets/Scenes/1Curve/Manager1C2D.cs`; it was left untouched.

## Production ExponentialControl

Production Up/Down input now uses the same normalized control rule as the tuning scene when `adjustmentMode` is `ExponentialControl`:

```text
u = 0.0 -> R_ref_min
u = 1.0 -> R_ref_max
f(u) = (exp(beta * u) - 1) / (exp(beta) - 1)
R_ref = R_ref_min * exp(log(R_ref_max / R_ref_min) * f(u))
```

For very small `beta`, the code uses `f(u) = u`.

Input rules:

- Single Up: `u -= singlePressControlStep`
- Single Down: `u += singlePressControlStep`
- Hold Up: `u -= holdControlStep`
- Hold Down: `u += holdControlStep`
- `u` is clamped to `[0, 1]`

`ResetForStartType` sets `R_ref` to LowStart/HighStart and updates `controlU` from that radius.

## CSV Columns

Existing Experiment1 columns were preserved. These fields were appended after `notes`:

- `adjustmentMode`
- `controlU`
- `exponentialControlBeta`
- `singlePressControlStep`
- `holdControlStep`
- `singlePressStepRatio`
- `holdStepRatio`
- `keyRepeatDelaySec`
- `keyRepeatIntervalSec`
- `arcVerticalAlignment`
- `effectiveArcHalfWidth`
- `effectiveArcHalfWidth_over_R_ref`
- `clampArcHalfWidthToRadius`
- `isArcHalfWidthClamped`

Existing calibration/display columns are still written:

- `displayScalePxPerVirtualMm`
- `calibrationBarPx`
- `calibrationBarMeasuredMm`
- `screenMmPerPx`
- `physicalScale`
- `finalReferenceRadiusDisplayMm`
- `matchedVisualCurvature`

## Inspector Items To Check

On the `Experiment1_OneCurveCurvature` scene object with `Experiment1ReferenceCurveController`:

- `referenceRadiusMinMm`
- `referenceRadiusMaxMm`
- `lowStartInitialRadiusMm`
- `highStartInitialRadiusMm`
- `arcHalfWidthMm`
- `adjustmentMode`
- `singlePressControlStep`
- `holdControlStep`
- `exponentialControlBeta`
- `singlePressStepRatio`
- `holdStepRatio`
- `displayScalePxPerVirtualMm`
- `calibrationBarPx`
- `calibrationBarMeasuredMm`
- `arcVerticalAlignment`
- `clampArcHalfWidthToRadius`

On `Experiment1TrialManager`:

- `keyRepeatDelaySec`
- `keyRepeatIntervalSec`

## Manual Unity Verification

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`.
2. Confirm there are no compile errors.
3. Enter Play Mode.
4. Confirm the reference arc is white background + pink curve.
5. Confirm the reference arc is EdgeAligned and upward-convex.
6. Confirm HighStart starts at `R_ref = 6`.
7. Confirm LowStart starts at `R_ref = 80`.
8. Confirm UpArrow increases curvature.
9. Confirm DownArrow decreases curvature.
10. Confirm single-press and hold behavior match the tuning scene settings.
11. Confirm maximum curvature can approach a semicircle.
12. Confirm Tab still toggles Experimenter/Participant mode.
13. Confirm Enter saves the Experiment1 CSV.
14. Confirm the CSV includes the appended ExponentialControl and arc clamp fields.
15. Confirm Esc aborts safely.
16. Confirm existing 1Curve and 2Curves scenes were not changed by this task.

## Send-Call-Rate Estimate

Not applicable. This task changed only reference UI/input/logging values; AUTD send logic, Position/Strength calculation, and condition table logic were not changed.

## Remaining Uncertainty

- Unity Editor compile and Play Mode verification were not run inside Codex.
- The production trial manager now supports ExponentialControl input, but final perceptual matching should be checked in the full experiment flow with the target display.
