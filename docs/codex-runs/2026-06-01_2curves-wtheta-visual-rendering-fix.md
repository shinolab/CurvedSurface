# 2Curves_WTheta Visual Rendering Fix

Date: 2026-06-01

## Edited files

- `Assets/Scenes/2Curves/WTheta/2Curves_WTheta.unity`
  - Changed the scene-level `FingerReal` material references from `FingerReal.mat` to `Finger.mat`.
  - No material assets were edited.
- `Assets/Scenes/2Curves/WTheta/CurveController2C2D_WTheta.cs`
  - Changed only curve mesh rendering so overlapping arcs are clipped at the world center when `Distance < W`.

## Finger visual cause and fix

The visible real finger was transparent because `FingerReal` still referenced `Assets/Materials/FingerReal.mat`, which is the transparent material. The fix uses the opaque `Assets/Materials/Finger.mat` at the scene-object level for both the prefab material override and the added cylinder renderer.

Material handling: overridden in the scene. The renderer was not disabled.

## Curve visual cause and fix

The two convex curve visuals overlapped because both left and right curves always rendered their full arc, even when the projected curve ranges crossed at the center.

The new rendering keeps the existing W/theta-derived radius and width, but clips the local x range for drawing:

- Left curve center: `-Distance / 2`
- Right curve center: `Distance / 2`
- Left visible range: `[-W / 2, min(W / 2, Distance / 2)]`
- Right visible range: `[max(-W / 2, -Distance / 2), W / 2]`

When `Distance >= W`, both curves render as full arcs. When `Distance < W`, the left visual stops at world `x <= 0` and the right visual starts at world `x >= 0`. When `Distance = 0`, the two clipped halves combine into a single-curve-like visual.

The helper samples local x across the visible range, converts it to the convex arc angle with `acos(localX / curveRadius)`, and uses the same radial thickness style as the existing mesh.

## Files intentionally not edited

- `Assets/Scenes/1Curve/WTheta/`
- `Assets/Scenes/2Curves/NoAwaitCompare/`
- `Assets/Scenes/Experiment1/`
- `Assets/Scenes/Experiment2/`
- `Assets/Scenes/2Curves/WTheta/AUTDController2C2D_WTheta.cs`
- `Assets/Scenes/2Curves/WTheta/Manager2C2D_WTheta.cs`
- `Assets/Scenes/2Curves/WTheta/FingerController2C2D_WTheta.cs`
- `Assets/Scenes/2Curves/WTheta/PlaneController2C2D_WTheta.cs`
- `Packages/`
- `ProjectSettings/`
- Material assets under `Assets/Materials/`

## Tactile/send/geometry invariants

No AUTD send behavior, haptic geometry, method logic, keyboard controls, or runtime overlay logic was changed.

Preserved scene values:

- `Frequency = 5`
- `PointsPerCycle = 100`
- `LMRadius = 0.003`
- `thetaMode = SampleIndex`
- `pointSpacingMode = SpatialUniform`
- `resendStaticEveryLoop = false`

Send-call-rate estimate: unchanged from the existing scene, `5 Hz * 100 points = 500 requested LM points/s`.

## Static checks performed

- Confirmed no `m_Script: {fileID: 0}` entries in `2Curves_WTheta.unity`.
- Confirmed `FingerReal` and `FingerVirtual` scene material references now point to `Finger.mat`.
- Confirmed send-related scene values remained unchanged.

Unity was not launched in this environment, so Unity Console and live rendering still need manual verification.

## Manual verification steps

1. Open the Unity project.
2. Open `Assets/Scenes/2Curves/WTheta/2Curves_WTheta.unity`.
3. Confirm the Console has no compile errors.
4. Confirm there are no Missing Script warnings.
5. Play the scene.
6. Confirm the visible finger is opaque and easy to see.
7. Confirm `FingerReal` is using an opaque material in the scene and no material asset was modified.
8. Set or observe `Distance < W`.
9. Confirm the two convex curve visuals do not overlap through the center.
10. Confirm the left curve remains on the left side and the right curve remains on the right side.
11. Set `Distance >= W`.
12. Confirm both curves render full arcs normally.
13. Set `Distance = 0`.
14. Confirm the visual reduces to a single-curve-like combined arc.
15. Confirm the left-side UI layout and runtime overlay are unchanged.
16. Confirm NoAwait settings and tactile output are unchanged.

## Remaining uncertainty

- The visual result has not been verified inside Unity because Unity was not launched from this run.
- Exact material appearance depends on the existing `Finger.mat` shader settings, but no material asset was changed.
