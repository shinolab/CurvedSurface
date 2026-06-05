# Experiment1 WTheta NoAwait500 Reference 50mm

## Purpose

Update `Experiment1_OneCurveCurvature` from the old radius/height condition design to the W/theta experiment design while preserving the free-adjustment trial flow, Participant/Experimenter UI split, CSV logging, and Space/Enter/Esc/Tab controls.

## Referenced WTheta scene/scripts

- `Assets/Scenes/1Curve/WTheta/1Curve_WTheta.unity`
- `Assets/Scenes/1Curve/WTheta/Manager1C2D_WTheta.cs`
- `Assets/Scenes/1Curve/WTheta/AUTDController1C2D_WTheta.cs`
- `Assets/Scenes/1Curve/WTheta/CurveController1C2D_WTheta.cs`
- `Assets/Scenes/1Curve/WTheta/PlaneController1C2D_WTheta.cs`

These were read as references only. They were not edited.

## Referenced ReferenceCurveTuning settings

- `targetDisplayWidthMm = 50`
- `autoComputeDisplayScaleFromTargetWidth = true`
- `calibrationBarMeasuredMm = 83`
- `calibrationBarPx = 300`
- `arcHalfWidthMm = 2`
- `arcVerticalAlignment = EdgeAligned`
- `clampArcHalfWidthToRadius = true`
- `adjustmentMode = ExponentialControl`

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1Condition.cs`
  - Added W/theta condition fields and derived geometry calculation.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ConditionTable.cs`
  - Replaced 14 radius/height shapes with the 3 x 4 W/theta design.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1Manager1C2D.cs`
  - Switched condition application to W/theta geometry and WTheta-derived alpha.
- `Assets/Scenes/Experiment1_OneCurveCurvature/AUTDController1C2D_Experiment1.cs`
  - Switched haptic runtime geometry to WTheta Position/Strength formulas.
  - Kept NoAwait500Hz defaults.
  - Added runtime values for trial CSV/debug logging.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1CurveController1C2D.cs`
  - Updated the Experimenter mesh to draw the WTheta convex arc.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1PlaneController1C2D.cs`
  - Updated the plane mesh to use stimulus half-width.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceCurveController.cs`
  - Added `Endpoint` start definition.
  - Kept 50 mm target-width support available for Experiment1.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1TrialManager.cs`
  - Updated expected trial count to 48.
  - Added WTheta/reference/haptic runtime values to debug and log entries.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1Logger.cs`
  - Appended WTheta/reference/NoAwait runtime columns to the CSV.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`
  - Set WTheta defaults, Endpoint starts, NoAwait500Hz, and reference-width 50 mm settings.

## Condition table

The new table is:

- Methods: `Position`, `Strength`
- Stimulus widths: `10`, `30`, `50` mm
- `theta_max`: `pi/8`, `pi/4`, `3pi/8`, `pi/2`
- Starts: `LowStart`, `HighStart`

Total:

```text
3 widths x 4 theta levels x 2 methods x 2 starts = 48 trials
```

Random-seed shuffling is still handled by `CreateRandomizedDefaultConditions(seed)`.

## W/theta derived geometry

For each condition:

```text
a = W / 2
r_c = a / sin(theta_max)
h = a * tan(theta_max / 2)
kappa = 1 / r_c = 2 * sin(theta_max) / W
```

The legacy `radiusMm` and `heightMm` CSV columns are kept and now receive the derived `r_c` and `h` values.

## Position Method

For WTheta Position:

```text
alpha = a / (a + r_f * sin(theta_max))
x_s = alpha * x_f
x_p = x_s
y_p = r_f - sqrt(r_f^2 - (x_f - x_p)^2)
centerPos = (x_p, y_p, 0) + PlaneYZ
amp = 1.0
```

The stimulus is active only when `|x_s| <= a`.

## Strength Method

For WTheta Strength:

```text
centerPos = (x_f, 0, 0) + PlaneYZ
phi = asin(x_s / r_c)
P = clamp01(1 - abs(phi) / theta_max)
amp = sqrt(P)
```

The runtime logs both `pressureNorm` (`P`) and `amp`.

## NoAwait500Hz

Experiment1 keeps the existing NoAwait500Hz preset:

- `sendMode = NoAwaitFireAndForget`
- `Frequency = 5`
- `PointsPerCycle = 100`
- `requestedPointRate = 500 points/s`
- `LMRadius = 0.003 m`
- `thetaMode = SampleIndex`
- `pointSpacingMode = SpatialUniform`
- `resendStaticEveryLoop = false`

`Static(255)` is not resent every point unless `resendStaticEveryLoop` is manually enabled.

`actualLoopRate`, `actualEnqueueRate`, and `effectiveLmFrequencyHz` are C# loop/enqueue indicators. They are useful diagnostics for send-request behavior, but they do not by themselves guarantee the exact physical update rate on the AUTD hardware.

## Visual reference width

Experiment1 now uses:

```text
targetDisplayWidthMm = 50
autoComputeDisplayScaleFromTargetWidth = true
calibrationBarMeasuredMm = 83
calibrationBarPx = 300
arcHalfWidthMm = 2
```

Formula:

```text
screenMmPerPx = calibrationBarMeasuredMm / calibrationBarPx
displayScalePxPerVirtualMm =
  targetDisplayWidthMm / (2 * arcHalfWidthMm * screenMmPerPx)
