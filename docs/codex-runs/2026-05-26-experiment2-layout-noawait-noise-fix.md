# Experiment 2 Layout And NoAwait Noise Fix

## Edited files
- `Assets/Scenes/Experiment2/Experiment2_TwoConvexSpatialResolution.unity`
- `Assets/Scenes/Experiment2/AUTDController2C2D_Experiment2.cs`
- `Assets/Scenes/Experiment2/Experiment2UIController.cs`
- `Assets/Scenes/Experiment2/Experiment2TrialManager.cs`
- `docs/codex-runs/2026-05-26-experiment2-layout-noawait-noise-fix.md`

## Reason for each change
- Restored the experimenter camera layout to match Experiment 1:
  - `CameraVirtual` rect is now `(0.00, 0.50, 0.50, 0.50)`.
  - `CameraReal` is active and rect is now `(0.00, 0.00, 0.50, 0.50)`.
- Kept the Experiment2 participant UI as a full-screen white overlay in participant view so the 3D scene remains hidden there.
- Reduced the experimenter participant-preview font size and kept all participant-preview UI constrained to the right-side preview panel.
- Added `matchBaseNoAwaitSendBehavior = true` and `dropFocusSendsWhenInactive = true` to the Experiment2 AUTD controller.
- Changed the default `NoAwaitFireAndForget` focus-send path so it no longer locks every focus send. With `matchBaseNoAwaitSendBehavior=true`, focus sends use `_autd?.Send(focus)` inside `Task.Run`, matching the base `2Curves_NoAwaitCompare` path closely.
- Kept the old locked focus-send path only as an explicit diagnostic fallback when `matchBaseNoAwaitSendBehavior=false`; it is not used by default and therefore does not affect default timing.
- Added stale-send dropping after stimulus stop by checking `stimulusActive` and a send-generation value before executing delayed fire-and-forget focus sends.
- Made `Static(0)` on trial stop prompt by avoiding the focus-send lock and only sending lifecycle static changes when needed.
- Added experimenter debug fields for `stimulusActive`, `isStaticEnabled`, queued/completed/dropped focus-send counts, loop/enqueue rates, effective LM frequency, send mode, and the two send behavior flags.

## Tactile noise investigation
- The likely Experiment2-specific noise source was the serialized `_autdSendLock` around every `NoAwaitFireAndForget` focus send.
- At the default `5 Hz * 100 points/cycle = 500` focus-send attempts/s, a lock can serialize delayed sends and create a backlog of stale focus positions if `Send` takes longer than the 2 ms point interval.
- The base `2Curves_NoAwaitCompare` scene does not lock the fire-and-forget focus send, so Experiment2 now follows that default behavior.
- `dropFocusSendsWhenInactive` avoids sending queued stale focus positions after response confirmation or trial stop.

## Manual verification steps in Unity
1. Open `Assets/Scenes/Experiment2/Experiment2_TwoConvexSpatialResolution.unity`.
2. In experimenter view, verify:
   - upper-left `CameraVirtual` preview is visible,
   - lower-left `CameraReal` preview is visible,
   - participant preview is contained on the upper-right,
   - status/debug panels are readable on the right,
   - no participant text leaks into the lower-left or lower-middle areas.
3. In participant view, verify:
   - full-screen white background,
   - black text,
   - no visible 3D scene,
   - no clipped text.
4. Compare tactile output between `Assets/Scenes/2Curves/NoAwaitCompare/2Curves_NoAwaitCompare.unity` and Experiment2 with matching `Frequency`, `PointsPerCycle`, `LMRadius`, `SampleIndex`, `SpatialUniform`, and `NoAwaitFireAndForget`.
5. In Experiment2, press Space to start, respond with `1` or `2`, press Enter, and confirm the stimulus stops promptly.
6. Watch experimenter debug values:
   - `queuedFocusSends` should not grow without bound,
   - `droppedFocusSends` may increment around trial stop,
   - `isStaticEnabled` should become false after stop,
   - no old focus sends should remain perceptible after `Static(0)`.

## Send-call-rate estimate
- Default active in-range output remains about `5 Hz * 100 = 500` focus-send attempts per second.
- `SampleIndex`, `SpatialUniform`, `NoAwaitFireAndForget`, and `resendStaticEveryLoop=false` are preserved.
- Default focus-send timing now matches the base no-await fire-and-forget behavior; the diagnostic locked path is opt-in only.

## Remaining uncertainty
- Unity import/play-mode compilation was not run because it would write to Unity-generated folders such as `Library` and `Logs`.
- The scratchy/jiri-jiri tactile fix requires hardware comparison on the AUTD/TwinCAT stack.
