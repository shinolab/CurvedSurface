# ReferenceCurveTuning Semicircle Range

## Purpose

Update `ReferenceCurveTuning` so the maximum-curvature end can include an almost semicircular edge-aligned reference arc while keeping the current ExponentialControl behavior unchanged.

## Modified Files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceCurveController.cs`
  - Added `EffectiveArcHalfWidthOverCurrentRadius`.
  - Added `IsArcHalfWidthClamped`.
- `Assets/Scenes/Experiment1_OneCurveCurvature/ReferenceCurveTuningController.cs`
  - Displays effective arc half-width ratio and clamp status.
  - Saves effective arc half-width values and clamp settings to tuning CSV.
- `Assets/Scenes/Experiment1_OneCurveCurvature/ReferenceCurveTuning.unity`
  - Updated the tuning scene default `arcHalfWidthMm` from `1.8` to `2.0`.

No production 1Curve or 2Curves files were edited by this task. The production `Experiment1_OneCurveCurvature.unity` scene was not edited. `Packages/`, `ProjectSettings/`, and `UserSettings/` were not edited. A pre-existing tracked change remains visible in `Assets/Scenes/1Curve/Manager1C2D.cs`; it was left untouched.

## Semicircle Range Values

ReferenceCurveTuning defaults now use:

- `R_ref_min = 2.0 mm`
- `arcHalfWidth = 2.0 mm`
- `clampArcHalfWidthToRadius = true`

At the minimum radius:

```text
arcHalfWidth / R_ref_min = 2.0 / 2.0 = 1.0
```

The actual drawn half-width is clamped to `R_ref * 0.999`, so at `R_ref = 2.0 mm`:

```text
effectiveArcHalfWidth = 1.998 mm
effectiveArcHalfWidth / R_ref = 0.999
```

This keeps the square-root expression valid while visually approaching a semicircle.

## Clamp Behavior

The existing clamp behavior is kept:

```text
effectiveArcHalfWidth = min(arcHalfWidth, R_ref * 0.999)
```

when `clampArcHalfWidthToRadius` is enabled. This prevents `arcHalfWidth > R_ref` from making `sqrt(R_ref^2 - x^2)` invalid.

## Added Screen Values

The tuning overlay now shows:

- `effective arcHalfWidth`
- `effectiveArcHalfWidth / R_ref`
- `isArcHalfWidthClamped`

Existing `arcHalfWidth / R_ref` and `clampArcHalfWidthToRadius` displays are kept.

## Added CSV Values

The tuning CSV now includes:

- `effectiveArcHalfWidth`
- `effectiveArcHalfWidth_over_R_ref`
- `clampArcHalfWidthToRadius`
- `isArcHalfWidthClamped`

Existing columns including `arcHalfWidth`, `current_R_ref_virtual`, and `arcHalfWidth_over_R_ref` are kept.

## Copy Back To Production Later

If this semicircle range is selected for production, copy these values from the tuning scene:

- `referenceRadiusMinMm = 2.0`
- `arcHalfWidthMm = 2.0`
- `clampArcHalfWidthToRadius = true`
- Keep the selected ExponentialControl values from tuning if that mode is adopted in production.

The production Experiment1 input path still needs its own implementation pass before ExponentialControl values are applied there.

## Manual Unity Verification

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/ReferenceCurveTuning.unity`.
2. Confirm there are no compile errors.
3. Enter Play Mode.
4. Confirm default `adjustmentMode` remains `ExponentialControl`.
5. Press `M` and confirm the arc is near semicircular.
6. Confirm `effectiveArcHalfWidth / R_ref` is close to `1.0` at maximum curvature.
7. Press UpArrow toward maximum curvature and confirm the arc approaches a semicircle.
8. Press DownArrow and confirm the lower-curvature/flat-side behavior still works.
9. Press `S` and confirm the CSV contains the effective arc half-width and clamp fields.
10. Confirm the production Experiment1 scene, existing 1Curve scenes, and 2Curves scenes were not changed by this task.

## Send-Call-Rate Estimate

Not applicable. This tuning scene does not use AUTD and does not change send logic.

## Remaining Uncertainty

- Unity Editor Play Mode was not run inside Codex for this pass, so visual semicircle appearance and compile status must be confirmed in Unity.
- The exact perceptual upper curvature limit still needs final selection after viewing on the target display.