```

Current calculation:

```text
screenMmPerPx = 83 / 300 = 0.276666667
displayScalePxPerVirtualMm = 45.180723
actualDisplayWidthMm = 50.000000
```

## Endpoint starts

`startDefinitionMode` is now `Endpoint`.

- `LowStart`: `controlU = 1.0`, `R_ref = R_ref_max`
- `HighStart`: `controlU = 0.0`, `R_ref = R_ref_min`

`ResetForStartType(...)` is still called before each trial start, so previous response values do not carry into the next trial.

## CSV columns added

The existing CSV columns were preserved. The following WTheta/reference/runtime values were appended:

- `stimulusWidthMm`
- `thetaMaxRad`
- `thetaMaxDeg`
- `halfStimulusWidthMm`
- `derivedRadiusMm`
- `derivedHeightMm`
- `derivedCurvaturePerMm`
- `targetDisplayWidthMm`
- `autoComputeDisplayScaleFromTargetWidth`
- `actualDisplayWidthMm`
- `finalControlU`
- `presetName`
- `requestedPointRate`
- `actualEnqueueRate`
- `resendStaticEveryLoop`
- `virtualContactX`
- `alpha`
- `phi`
- `pressureNorm`
- `amp`

Earlier appended reference columns such as `startDefinitionMode`, `initialControlU`, `adjustmentMode`, and ExponentialControl parameters remain.

## Verification performed

- Read the WTheta reference scripts listed above.
- Confirmed the W/theta design gives 48 trials.
- Checked the target-width calculation:

```text
displayScalePxPerVirtualMm = 45.180723
actualDisplayWidthMm = 50.000000
```

- Ran `git diff --check` on `Assets/Scenes/Experiment1_OneCurveCurvature` and `docs/codex-runs`.

Attempted `dotnet build Assembly-CSharp.csproj --no-restore`, but this machine has no .NET SDK available, so a C# compile check could not be completed outside Unity.

## Unity manual verification

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`.
2. Confirm there are no compile errors.
3. Enter Play mode.
4. Confirm total trials show `48`.
5. Confirm the condition table includes W = `10`, `30`, `50` mm.
6. Confirm theta levels are `22.5`, `45.0`, `67.5`, `90.0` deg.
7. Confirm `LowStart` starts at `controlU = 1.0` and `R_ref = R_ref_max`.
8. Confirm `HighStart` starts at `controlU = 0.0` and `R_ref = R_ref_min`.
9. Confirm previous trial `R_ref/controlU` values do not carry over.
10. Confirm Participant mode hides calibration/debug/condition details.
11. Confirm the reference arc visual width is physically 50 mm after calibration.
12. Confirm Up/Down short press and hold match the tuning behavior.
13. Confirm Position method uses WTheta virtual-contact focus position.
14. Confirm Strength method uses WTheta pressure modulation.
15. Confirm NoAwait500Hz settings are active.
16. Confirm `actualLoopRate`, `actualEnqueueRate`, and `effectiveLmFrequencyHz` appear in the CSV.
17. Confirm Enter saves CSV, Esc aborts, and Tab toggles view mode.
18. Confirm existing 1Curve / 2Curves scenes were not modified.

## Remaining uncertainty

- Unity compile and Play-mode behavior were not verified in the editor here.
- No hardware AUTD timing was measured; enqueue/loop rates are software-side diagnostics only.
- The shared `Experiment1ReferenceCurveController.cs` also supports `ReferenceCurveTuning`, so Unity should be opened to confirm both scenes deserialize the added enum/value fields as expected.
