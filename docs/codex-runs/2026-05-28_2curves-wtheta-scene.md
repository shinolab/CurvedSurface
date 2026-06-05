# 2Curves WTheta Scene

Date: 2026-05-28

## Created files

- `Assets/Scenes/2Curves/WTheta.meta`
- `Assets/Scenes/2Curves/WTheta/2Curves_WTheta.unity`
- `Assets/Scenes/2Curves/WTheta/2Curves_WTheta.unity.meta`
- `Assets/Scenes/2Curves/WTheta/Manager2C2D_WTheta.cs`
- `Assets/Scenes/2Curves/WTheta/Manager2C2D_WTheta.cs.meta`
- `Assets/Scenes/2Curves/WTheta/AUTDController2C2D_WTheta.cs`
- `Assets/Scenes/2Curves/WTheta/AUTDController2C2D_WTheta.cs.meta`
- `Assets/Scenes/2Curves/WTheta/FingerController2C2D_WTheta.cs`
- `Assets/Scenes/2Curves/WTheta/FingerController2C2D_WTheta.cs.meta`
- `Assets/Scenes/2Curves/WTheta/CurveController2C2D_WTheta.cs`
- `Assets/Scenes/2Curves/WTheta/CurveController2C2D_WTheta.cs.meta`
- `Assets/Scenes/2Curves/WTheta/PlaneController2C2D_WTheta.cs`
- `Assets/Scenes/2Curves/WTheta/PlaneController2C2D_WTheta.cs.meta`

## Edited files

- Only the new `Assets/Scenes/2Curves/WTheta/` files above were edited.
- This report was added under `docs/codex-runs/`.

## Files intentionally not edited

- `Assets/Scenes/1Curve/WTheta/1Curve_WTheta.unity`
- `Assets/Scenes/1Curve/WTheta/*.cs`
- `Assets/Scenes/Experiment1/`
- `Assets/Scenes/Experiment2/`
- `Assets/Scenes/2Curves/NoAwaitCompare/`
- `Packages/`
- `ProjectSettings/`
- `Library/`, `Temp/`, `Logs/`, `obj/`, `UserSettings/`

## Base files used

- `Assets/Scenes/1Curve/WTheta/1Curve_WTheta.unity`
- `Assets/Scenes/1Curve/WTheta/Manager1C2D_WTheta.cs`
- `Assets/Scenes/1Curve/WTheta/AUTDController1C2D_WTheta.cs`
- `Assets/Scenes/1Curve/WTheta/FingerController1C2D_WTheta.cs`
- `Assets/Scenes/1Curve/WTheta/CurveController1C2D_WTheta.cs`
- `Assets/Scenes/1Curve/WTheta/PlaneController1C2D_WTheta.cs`

## Old 2Curves inspection

- The old/reference 2Curves implementations were not used as source code.
- I only listed available files to confirm the optional references existed; no old 2Curves scripts were copied or ported.

## Geometry summary

- The scene uses two convex W/theta curves.
- Left curve center: `-curveDistanceM * 0.5f`
- Right curve center: `curveDistanceM * 0.5f`
- Active curve selection uses current finger x:
  `fingerX <= 0.0f ? left : right`
- Local curve coordinates:
  `localFingerX = fingerX - curveCenterX`
  `localSurfaceX = alpha * localFingerX`
  `surfaceX = curveCenterX + localSurfaceX`
- Active condition:
  `Mathf.Abs(localSurfaceX) <= halfStimulusWidth`
- `Delay` remains as the compatibility property name for the W/theta alpha coefficient.

## W/theta derived values

- `halfStimulusWidth = W / 2`
- `thetaMaxRad = thetaMaxDeg * Mathf.Deg2Rad`
- `curveRadius = halfStimulusWidth / Mathf.Sin(thetaMaxRad)`
- `curveHeightDepth = halfStimulusWidth * Mathf.Tan(thetaMaxRad / 2)`
- `alpha = halfStimulusWidth / (halfStimulusWidth + fingerRadius * Mathf.Sin(thetaMaxRad))`
- `actualFingerTravelWidth = 2 * (halfStimulusWidth + fingerRadius * Mathf.Sin(thetaMaxRad))`

## Position Method

- Active focus center:
  `relX = fingerX - surfaceX`
  `focusY = fingerRadius - sqrt(max(0, fingerRadius^2 - relX^2))`
  `centerPos = new Vector3(surfaceX, focusY, 0.0f) + planeYZ`
- Amplitude while active: `amp = 1.0f`

## Strength Method

- Active focus center:
  `centerPos = new Vector3(fingerX, 0.0f, 0.0f) + planeYZ`
- Strength angle:
  `phi = asin(clamp(localSurfaceX / curveRadius, -1, 1))`
  `pAngle = clamp01(1 - abs(phi) / thetaMaxRad)`
  `amp = sqrt(pAngle)`
- Strength uses local surface x for symmetric left/right behavior and keeps focus x at current finger x.

