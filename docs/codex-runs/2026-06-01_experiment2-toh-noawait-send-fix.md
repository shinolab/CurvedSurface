# Experiment2_ToH NoAwait Send Fix

## Summary

Experiment2_ToH の NoAwait500Hz focus/static send behavior を通常 Experiment2 に合わせて lockless に修正した。

今回の対象は送信挙動と debug 表示のみ。W/theta geometry、manual controls、visual、trial flow、CSV、Practice Mode、Randomization loader、旧 Experiment2 は変更していない。

## Problem diagnosis

`AUTDController2C2D_Experiment2ToH.cs` の `NoAwaitFireAndForget` focus send は `Task.Run` 内で `_autdSendLock` を取得してから `_autd.Send(focus)` していた。

この形だと C# 側で 500 points/s の task を enqueue しても、実際の `_autd.Send(focus)` が lock で直列化され、古い focus task が遅れて送られる可能性がある。通常 Experiment2 の NoAwait 実装は `matchBaseNoAwaitSendBehavior=true` のとき lockless `_autd?.Send(focus)` を使っているため、Experiment2_ToH も同等に揃えた。

`SendStaticSafely()` も `_autdSendLock` を使っていたため、`Static(0)` が focus send の lock 待ちで遅れる可能性があった。こちらも通常 Experiment2 と同じく lockless にした。

## Edited files

| File | Change |
| --- | --- |
| `Assets/Scenes/Experiment2_ToH/AUTDController2C2D_Experiment2ToH.cs` | NoAwait focus send と static send から `_autdSendLock` を除去。runtime debug label/property を追加。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs` | experimenter debug に `NoAwaitFireAndForget (Task.Run lockless)`, `matchBaseNoAwaitSendBehavior`, `sendLockUsedInNoAwait`, seq/counter 表示を追加。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs` | participant/experimenter view に `Current View: ...` label を追加。 |
| `docs/codex-runs/2026-06-01_experiment2-toh-noawait-send-fix.md` | 本レポート。 |

## Focus send implementation change

`NoAwaitFireAndForget` branch は generation check と counters を維持しつつ、focus send を lockless にした。

```csharp
_ = Task.Run(() =>
{
    try
    {
        if (dropFocusSendsWhenInactive &&
            (!_stimulusActive || sendGeneration != _sendGeneration))
        {
            Interlocked.Increment(ref _droppedFocusSends);
            return;
        }

        _autd?.Send(focus);

        Interlocked.Increment(ref _completedFocusSends);
        Interlocked.Exchange(ref _latestCompletedSeq, seq);
    }
    catch
    {
        Interlocked.Increment(ref _faultedFocusSends);
    }
    finally
    {
        Interlocked.Decrement(ref _queuedFocusSends);
    }
});
```

`AwaitOrSyncBaseline` branch には diagnostic baseline として lock を残している。通常経路は `sendMode=NoAwaitFireAndForget`。

## Static send implementation change

`SendStaticSafely()` は lockless にした。

```csharp
if (_autd == null)
{
    _isStaticEnabled = false;
    return;
}

_autd.Send(new Static(intensityByte));
_isStaticEnabled = intensityByte > 0;
```

これにより inactive 時の `Static(0)` が `_autdSendLock` 待ちで遅れる経路をなくした。

## Debug display change

runtime/debug 表示に以下を追加・維持した。

- `sendMode = NoAwaitFireAndForget (Task.Run lockless)`
- `matchBaseNoAwaitSendBehavior = true`
- `sendLockUsedInNoAwait = false`
- `queuedFocusSends`
- `completedFocusSends`
- `droppedFocusSends`
- `faultedFocusSends`
- `latestEnqueuedSeq`
- `latestCompletedSeq`
- `maxQueuedFocusSends`
- `actualLoopRate`
- `actualEnqueueRate`
- `effectiveLmFrequencyHz`

## View mode label change

runtime UI に view mode label を追加した。

```text
Current View: Participant
Current View: Experimenter
```

本番の participant view で method/theta/distance/debug を出す変更はしていない。今回追加したのは開発確認用の view mode label のみ。

## What was not changed

- `Experiment2ToHManager2C2D`
- `Experiment2ToHCondition`
- `Experiment2ToHSceneLayoutController`
- `Experiment2ToHLogger`
- W / theta_max parameterization
- `stimulusWidthMm`
- `thetaMaxRad`
- `curveDistanceMm`
- derived radius / height / curvature equations
- Position / Strength geometry
- left/right bump selection logic
- Curve / Plane / Finger visual geometry
- Space / T / M / 1-4 / A-D / O controls
- staircase
- stage sync
- endpoint cutoff
- CSV schema
- Practice Mode
- Randomization loader
- old Experiment2

## Unity verification

Unity 2022.3.62f2 batchmode compile:

```text
C:\Program Files\Unity\Hub\Editor\2022.3.62f2\Editor\Unity.exe -batchmode -quit -projectPath D:\somei\unity\BumpySurface-v29 -logFile _outputs/unity-experiment2-toh-noawait-send-fix.log
```

Result:

- Exit code: `0`
- `error CS`: not found
- `Compilation failed`: not found
- `Scripts have compiler errors`: not found
- `NullReferenceException`: not found
- `Missing Script`: not found
- `Experiment2_ToH.unity` YAML check: `m_Script: {fileID: 0}` not found

Not verified in this run:

- GUI scene open
- Hierarchy Missing Script inspection
- Play mode NullReferenceException inspection
- tactile hardware output

## Manual hardware verification steps

1. Open `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity`.
2. Play.
3. Press `T` and confirm `Current View: Experimenter`.
4. Press `O` when AUTD/TwinCAT hardware is ready.
5. Press `Space` to activate stimulus.
6. Confirm debug values:
   - `sendMode = NoAwaitFireAndForget (Task.Run lockless)`
   - `matchBaseNoAwaitSendBehavior = true`
   - `sendLockUsedInNoAwait = false`
   - `Frequency = 5`
   - `PointsPerCycle = 100`
   - `requestedPointRate = 500`
   - `actualLoopRate` near `500`
   - `actualEnqueueRate` near `500`
   - `effectiveLmFrequencyHz` near `5`
   - `queuedFocusSends` does not grow without bound
   - `faultedFocusSends` does not increase
7. Press `Space` again and confirm tactile output stops.
8. Confirm old focus does not noticeably reappear after `Static(0)`.

## Remaining uncertainty

- Lockless NoAwait is now statically aligned with normal Experiment2, but tactile improvement must be confirmed on hardware.
- Because lockless sends can overlap, actual device/link behavior depends on AUTD/TwinCAT runtime behavior under load.
- GUI Play mode was not run in this Codex pass.

