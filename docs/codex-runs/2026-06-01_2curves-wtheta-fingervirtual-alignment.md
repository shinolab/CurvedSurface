# 2Curves_WTheta FingerVirtual Alignment Fix

Date: 2026-06-01

## Edited files

- `Assets/Scenes/2Curves/WTheta/FingerController2C2D_WTheta.cs`
  - Replaced the virtual finger height calculation with an explicit W/theta convex contact-point plus surface-normal calculation.
  - Added visual-only renderer-center alignment for the `FingerVirtual` child renderer.
- `docs/codex-runs/2026-06-01_2curves-wtheta-fingervirtual-alignment.md`
  - This report.

`Assets/Scenes/2Curves/WTheta/2Curves_WTheta.unity` was inspected for FingerCylinder state but was not edited for this run.

## Root cause analysis

The likely primary cause was the child renderer/pivot offset: `FingerVirtual` is positioned by its parent transform, but the visible `FingerCylinder` is a child with a non-zero local position and rotation, so the visible renderer center can differ from the mathematical parent origin.

There was also formula ambiguity in the previous visual calculation because it used `localFingerX` directly in a circle with radius `curveRadius + fingerRadius`. The new calculation uses the selected curve contact point `localSurfaceX` and the convex surface normal explicitly, which matches the W/theta parameterization more clearly.

Main cause classification: both were addressed, with child renderer/pivot offset treated as the main visible alignment issue.

## Finger-center formula

For the active convex region:

```text
curveCircleCenterX = curveCenterX
curveCircleCenterY = planeYZ.y + curveHeightDepth - curveRadius
localSurfaceX = clamp(CurrentLocalSurfaceX, -W / 2, W / 2)
surfaceLocalY = sqrt(max(0, curveRadius^2 - localSurfaceX^2))

surfaceWorldX = curveCircleCenterX + localSurfaceX
surfaceWorldY = curveCircleCenterY + surfaceLocalY

normalX = localSurfaceX / curveRadius
normalY = surfaceLocalY / curveRadius

centerX = surfaceWorldX + fingerRadius * normalX
centerY = surfaceWorldY + fingerRadius * normalY
centerX = CurrentFingerX
```

The final `centerX = CurrentFingerX` keeps the visual x coordinate tied to the same current finger x used by the scene and avoids tiny numerical drift from the alpha relationship.

For inactive / plane regions:

```text
center = (CurrentFingerX, planeYZ.y + fingerRadius, VisualZ)
```

## Renderer-center alignment

The script now caches a preferred renderer under `FingerVirtual`, preferring an active enabled child named `FingerCylinder`.

After placing the parent at the computed expected center, it reads `renderer.bounds.center`, computes:

```text
delta = expectedCenter - renderer.bounds.center
delta.z = 0
FingerVirtual.transform.position += delta
```

This is visual-only alignment. It does not write to AUTD state, finger input, haptic focus positions, or manager geometry values.

## Scene-level FingerCylinder state

Inspected state in `2Curves_WTheta.unity`:

- `FingerVirtual` has an active child named `FingerCylinder`.
- `FingerVirtual/FingerCylinder` uses `Assets/Materials/Finger.mat` via GUID `4020b635bf6c8a94c9ff9b36bde6bc94`.
- `FingerVirtual/FingerCylinder` local position is non-zero: approximately `(0.001, 0.0005, 0.0232)`.
- `FingerVirtual/FingerCylinder` has a non-identity local rotation.
- No scene-level transform reset was performed.

## Files intentionally not edited

- `Assets/Scenes/2Curves/WTheta/2Curves_WTheta.unity`
- `Assets/Scenes/2Curves/WTheta/AUTDController2C2D_WTheta.cs`
- `Assets/Scenes/2Curves/WTheta/Manager2C2D_WTheta.cs`
- `Assets/Scenes/2Curves/WTheta/CurveController2C2D_WTheta.cs`
- `Assets/Scenes/2Curves/WTheta/PlaneController2C2D_WTheta.cs`
- `Assets/Scenes/1Curve/WTheta/`
- Experiment 1 scenes
- Experiment 2 scenes
- `Packages/`
- `ProjectSettings/`
- Material assets

## Tactile/send/geometry confirmation

No AUTD send behavior, NoAwait behavior, W/theta manager formulas, selected curve logic, Position Method, Strength Method, CurveDistance controls, curve clipping, plane visual, UI layout, or runtime overlay diagnostics were changed.

Static scene values remained:

- `sendMode = 1` / NoAwaitFireAndForget
- `Frequency = 5`
- `PointsPerCycle = 100`
- `LMRadius = 0.003`
- `thetaMode = 1` / SampleIndex
- `pointSpacingMode = 1` / SpatialUniform
- `resendStaticEveryLoop = 0`

Send-call-rate estimate: unchanged at `5 Hz * 100 points = 500 requested LM points/s`.

## Static checks performed

- Confirmed no `m_Script: {fileID: 0}` entries in `2Curves_WTheta.unity`.
- Confirmed no remaining `FingerReal.mat` GUID references in `2Curves_WTheta.unity`.
- Confirmed send-related serialized values in `2Curves_WTheta.unity` remained unchanged.

Unity was not launched from this run, so live Console and visual behavior still require manual verification.

## Manual verification steps

1. Open the Unity project.
2. Open `Assets/Scenes/2Curves/WTheta/2Curves_WTheta.unity`.
3. Confirm the Console has no compile errors.
4. Confirm there is no Missing Script.
5. Play the scene.
6. Confirm `FingerVirtual`'s opaque `FingerCylinder` is visible.
7. Test `W = 30 mm`, `theta_max = 90°`, `Distance = 30 mm`.
8. Confirm the finger looks correctly positioned.
9. Test `W = 50 mm`, `theta_max = 70°`, `Distance = 23 mm`.
10. Move the finger over the convex surface and confirm it does not visually float above the curve.
11. Press Left/Right to vary W above and below 30 mm and confirm finger height remains visually consistent.
12. Press Up/Down to vary `theta_max` and confirm finger height remains visually consistent.
13. Press A/D to vary Distance and confirm finger height remains visually consistent while curve clipping still works.
14. Confirm tactile output still feels unchanged.
15. Confirm NoAwait500Hz settings are unchanged.

## Remaining uncertainty

- Unity was not launched in this environment, so the visual contact quality still needs Play Mode verification.
- `Renderer.bounds.center` aligns the visible renderer bounds center, which should resolve the observed offset, but the final perceived contact can still depend on camera angle, mesh shape, and the existing cylinder rotation.