## Keyboard controls

- `Alpha0` / `Keypad0`: toggle Position / Strength only
- `LeftArrow` / `RightArrow`: decrease / increase W
- `DownArrow` / `UpArrow`: decrease / increase `theta_max`
- `A` / `D`: decrease / increase CurveDistance

## Send / LM invariants preserved

- AUTD v29 / TwinCAT initialization copied from revised 1Curve WTheta.
- `NoAwaitFireAndForget` remains the default send mode.
- Focus sends still use the copied `Task.Run(() => _autd?.Send(focus))` fire-and-forget path.
- No `SendAsync`, Holo, GainSTM, FociSTM, or multi-focus path was introduced.
- `Static(255)` is not sent at every LM sample unless `resendStaticEveryLoop` is manually enabled.
- `Frequency = 5`, `PointsPerCycle = 100`, `LMRadius = 0.003`, `thetaMode = SampleIndex`, `pointSpacingMode = SpatialUniform`, and `resendStaticEveryLoop = false` were preserved.
- Estimated active focus enqueue rate at defaults: `5 Hz * 100 points = 500 focus sends/sec`, plus Static only on activation/deactivation or if the debug resend flag is enabled.

## Scene wiring notes

- `2Curves_WTheta.unity` was copied from `1Curve_WTheta.unity`.
- The copied scene now references:
  - `Manager2C2D_WTheta`
  - `AUTDController2C2D_WTheta`
  - `FingerController2C2D_WTheta`
  - `CurveController2C2D_WTheta`
  - `PlaneController2C2D_WTheta`
- The copied scene still contains 12 `AUTD3Device` script references from the 1Curve WTheta scene.
- Camera, UI canvas, focus visualizer, and existing scene structure were preserved.
- A separate `TextDistance` object was not added; distance is shown in the manager status text and runtime overlay.

## Verification performed

- Confirmed all new Unity `.meta` GUIDs are unique within `.meta` files.
- Confirmed the copied scene no longer references the original 1Curve WTheta script GUIDs.
- Confirmed the copied scene has no `m_Script: {fileID: 0}` Missing Script markers.
- Confirmed no old mixed/concave/multifocus/send-async API strings exist in the new WTheta scripts.
- Confirmed the copied scene contains 12 `AUTD3Device` script references.
- A direct `dotnet build` was not possible because no .NET SDK is installed in the shell environment.
- I did not run Unity batchmode because that would write to `Library`/`Logs`, which this task explicitly forbids.

## Manual verification steps in Unity

1. Open the Unity project.
2. Open `Assets/Scenes/2Curves/WTheta/2Curves_WTheta.unity`.
3. Confirm Console has no compile errors.
4. Confirm no Missing Script.
5. Confirm Manager / AUTDController / FingerController / CurveController / PlaneController use `2C2D_WTheta` scripts.
6. Confirm AUTD device objects remain in the copied scene.
7. Confirm Inspector default values:
   - W same as revised 1Curve WTheta, expected 30 mm
   - `theta_max` same as revised 1Curve WTheta, expected 45 deg
   - CurveDistance = 30 mm
   - sendMode = NoAwaitFireAndForget
   - Frequency = 5
   - PointsPerCycle = 100
   - LMRadius = 0.003
   - thetaMode = SampleIndex
   - pointSpacingMode = SpatialUniform
   - resendStaticEveryLoop = false
8. Play scene.
9. Confirm overlay says `Scene: 2Curves_WTheta`.
10. Move mouse/finger left of center and confirm selectedCurveCenterX is `-Distance/2`.
11. Move mouse/finger right of center and confirm selectedCurveCenterX is `+Distance/2`.
12. Press A/D and confirm Distance changes and the curve visual moves closer/farther.
13. Press Left/Right and confirm W changes and curve visual width changes.
14. Press Up/Down and confirm `theta_max`, derived `r_c`, and derived `h` change.
15. Press Alpha0 and confirm method toggles Position / Strength only.
16. In Position, confirm `centerPos.x` follows `surfaceX` and amp is 1 while active.
17. In Strength, confirm `centerPos.x` equals `currentFingerX`, `centerPos.y` equals `planeYZ.y`, and amp changes with `localSurfaceX`.
18. Set CurveDistance = 0 and confirm behavior reduces to revised 1Curve WTheta.
19. Confirm Static is not sent every LM point.
20. Confirm original `1Curve_WTheta` scene still opens and was not changed.
21. Confirm Experiment 1 and Experiment 2 scenes were not changed.

## Remaining uncertainty

- Unity compile and play-mode behavior must still be verified in the Unity Editor because the shell environment does not provide a normal Unity compile check without touching forbidden generated folders.
- The separate `textDistance` field is available but unassigned in the copied scene; Distance is still shown through existing status text and the runtime overlay.
- Overlapping arcs are rendered as two full convex arcs when Distance < W; no clipping optimization was added.
