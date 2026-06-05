# Experiment2_ToH_3Theta LatestOnlySingleSender

## Summary

Applied the Experiment1-style `NoAwait500Hz + LatestOnlySingleSender` send backend to the AUTD controller used by `Experiment2_ToH_3Theta`.

The haptic loop still computes the same 2-curve WTheta focus position at the requested 500 Hz point rate. The change is limited to how focus sends are handed to AUTD:

- HapticLoop writes only the latest focus request.
- A single background sender worker calls `_autd.Send(focus)`.
- Older pending focus values are overwritten instead of accumulating queued tasks.
- Inactive or stale-generation focus sends are dropped.
- Static sends and latest-only focus sends share `_autdSendLock`.

## Target scene and controller

Target scene:

- `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_3Theta.unity`

Scene-referenced AUTD controller:

- `Assets/Scenes/Experiment2_ToH/AUTDController2C2D_Experiment2ToH.cs`

The 3Theta scene references the existing `AUTDController2C2D_Experiment2ToH` script by GUID `81d275433daf4915877f4793a47c3aa1`, so the implementation was added there rather than creating an unreferenced duplicate controller.

## Added backend

- `TaskRunPerPoint`
- `LatestOnlySingleSender`

`LatestOnlySingleSender` is the serialized default:

```csharp
public enum NoAwaitBackend2C2DExperiment2ToH
{
    TaskRunPerPoint,
    LatestOnlySingleSender
}
```

The 3Theta scene explicitly sets:

```text
noAwaitBackend: 1
```

## NoAwait500Hz settings

Confirmed in `Experiment2_ToH_3Theta.unity`:

```text
sendMode = NoAwaitFireAndForget
noAwaitBackend = LatestOnlySingleSender
Frequency = 5
PointsPerCycle = 100
LMRadius = 0.003
thetaMode = SampleIndex
pointSpacingMode = SpatialUniform
resendStaticEveryLoop = false
dropFocusSendsWhenInactive = true
```

Send-call-rate estimate:

- Requested point rate remains `5 * 100 = 500 Hz`.
- Expected `actualLoopRate` is approximately 500 Hz while stimulus is active.
- Expected `actualEnqueueRate` is approximately 500 Hz while focus output is active.
- Expected `effectiveLmFrequencyHz` is approximately 5 Hz with `SampleIndex`.
- `maxQueuedFocusSends` should remain small, normally 1.
- `overwrittenFocusSends` may increase under LatestOnlySingleSender; this is expected and means old pending focus requests are being replaced.

## Static/focus send handling

`SetStimulusActive(false)` now:

- increments `sendGeneration` when active state changes,
- clears any latest pending focus,
- sends `Static(0)`,
- zeros current amplitude and pressure values.

Latest-only sender worker now:

- runs as a single background task,
- takes the newest pending `Focus`,
- checks active state and generation before sending,
- checks active state and generation again inside `_autdSendLock`,
- drops stale focus sends,
- records completed, dropped, faulted, overwritten, and pending counts.

`SendStaticSafely(0)` also clears latest pending focus for the latest-only backend before taking `_autdSendLock`.

## Debug overlay default

The 3Theta scene explicitly keeps runtime diagnostics hidden by default:

```text
showRuntimeInfo = false
enableSendDiagnostics = false
```

When enabled in the Inspector, the runtime info includes:

- `sendMode`
- `noAwaitBackend`
- `requestedPointRate`
- `actualLoopRate`
- `actualEnqueueRate`
- `effectiveLmFrequencyHz`
- `actualSendSuccessRate`
- `faultedFocusSends`
- `droppedFocusSends`
- `completedFocusSends`
- `overwrittenFocusSends`
- `maxQueuedFocusSends`
- `latestOnlyPending`
- first/last focus send fault details when diagnostics are enabled

## What was not changed

No changes were made to:

- `Experiment2_ToH_3Theta` trial manager
- UI controller
- logger
- condition generation
- randomization
- practice flow
- participant/session handling
- CSV response schema
- W / theta_max parameterization
- theta condition list
- Position / Strength method logic
- left / right convex geometry
- One / Two response flow
- keyboard operation
- Packages
- ProjectSettings
- TwinCAT link type

## Manual verification steps

1. Open Unity.
2. Open `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_3Theta.unity`.
3. Confirm there are no compile errors.
4. Select `AUTD3Controller`.
5. Confirm Inspector values:
   - `sendMode = NoAwaitFireAndForget`
   - `noAwaitBackend = LatestOnlySingleSender`
   - `Frequency = 5`
   - `PointsPerCycle = 100`
   - `LMRadius = 0.003`
   - `thetaMode = SampleIndex`
   - `pointSpacingMode = SpatialUniform`
   - `resendStaticEveryLoop = false`
   - `dropFocusSendsWhenInactive = true`
   - `showRuntimeInfo = false`
   - `enableSendDiagnostics = false`
6. Press Play and proceed through registration/practice/main instruction.
7. Temporarily enable `showRuntimeInfo` or `enableSendDiagnostics` for development verification.
8. During active stimulus, confirm:
   - `requestedPointRate` is near 500 Hz.
   - `actualLoopRate` is near 500 Hz.
   - `actualEnqueueRate` is near 500 Hz.
   - `effectiveLmFrequencyHz` is near 5 Hz.
   - `faultedFocusSends` does not keep increasing.
   - `maxQueuedFocusSends` stays small, ideally 1.
   - `overwrittenFocusSends` may increase.
9. Stop stimulus and confirm stale focus does not continue after `Static(0)`.
10. Confirm the touch sensation has less unwanted noise/jitter than the previous task-per-point NoAwait behavior.

## Remaining uncertainty

- Unity compile and play-mode checks were not run from Codex because launching Unity can modify `Library/` and `Logs/`, which this task explicitly avoids.
- AUTD hardware timing must be confirmed on the experiment machine.
- The controller file is shared by the existing `Experiment2_ToH` and the copied `Experiment2_ToH_3Theta` scene. The change is limited to the AUTD send backend and keeps the legacy `TaskRunPerPoint` option available in the Inspector.
