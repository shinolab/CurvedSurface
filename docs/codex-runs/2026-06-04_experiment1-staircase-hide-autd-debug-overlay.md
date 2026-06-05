# Experiment1 Staircase Hide AUTD Debug Overlay

## Summary

Prepared `Experiment1_OneCurveCurvature_Staircase` for experiment runs by hiding the AUTD debug overlay by default while preserving the previously verified `NoAwait500Hz + LatestOnlySingleSender` haptic send path.

Unity batchmode compile succeeded. Log:
`_outputs/unity-compile-experiment1-staircase-hide-autd-debug-overlay.log`

## What was kept

- NoAwait500Hz
- LatestOnlySingleSender
- Staircase trial flow
- response logging
- CSV response schema
- condition generation
- reference curve UI

## What was changed

- `showRuntimeInfo` is now serialized as `false` in the Staircase scene, so the large runtime overlay is hidden by default.
- Added `enableSendDiagnostics` to the AUTD controller, defaulting to `false`.
- Fault counters still increment internally, but detailed fault message capture now runs only when `enableSendDiagnostics` is true.
- `actualSendSuccessRate` calculation runs only when diagnostics are enabled or the runtime overlay is visible.
- `overwrittenFocusSends` display-oriented counting runs only when diagnostics are enabled or the runtime overlay is visible.
- Runtime overlay can still be restored from the Inspector by setting `showRuntimeInfo` to true.

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature/AUTDController1C2D_Experiment1.cs`
  - Added the `enableSendDiagnostics` serialized flag.
  - Gated heavier diagnostic detail capture and display-oriented rate/count calculations.
  - Kept `LatestOnlySingleSender` and `TaskRunPerPoint` send logic intact.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase.unity`
  - Changed `showRuntimeInfo` from `1` to `0`.
  - Added `enableSendDiagnostics: 0`.
  - Preserved `preset: 1`, `sendMode: 1`, `noAwaitBackend: 1`, `Frequency: 5`, `PointsPerCycle: 100`, `LMRadius: 0.003`, `thetaMode: 1`, `pointSpacingMode: 1`, `resendStaticEveryLoop: 0`, and `dropFocusSendsWhenInactive: 1`.

## Manual verification steps

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase.unity`.
2. Confirm there are no Console compile errors.
3. Inspect the AUTD controller values:
   - `Preset = NoAwait500Hz`
   - `SendMode = NoAwaitFireAndForget`
   - `NoAwaitBackend = LatestOnlySingleSender`
   - `Frequency = 5`
   - `PointsPerCycle = 100`
   - `LMRadius = 0.003`
   - `thetaMode = SampleIndex`
   - `pointSpacingMode = SpatialUniform`
   - `resendStaticEveryLoop = false`
   - `dropFocusSendsWhenInactive = true`
   - `showRuntimeInfo = false`
   - `enableSendDiagnostics = false`
4. Enter Play mode and confirm the large upper-left AUTD runtime overlay is not shown by default.
5. Set `showRuntimeInfo = true` in the Inspector and confirm the overlay appears again.
6. Set `enableSendDiagnostics = true` only when detailed send fault messages or diagnostic rate/count capture are needed.
7. Confirm Staircase UI, trial flow, and response logging still behave as before.

## Send-call-rate estimate

The requested focus candidate rate remains:

`Frequency * PointsPerCycle = 5 Hz * 100 = 500 focus candidates/sec`

`LatestOnlySingleSender` still sends only the latest pending focus from a single worker, so actual send success rate remains hardware/backend dependent and may be lower than 500 Hz.

## Remaining uncertainty

- Unity batchmode compile passed, but Play mode and real AUTD hardware behavior should still be checked in the Editor.
- The existing warnings in unrelated scenes remain unchanged.
- With `enableSendDiagnostics = false`, detailed first/last fault messages are intentionally not captured; use `faultedFocusSends` for the lightweight safety counter or enable diagnostics when investigating send faults.
