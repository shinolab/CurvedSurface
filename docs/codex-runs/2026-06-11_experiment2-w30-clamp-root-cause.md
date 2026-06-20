# Experiment2 W30 Clamp Root Cause

Date: 2026-06-11

## Request

Identify why the new 8-condition Experiment2 scene records W=30 mm but produces a shorter finger movement width than the manually configured `2Curves/WTheta` scene.

## Edited files

- `CurvedSurface/docs/codex-runs/2026-06-11_experiment2-w30-clamp-root-cause.md`

## Reason for change

Record the root-cause analysis. No experiment code or scene asset was changed in this diagnostic step.

## Root cause

`Experiment2ToHManager2C2D` still has `widthMaxMm = 15.0f`.

When the 8-condition randomization passes `stimulusWidthMm = 30`, the manager receives the requested value but then clamps it in `CalculateDerivedGeometry()`:

```csharp
stimulusWidthMm = Mathf.Clamp(stimulusWidthMm, minWidth, maxWidth);
```

Because `maxWidth = widthMaxMm = 15`, the actual geometry used by the haptic calculation becomes W=15 mm, not W=30 mm.

The 8-condition scene also serializes the same limit:

```text
widthMaxMm: 15
```

By contrast, the reference `2Curves/WTheta` scene serializes:

```text
widthMaxMm: 80
stimulusWidthM: 0.03
```

Therefore, the reference scene can actually run W=30 mm, but the new experiment scene silently clamps W=30 mm to W=15 mm.

## Why the CSV looked correct

The double-staircase Trial rows log `_activeCondition.StimulusWidthMm`, which is the requested value loaded from the randomization CSV. They do not log the manager's post-clamp effective width.

Thus, the CSV can show:

```text
conditionId = W30_T45
stimulusWidthMm = 30
```

while the haptic manager actually uses:

```text
manager.StimulusWidthMm = 15
```

## Numeric check

With the 8-condition scene's `fingerRadiusM = 0.0078`, the expected active finger travel width is:

```text
actualFingerTravelWidth = W + 2 * fingerRadius * sin(theta)
```

If W=30 is clamped to W=15, the active finger travel width is 15 mm shorter for the same theta.

| theta | WTheta W=30 actual travel [mm] | Experiment clamped W=15 actual travel [mm] | Difference [mm] |
| ---: | ---: | ---: | ---: |
| 25° | 36.593 | 21.593 | 15.000 |
| 45° | 41.031 | 26.031 | 15.000 |
| 65° | 44.138 | 29.138 | 15.000 |
| 85° | 45.541 | 30.541 | 15.000 |

This matches the observed shorter movement width directionally and is large enough to be noticed manually.

## Files inspected

- `CurvedSurface/Assets/Scenes/Experiment2_ToH/Experiment2ToHManager2C2D.cs`
- `CurvedSurface/Assets/Scenes/Experiment2_ToH_4Theta_2Width_DoubleStaircase/Experiment2_ToH_4Theta_2Width_DoubleStaircase.unity`
- `CurvedSurface/Assets/Scenes/2Curves/WTheta/Manager2C2D_WTheta.cs`
- `CurvedSurface/Assets/Scenes/2Curves/WTheta/2Curves_WTheta.unity`
- `CurvedSurface/Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2ToHDoubleStaircaseTrialManager.cs`

## Manual verification steps in Unity

1. Open the 8-condition scene.
2. Run a condition such as `W30_T45`.
3. In debug, compare the requested condition line with `appliedHaptic`.
4. Before fixing, `appliedHaptic` should show W=15.0 mm even when the condition line shows W=30.0 mm.
5. Compare `actualFingerTravelWidth` in the AUTD debug text with `2Curves/WTheta`; it should be about 15 mm shorter for the same theta.

## Send-call-rate estimate

The send-call-rate logic was not involved in this error. Expected requested/enqueued point sequence remains about 500 points/s while stimulus is active.

## Remaining uncertainty

The root cause is identified from code and serialized scene values. Unity was not launched during this diagnostic step, so Play Mode confirmation still needs to be performed after applying the fix.

## Suggested fix

1. Raise the Experiment2 manager's width limit to at least 30 mm.
2. Update the serialized `widthMaxMm` in the 8-condition scene from 15 to 30 or 80.
3. Add a warning or hard validation when a randomization width is outside the manager's allowed range.
4. Log both requested and applied width, or change Trial row `stimulusWidthMm` to reflect the applied haptic width after clamping.
