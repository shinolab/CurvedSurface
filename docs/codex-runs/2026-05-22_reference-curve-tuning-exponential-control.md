# ReferenceCurveTuning Exponential Control

## Purpose

Add a continuous exponential adjustment mode to the standalone `ReferenceCurveTuning` scene. The goal is finer control near the high-curvature side (`R_ref` around 2-3 mm) and faster movement toward the flat side (`R_ref` above about 30 mm), without radius-range-specific step tables.

## Modified Files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceCurveController.cs`
  - Added `ExponentialControl` to `Experiment1ReferenceAdjustmentMode`.
- `Assets/Scenes/Experiment1_OneCurveCurvature/ReferenceCurveTuningController.cs`
  - Added `controlU`, exponential mapping, inverse mapping, and ExponentialControl input handling.
  - Kept LogRadius mode for comparison.
  - Added on-screen ExponentialControl values.
  - Added ExponentialControl values to tuning CSV output.
- `Assets/Scenes/Experiment1_OneCurveCurvature/ReferenceCurveTuning.unity`
  - Set tuning default `adjustmentMode` to `ExponentialControl`.
  - Serialized default `exponentialControlBeta`, `singlePressControlStep`, `holdControlStep`, and `controlU`.

No production 1Curve or 2Curves files were edited by this task. The production `Experiment1_OneCurveCurvature.unity` scene was not edited for this pass. `Packages/`, `ProjectSettings/`, and `UserSettings/` were not edited. A pre-existing tracked change remains visible in `Assets/Scenes/1Curve/Manager1C2D.cs`; it was left untouched.

## ExponentialControl Formula

The tuning controller uses a normalized control parameter:

```text
u = 0.0 -> R_ref_min
u = 1.0 -> R_ref_max
```

Mapping from `u` to log-radius position:

```text
f(u) = (exp(beta * u) - 1) / (exp(beta) - 1)
```

Radius:

```text
R_ref = R_ref_min * exp(log(R_ref_max / R_ref_min) * f(u))
```

For `beta` near zero, the code uses `f(u) = u` to avoid division by zero.

## Beta

`exponentialControlBeta` controls how non-uniform the movement is.

- `beta = 0`: approximately uniform log-radius control.
- `beta > 0`: finer radius changes near `R_ref_min`, faster radius changes near `R_ref_max`.

Default:

```text
exponentialControlBeta = 2.5
```

## controlU

`controlU` is the current normalized position on the exponential control curve. It is displayed from `0.0` to `1.0`.

When direct radius shortcuts are used, the controller updates `controlU` from the current radius with:

```text
normalizedLog = log(R_ref / R_ref_min) / log(R_ref_max / R_ref_min)
u = log(1 + normalizedLog * (exp(beta) - 1)) / beta
```

For `beta` near zero, it uses:

```text
u = normalizedLog
```

This keeps `R`, `H`, `M`, and `P` synchronized with the control curve.

## Input Rules

In `ExponentialControl` mode:

- Single Up: `u = u - singlePressControlStep`
- Single Down: `u = u + singlePressControlStep`
- Hold Up: `u = u - holdControlStep`
- Hold Down: `u = u + holdControlStep`
- Clamp: `0.0 <= u <= 1.0`
- Then recompute `R_ref` from the exponential formula.

Defaults:

- `singlePressControlStep = 0.005`
- `holdControlStep = 0.025`
- `keyRepeatDelaySec = 0.35`
- `keyRepeatIntervalSec = 0.05`

## Difference From LogRadius

`LogRadius` mode is retained. It directly multiplies/divides the radius:

- Single Up: `R_ref = R_ref / singlePressStepRatio`
- Single Down: `R_ref = R_ref * singlePressStepRatio`
- Hold Up: `R_ref = R_ref / holdStepRatio`
- Hold Down: `R_ref = R_ref * holdStepRatio`

`ExponentialControl` instead steps `controlU`, then derives `R_ref`. This gives a smooth continuous rule that can be described without range-specific thresholds.

## Added Screen Values

The tuning scene now displays:

- `adjustmentMode`
- `controlU`
- `exponentialControlBeta`
- `singlePressControlStep`
- `holdControlStep`
- `active control step`
- `R_ref virtual mm`
- `R_ref_min`
- `R_ref_max`

Existing calibration, display scale, edge alignment, and save path values are still shown.

## Added CSV Values

The tuning CSV now includes:

- `adjustmentMode`
- `controlU`
- `exponentialControlBeta`
- `singlePressControlStep`
- `holdControlStep`
- `keyRepeatDelaySec`
- `keyRepeatIntervalSec`

The existing saved tuning values are kept.

## Copy Back To Production Later

When applying a selected tuning profile to the production Experiment1 scene, inspect/copy these values:

- `adjustmentMode`
- `referenceRadiusMinMm`
- `referenceRadiusMaxMm`
- `lowStartInitialRadiusMm`
- `highStartInitialRadiusMm`
- `arcHalfWidthMm`
- `arcVerticalAlignment`
- `displayScalePxPerVirtualMm`
- `calibrationBarPx`
- `calibrationBarMeasuredMm`
- `singlePressControlStep`
- `holdControlStep`
- `exponentialControlBeta`
- `keyRepeatDelaySec`
- `keyRepeatIntervalSec`

Note: production Experiment1 input currently uses the trial manager and may need a separate implementation pass before ExponentialControl can be used there.

## Manual Unity Verification

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/ReferenceCurveTuning.unity`.
2. Confirm there are no compile errors.
3. Enter Play Mode.
4. Confirm default `adjustmentMode` is `ExponentialControl`.
5. Confirm `controlU`, `exponentialControlBeta`, `singlePressControlStep`, and `holdControlStep` are displayed.
6. Move to `R_ref` around 2-3 mm and confirm single presses are finer than before.
7. Hold near 2-3 mm and confirm movement is slower/finer than the old hold behavior.
8. Move above about 30 mm and confirm Down hold advances toward the flat side quickly.
9. Increase `exponentialControlBeta` and confirm high-curvature control becomes finer while flat-side movement becomes faster.
10. Set `exponentialControlBeta` near zero and confirm behavior approaches uniform log-radius control.
11. Press `R`, `H`, `M`, and `P`; confirm `controlU` updates consistently with the displayed `R_ref`.
12. Confirm Up decreases `R_ref` and increases curvature.
13. Confirm Down increases `R_ref` and decreases curvature.
14. Press `S` and confirm the CSV includes the new ExponentialControl values.
15. Confirm the production Experiment1 scene, existing 1Curve scenes, and 2Curves scenes were not changed by this task.

## Send-Call-Rate Estimate

Not applicable. This tuning scene does not use AUTD and does not change send logic.

## Remaining Uncertainty

- Unity Editor Play Mode was not run inside Codex for this pass, so final compile and interaction verification must be done in Unity.
- The selected `beta`, `singlePressControlStep`, and `holdControlStep` still need empirical tuning with the target display and participant workflow.
