# Experiment2_ToH Trial Flow and Response UI

## Summary

Implemented the Task 4 production-like trial flow for `Experiment2_ToH`.

The staircase is now advanced only after a response is selected and confirmed:

- `1` / `Keypad6` selects One.
- `2` / `Keypad9` selects Two.
- `Enter` / `KeypadEnter` confirms the selected response.
- CSV rows are written on confirmation, not on selection.
- Stimulus is turned off on confirmation, Finished, and Aborted.
- Participant view now shows a coarse 5-segment progress bar and selected response.

## Edited files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHCondition.cs`
  - Replaced the old temporary states with `ParticipantRegistration`, `TrialReady`, `StimulusActive`, `InterTrial`, `Finished`, and `Aborted`.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - Added response selection state, Enter confirmation, Finished transition, all-tracks-finished detection, progress count, and updated experimenter debug text.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs`
  - Added participant progress bar, TrialReady/StimulusActive/Finished participant messages, and selected-response display.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHLogger.cs`
  - Added confirmation timing columns and an explicit `Close()` method.
- `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity`
  - Serialized confirmation keys:
    - `confirmResponseKey: 13`
    - `confirmResponseAlternateKey: 271`
- `docs/codex-runs/2026-06-01_experiment2-toh-trial-flow-response-ui.md`
  - This report.

## Trial state flow

Implemented states:

- `ParticipantRegistration`
- `TrialReady`
- `StimulusActive`
- `InterTrial`
- `Finished`
- `Aborted`

Current flow:

1. Startup initializes tracks and enters `TrialReady`.
2. `TrialReady` applies the selected track condition to the manager and keeps stimulus off.
3. `S` / `Space` / `Keypad0` enters `StimulusActive`.
4. `1` / `Keypad6` or `2` / `Keypad9` selects a response only.
5. `Enter` / `KeypadEnter` confirms the selected response.
6. Confirmation turns stimulus off, updates the staircase, writes one CSV row, and selects the next track.
7. If every track is `NormalFinished`, `CensoredLow`, or `CensoredHigh`, the state becomes `Finished`.

## Participant response UI

Participant view shows only:

- Progress bar
- TrialReady start instruction
- StimulusActive response instruction
- Selected response: `One`, `Two`, or `-`
- Finished message

It does not show method, theta, distance, trackId, conditionId, reversal count, stage detail, CSV path, or AUTD diagnostics.

## Enter confirmation behavior

Selection keys do not update the staircase and do not write CSV:

- `1` / `Keypad6` only sets `selectedResponse = One`
- `2` / `Keypad9` only sets `selectedResponse = Two`

Confirm keys perform the actual trial commit:

- `Enter`
- `KeypadEnter`

If Enter is pressed without a selected response, nothing is committed and the experimenter debug status asks for `[1]` or `[2]` first.

## Progress bar

Participant progress is a coarse 5-segment ASCII bar:

```text
Progress: [##---] 2/5
```

Progress is based on completed stage count:

- Stage 0 running -> 0/5
- Stage 1 running -> 1/5
- Stage 2 running -> 2/5
- Stage 3 running -> 3/5
- Stage 4 running -> 4/5
- Finished -> 5/5

## Finished transition

Finished transition condition:

```text
all tracks are NormalFinished, CensoredLow, or CensoredHigh
```

On Finished:

- `SetStimulusActive(false)` is called.
- Logger `Close()` is called.
- Participant view shows the Finished message.
- Further `S` / response / Enter input does not advance the staircase.

## CSV logging timing change

CSV logging now occurs on Enter confirmation only.

Added CSV columns:

```text
trialStateBeforeConfirm
trialStateAfterConfirm
selectedResponseBeforeConfirm
confirmedByKey
responseSelectedAt
responseConfirmedAt
```

Existing Phase 3b columns are preserved.

## What was not changed

- NoAwait lockless send implementation was not changed.
- `SendStaticSafely` lockless behavior was not changed.
- `openAutdOnStart=true` was preserved.
- WTheta haptic geometry was not changed.
- Position / Strength geometry was not changed.
- Curve / Plane / Finger visual geometry was not changed.
- 16-track generation was not changed.
- 1-up 1-down update rule was not changed.
- Reversal definition was not changed.
- Endpoint censoring 2-confirm rule was not changed.
- Stage-synchronized interleaving core was not changed.
- Manual method/theta/distance controls remain disabled.
- `O` manual AUTD open remains disabled.
- Response mapping remains `1` / `Keypad6` = One and `2` / `Keypad9` = Two.

## Verification

Codex-side verification:

- Ran Unity batchmode compile:
  - `C:\Program Files\Unity\Hub\Editor\2022.3.62f2\Editor\Unity.exe -batchmode -quit -projectPath D:\somei\unity\BumpySurface-v29 -logFile _outputs\unity-experiment2-toh-trial-flow-response-ui.log`
- Unity exited with code 0.
- No `error CS`, `Compilation failed`, `Script errors`, `NullReferenceException`, or `Missing script` lines were found in the log.
- Searched `Experiment2_ToH.unity` for `m_Script: {fileID: 0}` and `Missing`; no matches were found.
- Confirmed scene serialized values:
  - `openAutdOnStart: 1`
  - `enableManualDebugControls: 0`
  - `responseOneKey: 49`
  - `responseOneAlternateKey: 262`
  - `responseTwoKey: 50`
  - `responseTwoAlternateKey: 265`
  - `confirmResponseKey: 13`
  - `confirmResponseAlternateKey: 271`
- Confirmed NoAwait debug markers remain:
  - `NoAwaitFireAndForget (Task.Run lockless)`
  - `sendLockUsedInNoAwait`

Send-call-rate estimate:

- This task did not change the send path.
- The existing NoAwait target remains `Frequency 5 Hz * PointsPerCycle 100 = 500 points/s` enqueue target while stimulus is active.

## Manual check procedure

Basic UI:

1. Open `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity`.
2. Press Play and confirm no Console errors.
3. Confirm Participant view does not show `Current View: Participant`.
4. Confirm Participant view shows `[S]`.
5. Press `T` and confirm Experimenter view shows `Current View: Experimenter`.
6. Press `S`, `Space`, or `Keypad0` and confirm state becomes `StimulusActive`.
7. Press `1` / `Keypad6` and confirm selected response becomes One.
8. Press `2` / `Keypad9` and confirm selected response becomes Two.
9. Confirm pressing `1` or `2` alone does not add a CSV row.
10. Press `Enter` / `KeypadEnter` and confirm one CSV row is added.

Finished transition:

1. Continue responses until all tracks are `NormalFinished`, `CensoredLow`, or `CensoredHigh`.
2. Confirm the last committed response transitions to `Finished`.
3. Confirm stimulus is off.
4. Confirm Participant view shows Finished.
5. Confirm Experimenter debug shows Finished and 5/5 progress.
6. Confirm additional `S`, `1`, `2`, or `Enter` input does not advance the staircase.

## Remaining uncertainty

- Unity GUI Play-mode behavior was not manually inspected in this run.
- CSV row timing was verified by code path and compilation, not by an interactive Play-mode keypress test.
- AUTD hardware/TwinCAT haptic output was not physically verified.

## Next phase

- Add Practice Mode details.
- Add Rest screen details if required.
- Add participant registration and production CSV metadata.
- Add retake/resume support if required.
- Add randomization loader if required.
- Run a full Unity GUI walkthrough and AUTD hardware confirmation.
