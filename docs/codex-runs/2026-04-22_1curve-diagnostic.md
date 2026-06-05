# 1Curve Diagnostic Scene Addition

## Summary
- Added a diagnostic scene by duplicating `Assets/Scenes/1Curve/1Curve.unity` into `Assets/Scenes/1Curve/Diagnostic/1Curve_Diagnostic.unity`.
- Added a duplicated diagnostic AUTD controller and finger controller so the production `1Curve` scene and scripts remain untouched.
- Kept the original serialized `Frequency`, `PointsPerCycle`, `LMRadius`, and scene references from the duplicated scene, then extended the diagnostic controller with preset switching, fixed-center input, theta-mode switching, silencer switching, visualizer separation, on-screen diagnostics, and CSV/ring-buffer logging.

## Edited Files
- `Assets/Scenes/1Curve/Diagnostic/1Curve_Diagnostic.unity`
  - Duplicated from `Assets/Scenes/1Curve/1Curve.unity`.
  - Only changed the script references so the duplicated scene uses the diagnostic controller scripts.
- `Assets/Scenes/1Curve/Diagnostic/AUTDController1C2D_Diagnostic.cs`
  - Added the diagnostic AUTD controller.
  - Added fixed-center mode, preset A/B/C/D switching, theta mode switching, silencer configuration, center/final position separation, send-rate diagnostics, ceiling warning, ring buffer logging, CSV export, and on-screen debug overlay.
- `Assets/Scenes/1Curve/Diagnostic/FingerController1C2D_Diagnostic.cs`
  - Duplicated the finger controller and retargeted it to the diagnostic AUTD controller type.
- `Assets/Scenes/1Curve/Diagnostic.meta`
  - Added metadata for the new diagnostic folder.
- `Assets/Scenes/1Curve/Diagnostic/1Curve_Diagnostic.unity.meta`
  - Added metadata for the duplicated diagnostic scene.
- `Assets/Scenes/1Curve/Diagnostic/AUTDController1C2D_Diagnostic.cs.meta`
  - Added metadata for the diagnostic AUTD controller script.
- `Assets/Scenes/1Curve/Diagnostic/FingerController1C2D_Diagnostic.cs.meta`
  - Added metadata for the diagnostic finger controller script.

## Reason For Each Change
- Duplicated scene instead of editing the original:
  - Preserves the production `1Curve` scene and its serialized values.
  - Satisfies the requirement that diagnostics start from the real scene file, not a blank scene.
- Duplicated AUTD controller instead of editing the original:
  - Keeps the current production implementation intact.
  - Allows direct diagnostic toggles for:
    - `useFixedFingerX`
    - `fixedFingerX`
    - `resendStaticEveryLoop`
    - `thetaMode`
    - `enableSilencer`
    - `silencerMode`
    - `phaseUs`
    - `intensityUs`
    - `taskCeilingHz`
- Duplicated finger controller instead of editing the original:
  - Avoids changing the production script’s reference type.
  - Keeps the duplicated scene self-contained.
- Added center/final visualizer separation:
  - Existing `focusVisualizer` is now driven by `finalPos`.
  - A runtime clone is created for `centerPos`, so the current LM center and actual send point can both be seen.
- Added ring buffer + CSV export:
  - Ring buffer keeps per-loop logging low-overhead during playback.
  - CSV flushes to `_outputs/1curve-diagnostic/` on stop/quit for offline comparison.

## Send-Call-Rate Estimate
- Formula:
  - `requestedPointRate = Frequency * PointsPerCycle`
  - `requestedSendCallRate = requestedPointRate * (resendStaticEveryLoop ? 2 : 1)`
- With the duplicated scene’s inherited defaults:
  - `Frequency = 15`
  - `PointsPerCycle = 50`
  - `requestedPointRate = 750 Hz`
- Per preset at those defaults:
  - A: `requestedSendCallRate = 1500 Hz`
  - B: `requestedSendCallRate = 750 Hz`
  - C: `requestedSendCallRate = 750 Hz`
  - D: `requestedSendCallRate = 750 Hz`
- Example relevant to the 5 Hz discussion:
  - If `Frequency = 5` and `PointsPerCycle = 50`, then `requestedPointRate = 250 Hz`
  - With `resendStaticEveryLoop = true`, `requestedSendCallRate = 500 Hz`
  - With `resendStaticEveryLoop = false`, `requestedSendCallRate = 250 Hz`

## Manual Verification Steps In Unity
1. Open `Assets/Scenes/1Curve/Diagnostic/1Curve_Diagnostic.unity`.
2. Confirm the scene opened as a duplicate of `1Curve`, not a blank scene.
3. Select the duplicated `AUTD3Controller` object and confirm these inherited values remained from the source scene:
   - `Frequency = 15`
   - `PointsPerCycle = 50`
   - `LMRadius = 0.004`
4. Enter Play mode with preset `A`.
5. Confirm the on-screen diagnostic overlay appears and shows:
   - `requestedPointRate`
   - `requestedSendCallRate`
   - `taskCeilingHz`
   - `actualLoopRate`
   - `inter-loop dt`
   - `lateLoopCount`
   - `centerPos`
   - `finalPos`
   - `amp`
   - `thetaMode`
   - `silencer`
6. Confirm the existing focus sphere follows `finalPos`.
7. Confirm a second runtime marker appears for `centerPos`.
8. Switch preset from `A` to `B`, then `C`, then `D` in the inspector during Play mode and confirm:
   - `useFixedFingerX` stays on
   - `resendStaticEveryLoop` changes as expected
   - `thetaMode` changes as expected
   - `silencerMode` changes as expected
9. Set `useFixedFingerX = false` and confirm finger X now follows mouse input again.
10. Set `taskCeilingHz = 500` and confirm the overlay and Console warn when `requestedSendCallRate` exceeds the ceiling.
11. Stop Play mode and confirm a CSV file appears under `_outputs/1curve-diagnostic/`.
12. Open the CSV and confirm at least these columns are present:
   - `timestamp`
   - `theta`
   - `centerX/Y/Z`
   - `finalX/Y/Z`
   - `amp`
   - `interLoopDtMs`
   - `requestedPointRate`
   - `requestedSendCallRate`

## Remaining Uncertainty
- Unity compilation/runtime has not been executed from this environment, so final validation still needs an in-Editor check.
- `AUTD3Sharp v29` silencer handling was implemented against the installed v29 API surface, but the package only exposes `SilencerTarget.Intensity`/`PulseWidth` semantics indirectly. This implementation follows the package default/helper behavior and uses `target=Intensity`, which should be verified against the intended hardware behavior.
- `FixedUpdateRate` in installed `AUTD3Sharp v29` accepts raw `ushort` values rather than explicit microseconds. The inspector fields are still named `phaseUs`/`intensityUs` per request, but in `FixedUpdateRate` mode they are passed through as raw values and the on-screen summary calls that out.
