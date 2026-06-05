# ReferenceCurveTuning Target Display Width

## Purpose

Add a tuning-only workflow for setting the physical screen width of the visual reference arc to 50 mm.

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceCurveController.cs`
  - Added target-width calibration settings and computed display-width properties.
  - Added auto-computation of `displayScalePxPerVirtualMm` from the target display width.
- `Assets/Scenes/Experiment1_OneCurveCurvature/ReferenceCurveTuningController.cs`
  - Added target-width values to the on-screen tuning readout.
  - Added target-width values to the tuning CSV saved with `S`.
- `Assets/Scenes/Experiment1_OneCurveCurvature/ReferenceCurveTuning.unity`
  - Set `targetDisplayWidthMm = 50`.
  - Set `autoComputeDisplayScaleFromTargetWidth = true`.
  - Set the current computed `displayScalePxPerVirtualMm` to `45.18072`.

`Experiment1_OneCurveCurvature.unity` was not edited for this task.

## targetDisplayWidthMm

`targetDisplayWidthMm` is the desired physical width, in millimeters, of the displayed reference arc across its full virtual span:

```text
virtualArcWidthMm = 2 * arcHalfWidthMm
```

For this tuning scene the target is:

```text
targetDisplayWidthMm = 50.0
```

## autoComputeDisplayScaleFromTargetWidth

When `autoComputeDisplayScaleFromTargetWidth` is enabled, the reference curve controller updates `displayScalePxPerVirtualMm` from the target width and calibration values.

When it is disabled, the existing manual `displayScalePxPerVirtualMm` value is used.

The code default is left disabled so existing production scenes are not implicitly retuned. `ReferenceCurveTuning.unity` explicitly enables it.

## Display scale formula

```text
screenMmPerPx = calibrationBarMeasuredMm / calibrationBarPx

displayScalePxPerVirtualMm =
  targetDisplayWidthMm / (2 * arcHalfWidthMm * screenMmPerPx)
```

The reported actual display width is:

```text
actualDisplayWidthMm =
  2 * arcHalfWidthMm * displayScalePxPerVirtualMm * screenMmPerPx
```

## Current calculation

With the current tuning values:

```text
calibrationBarMeasuredMm = 83.0
calibrationBarPx = 300
arcHalfWidthMm = 2.0
targetDisplayWidthMm = 50.0
```

the calculation is:

```text
screenMmPerPx = 83 / 300 = 0.276666667
displayScalePxPerVirtualMm = 50 / (2 * 2 * 0.276666667) = 45.180723
actualDisplayWidthMm = 50.000000
```

## On-screen values added

`ReferenceCurveTuning` now displays:

- `targetDisplayWidthMm`
- `autoComputeDisplayScaleFromTargetWidth`
- `computedDisplayScalePxPerVirtualMm`
- `actualDisplayWidthMm`

The existing calibration values remain visible:

- `calibrationBarMeasuredMm`
- `calibrationBarPx`
- `screenMmPerPx`
- `arcHalfWidth`

## CSV values added

The tuning CSV saved with `S` now appends:

- `targetDisplayWidthMm`
- `autoComputeDisplayScaleFromTargetWidth`
- `computedDisplayScalePxPerVirtualMm`
- `actualDisplayWidthMm`

Existing tuning CSV columns were preserved.

## Unity verification steps

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/ReferenceCurveTuning.unity`.
2. Confirm there are no compile errors.
3. Enter Play mode.
4. Confirm the `Experiment1ReferenceCurveController` shows `targetDisplayWidthMm = 50`.
5. Confirm `autoComputeDisplayScaleFromTargetWidth = true`.
6. Confirm `calibrationBarMeasuredMm = 83`, `calibrationBarPx = 300`, and `arcHalfWidthMm = 2`.
7. Confirm `computedDisplayScalePxPerVirtualMm` is about `45.18`.
8. Confirm `actualDisplayWidthMm` is about `50`.
9. Confirm the white-background, pink, EdgeAligned reference arc still appears.
10. Confirm Up/Down and hold adjustment behavior remains unchanged.
11. Press `M` and confirm the maximum-curvature semicircle-like view is still possible.
12. Press `S` and confirm the saved CSV includes the added target-width columns.
13. Confirm `Experiment1_OneCurveCurvature.unity` has not been modified.

## Send-call-rate estimate

Not relevant. AUTD send logic and Experiment1 production trial logging were not changed.

## Remaining uncertainty

- Unity editor compile and Play-mode visual confirmation were not run here.
- The physical 50 mm width still depends on the measured calibration bar value being correct for the actual display used in the experiment.
