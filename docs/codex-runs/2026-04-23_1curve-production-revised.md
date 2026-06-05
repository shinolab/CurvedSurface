# 1Curve Production Revised

## Summary
- Added a duplicated production-style `1Curve` scene and controller without touching the existing production `1Curve`.
- Kept the existing finger-input and center-position geometry flow.
- Switched the LM generation to the revised baseline:
  - `thetaMode = SampleIndex`
  - `pointSpacingMode = SpatialUniform`
  - `resendStaticEveryLoop = false`

## Edited Files
- `Assets/Scenes/1Curve/Revised/1Curve_Revised.unity`
  - Duplicated from the original `1Curve.unity` and repointed to the revised scripts.
  - Updated the duplicated controller defaults to the revised baseline values.
- `Assets/Scenes/1Curve/Revised/1Curve_Revised.unity.meta`
  - Added scene meta for the new duplicated scene.
- `Assets/Scenes/1Curve/Revised/AUTDController1C2D_Revised.cs`
  - Added the revised production controller.
- `Assets/Scenes/1Curve/Revised/AUTDController1C2D_Revised.cs.meta`
  - Added script meta.
- `Assets/Scenes/1Curve/Revised/FingerController1C2D_Revised.cs`
  - Added the revised finger visual controller so the duplicated scene can reference the revised AUTD controller type.
- `Assets/Scenes/1Curve/Revised/FingerController1C2D_Revised.cs.meta`
  - Added script meta.
- `Assets/Scenes/1Curve/Revised.meta`
  - Added folder meta.
- `docs/codex-runs/2026-04-23_1curve-production-revised.md`
  - Added this run report.

## Revised Scene / Script Names
- Scene
  - `Assets/Scenes/1Curve/Revised/1Curve_Revised.unity`
- Controller
  - `Assets/Scenes/1Curve/Revised/AUTDController1C2D_Revised.cs`
- Finger visual controller
  - `Assets/Scenes/1Curve/Revised/FingerController1C2D_Revised.cs`

## What Was Kept From Existing 1Curve
- The duplicated scene starts from the original `1Curve.unity` serialized setup.
- The finger input flow remains the same:
  - `Update()`
  - `Input.mousePosition.x`
  - `touchFrameWidth`
  - `gap`
  - `currentFingerX`
- The center-position geometry remains the same:
  - finger X
  - manager geometry
  - center focus position
  - optional strength scaling depending on `FlagLM`
- The finger visual objects still follow the same visual geometry logic as the original finger controller.

## What Changed
- The LM phase progression default is now `SampleIndex`.
- The LM offset default is now `SpatialUniform`.
- Static modulation resend default is now disabled.
- The focus visualizer now follows the actual `finalPos` instead of the center-only position.
- The revised controller exposes:
  - `Frequency`
  - `PointsPerCycle`
  - `LMRadius`
  - `thetaMode`
  - `pointSpacingMode`
  - `resendStaticEveryLoop`
  - `useFixedFingerX`
  - `fixedFingerX`
  - `touchFrameWidth`
  - `showRuntimeInfo`

## Revised Flow
1. `Update()` reads the current finger X from mouse position, unless `useFixedFingerX` is enabled.
2. Existing `1Curve` position geometry converts finger X into `centerPos`.
3. The haptic loop advances the LM phase with `SampleIndex` by default.
4. `SpatialUniform` converts that phase into the line-motion offset using the path:
   - `0 -> +R -> 0 -> -R -> 0`
5. `finalPos = centerPos + lmOffsetZ`.
6. `Static(255)` is not resent every point unless the inspector option is explicitly re-enabled.

## Default Values
- `Frequency = 4`
- `PointsPerCycle = 16`
- `LMRadius = 0.003`
- `thetaMode = SampleIndex`
- `pointSpacingMode = SpatialUniform`
- `resendStaticEveryLoop = false`
- `useFixedFingerX = false`
- `fixedFingerX = 0.0`

## Send-Call-Rate Estimate
- With the revised default baseline:
  - `requestedPointRate = 4 * 16 = 64 Hz`
  - `requestedSendCallRate` is steady-state about `64 send/s`
  - because `resendStaticEveryLoop = false`
- Static sends can still happen on state transitions:
  - entering active output
  - dropping to zero output

## Manual Verification Steps In Unity
1. Open `Assets/Scenes/1Curve/Revised/1Curve_Revised.unity`.
2. Confirm the scene uses:
   - `AUTDController1C2D_Revised`
   - `FingerController1C2D_Revised`
3. Confirm the duplicated controller defaults are:
   - `Frequency = 4`
   - `PointsPerCycle = 16`
   - `LMRadius = 0.003`
   - `thetaMode = SampleIndex`
   - `pointSpacingMode = SpatialUniform`
   - `resendStaticEveryLoop = false`
4. Play the scene and move the mouse horizontally.
5. Confirm finger visual movement still follows the existing finger input behavior.
6. Confirm the focus visualizer follows the revised `finalPos`.
7. Change `Frequency`, `PointsPerCycle`, and `LMRadius` in the inspector during Play mode and confirm the haptic behavior responds.
8. Optionally enable `showRuntimeInfo` and confirm the lightweight overlay shows:
   - current main parameters
   - requested point rate
   - actual loop rate
   - effective LM frequency

## Remaining Uncertainty
- Unity compile/runtime was not executed from this environment, so final validation still needs an in-Editor run.
- The revised scene is duplicated from the original YAML and manually repointed to new scripts; Unity should preserve the serialized references, but this still needs one load check in the Editor.
- The revised controller keeps `thetaMode` and `resendStaticEveryLoop` inspector-visible for flexibility, even though the intended default baseline is fixed to `SampleIndex + SpatialUniform + no static resend`.
