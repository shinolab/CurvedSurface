# Experiment1 Staircase NoAwait Send Stabilization

## Summary

Stabilized the Experiment 1 one-curve AUTD NoAwait send path used by `Experiment1_OneCurveCurvature_Staircase`.

The scene already had the intended NoAwait500Hz settings for preset, send mode, frequency, point count, LM radius, theta mode, point spacing, and inactive-drop behavior. The change adds a safer no-await backend that avoids concurrent `_autd.Send(focus)` calls by sending only the latest pending focus from a single background sender worker.

## Current diagnosis

- Scene serialized values are NoAwait500Hz:
  - `preset = NoAwait500Hz`
  - `applyPresetOnStart = true`
  - `sendMode = NoAwaitFireAndForget`
  - `Frequency = 5`
  - `PointsPerCycle = 100`
  - `LMRadius = 0.003`
  - `thetaMode = SampleIndex`
  - `pointSpacingMode = SpatialUniform`
  - `resendStaticEveryLoop = false`
  - `dropFocusSendsWhenInactive = true`
- `faultedFocusSends` counts C# exceptions thrown by `_autd.Send(focus)` inside the send path. It is not a direct physical-output failure counter.
- The previous per-point `Task.Run` backend could issue concurrent `_autd.Send(focus)` calls at roughly 500 Hz, which can plausibly fault in AUTD3Sharp/TwinCAT/native send code.

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature/AUTDController1C2D_Experiment1.cs`
  - Added `NoAwaitBackend1C2DExperiment1`.
  - Added `LatestOnlySingleSender` backend.
  - Kept `TaskRunPerPoint` backend for comparison.
  - Added focus send fault message capture.
  - Added runtime diagnostics for pending/latest-only state, overwritten focus sends, and actual send success rate.
  - Serialized default backend is `LatestOnlySingleSender`.

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase.unity`
  - Added `noAwaitBackend: 1`, meaning `LatestOnlySingleSender`.
  - Changed `showRuntimeInfo` to `true`.
  - Preserved NoAwait500Hz serialized values listed above.

## Added no-await backend

- `TaskRunPerPoint`
  - Preserves the previous behavior for comparison.
  - Creates one `Task.Run` per focus send request.
  - Now records first/last focus send exception message and last exception type.

- `LatestOnlySingleSender`
  - Default for the Experiment 1 controller and explicitly serialized in the Staircase scene.
  - HapticLoop writes the latest focus into shared state.
  - A single sender worker reads the latest pending focus and calls `_autd.Send(focus)`.
  - Older pending focus requests are overwritten instead of queued.
  - Inactive or stale-generation focus sends are dropped before native send.

## Fault diagnostics

Runtime overlay now shows:

- `noAwaitBackend`
- `latestOnlyPending`
- `overwrittenFocusSends`
- `actualSendSuccessRate`
- `firstFocusSendFaultMessage`
- `lastFocusSendFaultType`
- `lastFocusSendFaultMessage`

Interpretation:

- `actualEnqueueRate` is the rate at which HapticLoop creates send requests. It is not a physical output rate.
- `actualSendSuccessRate` is the rate at which `_autd.Send(focus)` returns without throwing. It is not a direct measurement of the acoustic field.
- `faultedFocusSends` is a C# exception counter for focus sends. It is not a direct measurement of physical send failures.

## Static send handling

- `LatestOnlySingleSender` focus sends and `SendStaticSafely(0/255)` both use `_autdSendLock`.
- `Static(0)` clears any latest pending focus before sending.
- `SetStimulusActive(false)` increments generation, clears pending focus, and then sends `Static(0)`.
- The sender worker rechecks active state and generation inside the send lock before `_autd.Send(focus)`.

## What was not changed

- Staircase trial flow was not changed.
- Participant UI was not changed.
- Response logging and staircase CSV schema were not changed.
- Condition generation, W/theta geometry, Position/Strength method logic, and reference curve UI were not changed.
- Packages and ProjectSettings were not changed.

## Verification

- Unity batchmode compile succeeded:
  - Log: `_outputs/unity-compile-experiment1-staircase-noawait-send-stabilization.log`
  - Result: `Tundra build success`
- A first batchmode attempt could not verify compilation because the project was already open in another Unity instance. After that instance exited, batchmode compile completed successfully.

## Manual verification steps

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase.unity`.
2. Confirm AUTD controller serialized values:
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
   - `showRuntimeInfo = true`
3. Press Play and start a Staircase trial.
4. Confirm overlay values:
   - `requestedPointRate` is about `500 Hz`.
   - `actualLoopRate` is near `500 Hz`.
   - `actualEnqueueRate` is near `500 Hz` while in range and active.
   - `effectiveLmFrequencyHz` is near `5 Hz`.
   - `noAwaitBackend = LatestOnlySingleSender`.
   - `faultedFocusSends` does not increase continuously.
   - fault message fields stay empty, or show a useful cause if faults occur.
   - `actualSendSuccessRate` is stable.
5. Confirm tactile focus position, noise, and perceived strength are improved or at least not degraded.

## Remaining uncertainty

- Real AUTD hardware behavior was not verified in this Codex run.
- `actualSendSuccessRate` only reports successful C# `_autd.Send` completions; it does not prove acoustic pressure or focus quality.
- `overwrittenFocusSends` is expected to increase when send completion is slower than HapticLoop request generation. That means the latest-only backend is dropping stale focus requests by design.
- If fault messages still indicate TwinCAT/native/controller errors, the next diagnostic step should use the recorded first/last message and compare `TaskRunPerPoint` versus `LatestOnlySingleSender`.
