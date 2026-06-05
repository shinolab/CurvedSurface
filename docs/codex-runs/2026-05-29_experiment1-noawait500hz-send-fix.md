# Experiment1 NoAwait500Hz Send Fix

## Summary

Updated Experiment1's NoAwait500Hz focus-send path so `NoAwaitFireAndForget` matches the NoAwaitCompare style more closely: focus sends are now launched with `Task.Run` and call `_autd?.Send(focus)` without taking `_autdSendLock`.

Also added a generation guard so stale focus sends queued before inactive/trial transition are dropped before reaching AUTD.

## Problem diagnosis

Before this fix, Experiment1 used:

```text
NoAwaitFireAndForget = Task.Run -> lock(_autdSendLock) -> _autd.Send(focus)
```

At 500 focus send requests per second, that lock could serialize old focus tasks. If tasks waited behind the lock, a focus computed from an older finger position could be sent late, producing perceived focus-position lag or noise. There was also no generation guard, so a focus task queued before `Static(0)` could run after stimulus inactive.

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature/AUTDController1C2D_Experiment1.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`

No UI, trial flow, condition table, reference curve UI, response logging, W/theta geometry, package, ProjectSettings, 1Curve production, or 2Curves files were edited.

## Send implementation change

After this fix:

```text
NoAwaitFireAndForget = Task.Run -> generation check -> _autd.Send(focus)
```

The NoAwait focus-send task no longer takes `_autdSendLock`.

`SendStaticSafely` was also changed to send `Static(...)` without `_autdSendLock`, so `Static(0)` is not delayed by the same serialized send path.

The synchronous baseline path still uses the existing lock. Shutdown also keeps the existing dispose protection, but shutdown increments the generation and marks stimulus inactive first so queued NoAwait focus tasks can be dropped.

## Stale focus / generation guard

Added:

```text
dropFocusSendsWhenInactive = true
sendGeneration
```

Behavior:

- `SetStimulusActive` increments `sendGeneration` when active state changes.
- Shutdown also increments `sendGeneration` and marks stimulus inactive.
- `EnqueueFocusSend` captures the current generation.
- The background task checks `dropFocusSendsWhenInactive`, `_stimulusActive`, and generation equality immediately before `_autd?.Send(focus)`.
- If inactive or generation mismatched, the task increments `droppedFocusSends` and returns without sending.

This is intended to prevent stale focus sends after trial transition, abort, response confirmation, or `Static(0)`.

## Added diagnostics

The Experiment1 runtime overlay now includes:

- `queuedFocusSends`
- `completedFocusSends`
- `droppedFocusSends`
- `faultedFocusSends`
- `maxQueuedFocusSends`
- `sendGeneration`
- `latestEnqueuedSeq`
- `latestCompletedSeq`

These counters are updated with `Interlocked`/`Volatile` and do not touch Unity objects from background tasks.

## NoAwait500Hz serialized values

`Experiment1_OneCurveCurvature.unity` keeps:

```text
preset = NoAwait500Hz
applyPresetOnStart = true
sendMode = NoAwaitFireAndForget
Frequency = 5
PointsPerCycle = 100
requestedPointRate = 500 Hz
LMRadius = 0.003
thetaMode = SampleIndex
pointSpacingMode = SpatialUniform
resendStaticEveryLoop = false
```

For diagnosis, the scene now has:

```text
dropFocusSendsWhenInactive = true
showRuntimeInfo = true
```

## What was not changed

- `Experiment1TrialManager`
- `Experiment1UIController`
- `Experiment1Logger`
- `Experiment1ConditionTable`
- `Experiment1ReferenceCurveController`
- `Experiment1ReferenceArcGraphic`
- `ReferenceCurveTuning`
- trial flow
- response CSV schema
- participant/session/randomSeed handling
- W/theta geometry
- reference curve UI
- TwinCAT link type
- AUTD3Sharp package/version

## Manual verification steps

1. Open Unity.
2. Confirm Console has no compile errors.
3. Open `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`.
4. In Inspector / runtime overlay, confirm:

```text
sendMode = NoAwaitFireAndForget
Frequency = 5
PointsPerCycle = 100
requestedPointRate = 500
effectiveLmFrequencyHz ~= 5
thetaMode = SampleIndex
pointSpacingMode = SpatialUniform
resendStaticEveryLoop = false
dropFocusSendsWhenInactive = true
```

5. Start a trial and observe during stimulus active:

```text
actualEnqueueRate ~= 500
queuedFocusSends does not grow without bound
faultedFocusSends does not increase
droppedFocusSends may increase around trial transition / inactive
```

6. Touch-test:

```text
abnormal focus lag / displacement is reduced
unwanted noise is reduced
touch feel is closer to NoAwaitCompare
```

## Remaining uncertainty

- Unity compile and hardware behavior were not verified here.
- If the tactile problem remains, next suspects are Experiment1 W/theta geometry, finger position input, active range detection, AUTD coordinate mapping, or synchronization with visual/reference state.
- `actualEnqueueRate`, `queuedFocusSends`, and related counters are software-side diagnostics. They do not directly prove the physical AUTD output update rate.
