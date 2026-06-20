# ReferenceCurveExtendedTuning Width / Step Tuning

## Summary

Extended the `ReferenceCurveExtendedTuning.unity` confirmation scene so visual reference width and staircase step size can be inspected before changing the production Experiment1 flow.

Implemented changes A, B, C, D, and F from the supplied instructions. Change E, the overlaid arc preview for step-after states, was intentionally not implemented per the user request.

## Visual width modes

- `W=10`: `Q` key sets `visualReferenceWidthMm = 10`.
- `W=30`: `W` key sets `visualReferenceWidthMm = 30`.
- `W=50`: `E` key sets `visualReferenceWidthMm = 50`.

For all modes:

- `R_semicircle = visualReferenceWidthMm / 2`.
- `FixedWidthArc` is used when `R_display >= visualReferenceWidthMm / 2`.
- `SmallSemicircle` is used when `R_display < visualReferenceWidthMm / 2`.

## R range

- `R min extended = 2.5 mm`.
- `R max = 2000 mm`.
- The scene starts at `R_display = 2.5 mm` so the minimum-radius display can be inspected immediately.
- `rDisplayMinExtendedMm` remains editable in the Inspector for comparisons such as `2.5`, `5`, and `10` mm.

## x mapping

- `x = log(R/2.5)/log(800)` for the default `2.5..2000 mm` range.
- In code this is generalized as `x = log(R/rMin)/log(rMax/rMin)`.
- The inverse mapping is `R = rMin * (rMax/rMin)^x`; with the default range, `R = 2.5 * 800^x`.

## Step preview

- `Z` sets `currentStepX = 0.32`.
- `X` sets `currentStepX = 0.08`.
- `C` sets `currentStepX = 0.02`.
- `Up` applies `x = x - currentStepX` for more curvature.
- `Down` applies `x = x + currentStepX` for flatter curvature.
- Numeric step-after values are shown in the debug panel:
  - `nextRIfDecreaseX`
  - `nextRIfIncreaseX`
  - `deltaRDecrease`
  - `deltaRIncrease`
  - `ratioDecrease`
  - `ratioIncrease`
- Overlaid arc preview for after-step states was not implemented because change E was excluded.

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/ReferenceCurveExtendedTuning.unity`
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1ReferenceCurveExtendedTuningController.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1DisplayMmCalibrationHelper.cs`

## What was not changed

- `Experiment1_OneCurveCurvature_Staircase_PositionGuide.unity`
- Production Experiment1 staircase flow
- AUTD send backend
- `randomization_master.csv`
- CSV schema
- Resume snapshot
- Endpoint censoring
- C/F response mapping
- Practice flow
- Production Experiment1 scenes

## Manual verification steps

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/ReferenceCurveExtendedTuning.unity`.
2. Enter Play Mode.
3. Press `Q`, `W`, and `E` and confirm `visualReferenceWidthMm` changes to `10`, `30`, and `50` mm.
4. For `W=10`, check that `R=2.5` shows `SmallSemicircle`, and `R=5` or larger shows `FixedWidthArc`.
5. For `W=30`, check that below `R=15` shows `SmallSemicircle`, and `R=15` or larger shows `FixedWidthArc`.
6. For `W=50`, check that below `R=25` shows `SmallSemicircle`, and `R=25` or larger shows `FixedWidthArc`.
7. Press `1..8` and confirm representative jumps to `2.5`, `5`, `10`, `15`, `25`, `50`, `1000`, and `2000` mm.
8. Press `Z`, `X`, and `C`, then press `Up` and `Down`; confirm the selected `currentStepX` is used.
9. Confirm the debug panel shows current and after-step `R` values, deltas, ratios, x mapping, display mode, display width, and representative x values.
10. Confirm the visual reference width line, `R_semicircle` marker, and 50 mm calibration line are visible.

## Send-call-rate estimate

- No AUTD send-loop, focus generation, or haptic backend code was changed.
- Expected send-call-rate impact: none.

## Remaining uncertainty

- Unity Play Mode was not run from Codex.
- The exact on-screen perceived visibility of the `R=2.5 mm` semicircle should be checked on the actual display, because it depends on calibration and monitor resolution.
