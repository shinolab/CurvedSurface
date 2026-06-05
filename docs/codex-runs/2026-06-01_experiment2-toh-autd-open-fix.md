# Experiment2_ToH AUTD Open Fix

## Summary

Updated `Experiment2_ToH` so AUTD open follows the intended production-like path:

- Play start attempts AUTD open automatically.
- `S` / `Space` / `Keypad0` remain stimulus active/inactive toggles.
- `O` keyboard open remains disabled by default as a manual debug operation.
- Experimenter debug now shows AUTD open status and the last open error.

## Problem diagnosis

After Phase 3b, manual debug controls were disabled by default. That correctly disabled `O`, but `openAutdOnStart` was still false, so normal Play mode could leave `_autd == null`. In that state, `stimulusActive` could become true visually, but no hardware haptic output could be sent.

## Edited files

- `Assets/Scenes/Experiment2_ToH/AUTDController2C2D_Experiment2ToH.cs`
  - Changed `openAutdOnStart` default to true.
  - Added `LastAutdOpenError` and `OpenAutdOnStart` runtime properties.
  - Stored AUTD open failure/skipped reason.
  - Added a warning when stimulus is activated while AUTD is not open.
  - Added `lastAutdOpenError` to runtime debug text.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - Added `openAutdOnStart` and `lastAutdOpenError` to Experimenter debug text.
- `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity`
  - Changed serialized `openAutdOnStart` to `1`.
- `docs/codex-runs/2026-06-01_experiment2-toh-autd-open-fix.md`
  - This report.

## openAutdOnStart change

Script default:

```csharp
[SerializeField] private bool openAutdOnStart = true;
```

Scene serialized value:

```text
openAutdOnStart: 1
```

The existing flow remains:

- `Awake()` calls `TryOpenAutd(false)` when `openAutdOnStart` is true.
- `Start()` calls `StartHapticLoopIfReady()`.
- `Update()` still retries the startup path only when startup open has not yet been attempted.

## Manual O key policy

`O` keyboard open remains disabled by default:

```text
enableManualDebugControls: 0
KeyboardAutdOpenEnabled = false
```

This keeps the Phase 3b policy: participant/operator flow should not require pressing `O`.

## Debug display changes

Experimenter debug now includes:

```text
AUTDReady: true / false
openAutdOnStart: true / false
lastAutdOpenError: ...
```

`AUTDController2C2D_Experiment2ToH` also keeps the same information in its runtime debug text.

When `SetStimulusActive(true)` is called while `_autd == null`, it logs one warning at that activation timing:

```text
Experiment2_ToH stimulus activated but AUTD is not open. Check openAutdOnStart or AUTD/TwinCAT connection.
```

## What was not changed

- NoAwait lockless send implementation was not changed.
- `SendStaticSafely` lockless behavior was not changed.
- WTheta haptic geometry was not changed.
- Position / Strength geometry was not changed.
- Curve / Plane / Finger visual geometry was not changed.
- 16-track generation was not changed.
- Staircase update rule was not changed.
- Endpoint censoring was not changed.
- Stage-synchronized interleaving was not changed.
- CSV logging schema was not changed.
- Response keys remain `1` / `Keypad6` = One and `2` / `Keypad9` = Two.
- Stimulus toggle remains `S` / `Space` / `Keypad0`.
- Manual method/theta/distance controls remain disabled by default.
- `O` manual AUTD open remains disabled by default.

## Verification

Codex-side verification:

- Ran Unity batchmode compile:
  - `C:\Program Files\Unity\Hub\Editor\2022.3.62f2\Editor\Unity.exe -batchmode -quit -projectPath D:\somei\unity\BumpySurface-v29 -logFile _outputs\unity-experiment2-toh-autd-open-fix.log`
- Unity exited with code 0.
- No `error CS`, `Compilation failed`, `Script errors`, `NullReferenceException`, or `Missing script` lines were found in the log.
- Searched `Experiment2_ToH.unity` for `m_Script: {fileID: 0}` and `Missing`; no matches were found.
- Confirmed scene serialized values:
  - `openAutdOnStart: 1`
  - `enableManualDebugControls: 0`
  - response keys unchanged: `responseOneKey: 49`, `responseOneAlternateKey: 262`, `responseTwoKey: 50`, `responseTwoAlternateKey: 265`
- Confirmed NoAwait debug markers remain:
  - `NoAwaitFireAndForget (Task.Run lockless)`
  - `sendLockUsedInNoAwait`

Send-call-rate estimate:

- This task did not change the send path.
- The existing NoAwait target remains `Frequency 5 Hz * PointsPerCycle 100 = 500 points/s` enqueue target while stimulus is active.

## Manual check procedure

1. Open `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity`.
2. Press Play.
3. Press `T` to switch to Experimenter View.
4. Confirm debug shows `openAutdOnStart: True`.
5. If hardware/TwinCAT is connected, confirm `AUTDReady: True`.
6. If `AUTDReady: False`, confirm `lastAutdOpenError` explains the open failure/skipped state.
7. Press `S`, `Space`, or `Keypad0`.
8. Confirm `stimulusActive: True`.
9. Confirm `actualLoopRate` / `actualEnqueueRate` start updating.
10. Confirm haptic output is felt when AUTD is ready.
11. Press `S`, `Space`, or `Keypad0` again.
12. Confirm `stimulusActive: False` and haptic output stops.
13. Confirm `O` still does not open AUTD in default settings.

## Remaining uncertainty

- Unity GUI Play-mode behavior was not manually inspected in this run.
- AUTD hardware/TwinCAT open and haptic output were not physically verified.
- Automatic open may block briefly during Play start depending on TwinCAT/AUTD connection state; a future task can add asynchronous open and an `Opening...` UI state if needed.
