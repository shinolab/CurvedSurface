# 1Curve Diagnostic Exploration Baseline

## Summary
- Extended `1Curve_Diagnostic` so it is easier to compare practical linear-LM conditions without touching production `1Curve`.
- Added a dedicated exploratory baseline around:
  - `thetaMode = SampleIndex`
  - `resendStaticEveryLoop = false`
- Added `pointSpacingMode` so `AngularUniform` and `SpatialUniform` can be compared directly.
- Added step-distance metrics and LM-frequency comparison fields to the overlay and CSV.

## Edited Files
- `Assets/Scenes/1Curve/Diagnostic/AUTDController1C2D_Diagnostic.cs`
  - Added exploratory presets, point spacing modes, step-distance metrics, requested/effective LM frequency metrics, overlay updates, and CSV updates.
- `docs/codex-runs/2026-04-23_1curve-exploration-baseline.md`
  - Added this run report.

## Point Spacing Modes
- `AngularUniform`
  - Uses the current SampleIndex-style phase progression and computes `z = LMRadius * sin(theta)`.
  - Sample phase is uniform, but spatial step distance changes depending on where the point is on the sine curve.
- `SpatialUniform`
  - Uses the same phase progression, but maps one LM cycle onto a piecewise-linear path:
    - `0 -> +R`
    - `+R -> 0`
    - `0 -> -R`
    - `-R -> 0`
  - This makes the line-motion path distance per sample as uniform as possible for the configured `PointsPerCycle`.

## SpatialUniform Implementation
- `SpatialUniform` is implemented as an equal-distance traversal over the total one-cycle line path length `4 * LMRadius`.
- The cycle is divided into four equal path segments:
  - first quarter: move from `0` to `+LMRadius`
  - second quarter: move from `+LMRadius` back to `0`
  - third quarter: move from `0` to `-LMRadius`
  - fourth quarter: move from `-LMRadius` back to `0`
- The implementation uses the current phase and converts it to a piecewise-linear `z` offset.
- `theta` remains the underlying phase variable; `pointSpacingMode` only changes how `lmOffsetZ` is derived from that phase.

## Exploratory Presets
- Added a separate `ExplorationPreset1C2D` so the existing `A/B/C/D` presets remain untouched.
- Available presets:
  - `None`
  - `Explore_20Points`
  - `Explore_16Points`
  - `Explore_12Points`
  - `Explore_10Points`
- Each exploration preset applies the same baseline:
  - `thetaMode = SampleIndex`
  - `resendStaticEveryLoop = false`
  - `timingDiagnosticMode = Normal`
  - `sendProfilingMode = FullSend`
  - `useFixedFingerX = true`
  - `fixedFingerX = 0`
  - `Frequency = 15`
  - `LMRadius = 0.004`
- Then it sets only the target `PointsPerCycle`.
- `pointSpacingMode` is intentionally left unchanged by the preset so you can flip `AngularUniform` / `SpatialUniform` live in the inspector.

## Added Overlay Items
- `explorationPreset`
- `exploratoryBaselineActive`
- `pointSpacingMode`
- `requestedLmFrequencyHz`
- `effectiveLmFrequencyHz`
- `lmFrequencyDeltaHz`
- `stepDistanceCurrentMm`
- `stepDistanceMeanMm`
- `stepDistanceMaxMm`
- `stepDistanceMinMm`
- `stepDistance axis = LM z offset`

## Added CSV Columns
- `pointSpacingMode`
- `stepDistanceCurrentMm`
- `stepDistanceMeanMm`
- `stepDistanceMaxMm`
- `stepDistanceMinMm`
- `requestedLmFrequencyHz`
- `lmFrequencyDeltaHz`
- `lmRadiusMm`
- `pointsPerCycle`
- `frequencyHz`
- `explorationPreset`
- `exploratoryBaselineActive`

## Step Distance Definition
- The `stepDistance*` metrics are based on the LM displacement axis only.
- Concretely, they use the absolute delta of the line-motion `z` offset between consecutive LM samples.
- This avoids mixing in finger/center movement and keeps `AngularUniform` vs `SpatialUniform` comparison consistent.
- `stepDistanceCurrentMm`
  - current sample-to-sample LM-axis step
- `stepDistanceMeanMm`, `Max`, `Min`
  - theoretical one-cycle summary for the current `PointsPerCycle`, `LMRadius`, and `pointSpacingMode`

## Manual Verification Steps In Unity
1. Open `Assets/Scenes/1Curve/Diagnostic/1Curve_Diagnostic.unity`.
2. Select `explorationPreset=Explore_20Points`.
3. Confirm the overlay shows:
   - `exploratoryBaselineActive=True`
   - `thetaMode=SampleIndex`
   - `resendStaticEveryLoop=False`
   - `timingDiagnosticMode=Normal`
   - `sendProfilingMode=FullSend`
4. Compare `pointSpacingMode=AngularUniform` and `SpatialUniform`.
5. Record:
   - `requestedLmFrequencyHz`
   - `effectiveLmFrequencyHz`
   - `lmFrequencyDeltaHz`
   - `stepDistanceCurrentMm`
   - `stepDistanceMeanMm`
   - `stepDistanceMaxMm`
   - `stepDistanceMinMm`
6. Repeat with:
   - `Explore_16Points`
   - `Explore_12Points`
   - `Explore_10Points`
7. Change `LMRadius` in the inspector and repeat the comparison.
8. Stop Play mode and inspect the CSV under `_outputs/1curve-diagnostic/`.

## Suggested Comparison Order
- First, fix `Frequency = 15` and `LMRadius = 0.004`, then compare:
  - `20 / 16 / 12 / 10` points with `AngularUniform`
- Next, keep the same point counts and switch to `SpatialUniform`.
- Then pick the most promising point count and compare `LMRadius`.
- Read the result as a tradeoff:
  - higher `effectiveLmFrequencyHz` helps reduce slow sweeping feeling
  - smaller `stepDistanceMaxMm` helps reduce “individual points” feeling
  - smaller `stepDistanceMeanMm` generally means denser spatial connection along the line

## Send-Call-Rate Context
- The requested rate estimate is still shown:
  - `requestedPointRate = Frequency * PointsPerCycle`
  - `requestedSendCallRate = requestedPointRate * (resendStaticEveryLoop ? 2 : 1)`
- Under the exploratory baseline, this means:
  - `requestedSendCallRate = requestedPointRate`
  - because `resendStaticEveryLoop = false`

## Remaining Uncertainty
- Unity compile/runtime was not executed from this environment, so final confirmation still needs an in-Editor run.
- `SpatialUniform` is implemented as equal path-distance traversal along the LM line, not as a sine-angle remapping back into a physical oscillation model.
- The new step metrics are intentionally LM-axis-only so they stay comparable; they do not measure full 3D final-position distance.
