# Experiment2_ToH Staircase CSV and Input Cleanup

## Summary

Implemented the Phase 3b cleanup for `Experiment2_ToH`.

This pass keeps the Phase 3 staircase core intact while making the debug operation closer to the intended experiment workflow:

- Disabled manual method/theta/distance/AUTD-open keyboard controls by default.
- Changed response keys from F1/F2 to `1` / `Keypad6` and `2` / `Keypad9`.
- Added staircase debug CSV output for every response-applied trial.
- Kept `[S]`, `Space`, and `Keypad0` as stimulus active/inactive toggles.

## Edited files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHManager2C2D.cs`
  - Added `enableManualDebugControls = false`.
  - Gated `M`, `1`-`4`, `A`/`D`, and Shift+A/D behind that flag.
- `Assets/Scenes/Experiment2_ToH/AUTDController2C2D_Experiment2ToH.cs`
  - Added `enableManualDebugControls = false`.
  - Gated keyboard `O` AUTD open behind that flag.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - Changed response input to `1` / `Keypad6` = One and `2` / `Keypad9` = Two.
  - Added per-response CSV logging after staircase update.
  - Updated experimenter debug text to show the new controls and disabled manual controls.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHLogger.cs`
  - Added CSV file creation, header writing, row appending, CSV escaping, and the staircase CSV row model.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHCondition.cs`
  - Added `TimestampForCsv()`.
- `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity`
  - Serialized default flags/keys/output folder for the new behavior.

## Removed / disabled manual controls

These controls are disabled by default:

- `M` method toggle
- `1` / `2` / `3` / `4` theta preset toggle
- `A` / `D` distance control
- Shift + `A` / `D` distance control
- `O` keyboard AUTD open

They were not deleted. They are gated behind:

```csharp
[SerializeField] private bool enableManualDebugControls = false;
```

## Response key changes

New response keys:

- `1` = response One
- `Keypad6` = response One
- `2` = response Two
- `Keypad9` = response Two

Removed from debug operation:

- `F1`
- `F2`

Stimulus/view keys remain:

- `[S]` / `Space` / `Keypad0` = stimulus On/Off
- `T` = toggle Participant / Experimenter view

## CSV logger implementation

CSV is opened during Play/startup via `Experiment2ToHLogger.Prepare(participantId, sessionId)`.

Output folder:

```text
_outputs/experiment2_toh/
```

Filename format:

```text
experiment2_toh_{participantId}_{sessionId}_{timestamp}.csv
```

Example:

```text
experiment2_toh_P001_S001_2026-06-01_12-34-56.csv
```

One CSV row is appended immediately after a response key applies to the selected track. The row stores both pre-response and post-response staircase state.

## CSV columns

Implemented columns:

```text
timestamp
globalTrialIndex
currentStage
stageTargetReversal
stageCandidateCount
selectedTrackId
conditionId
method
thetaMaxDeg
thetaMaxRad
startType
stimulusWidthMm
derivedRadiusMm
derivedHeightMm
derivedCurvature
distanceBeforeResponseMm
currentStepMm
response
responseCode
directionBeforeResponse
directionAfterResponse
distanceAfterResponseMm
isReversal
reversalCount
reversalIndex
reversalDistanceMm
reversalDistancesSoFar
trialCountInTrack
trialCountInStage
boundaryWarningCount
trackState
finishReason
trackThresholdMm
trackThresholdSourceReversals
activeTrackCount
normalFinishedTrackCount
censoredLowCount
censoredHighCount
censoredTrackCount
actualLoopRate
actualEnqueueRate
effectiveLmFrequencyHz
queuedFocusSends
faultedFocusSends
stimulusActive
```

## What was not changed

- NoAwait lockless send implementation was not changed.
- WTheta haptic geometry was not changed.
- Curve / Plane / Finger visual geometry was not changed.
- 16-track generation was not changed.
- 1-up 1-down update rule was not changed.
- Reversal definition was not changed.
- Endpoint censoring 2-confirm logic was not changed.
- Stage-synchronized interleaving core was not changed.
- Participant view information hiding was not changed.
- Debug track selector, track lock, PageUp/PageDown, Home/End, reset controls, production participant response UI, Practice Mode, Rest, Finished flow, progress bar, production CSV schema, registration integration, randomization loader, and old Experiment2 deletion were not implemented.

## Verification

Codex-side verification:

- Ran Unity batchmode compile:
  - `C:\Program Files\Unity\Hub\Editor\2022.3.62f2\Editor\Unity.exe -batchmode -quit -projectPath D:\somei\unity\BumpySurface-v29 -logFile _outputs\unity-experiment2-toh-staircase-csv-input-cleanup.log`
- Unity exited with code 0.
- No `error CS`, `Compilation failed`, `Script errors`, `NullReferenceException`, or `Missing script` lines were found in the log.
- Searched `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity` for `m_Script: {fileID: 0}` and `Missing`; no matches were found.
- Confirmed serialized defaults:
  - `enableManualDebugControls: 0`
  - `responseOneKey: 49`
  - `responseOneAlternateKey: 262`
  - `responseTwoKey: 50`
  - `responseTwoAlternateKey: 265`
  - `outputFolder: _outputs/experiment2_toh`

Send-call-rate estimate:

- This task did not change the send path.
- The existing NoAwait target remains `Frequency 5 Hz * PointsPerCycle 100 = 500 points/s` enqueue target while stimulus is active.

## Manual check procedure

Basic checks:

1. Open `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity`.
2. Press Play and confirm no Console errors.
3. Press `T` and confirm Experimenter View appears.
4. Confirm Participant view does not show `Current View: Participant`.
5. Confirm Experimenter view shows `Current View: Experimenter`.
6. Confirm Participant instruction text uses `[S]`.
7. Confirm `M`, `3`, `4`, `A`, `D`, and `O` do not change method/theta/distance or open AUTD.
8. Confirm `1` and `2` are treated as responses, not theta changes.
9. Confirm `Keypad6` and `Keypad9` are treated as responses.
10. Confirm a CSV file is created under `_outputs/experiment2_toh/`.
11. Confirm each response adds one CSV row.

CensoredLow check:

1. Wait for a selected track with `currentDistanceMm = 0`.
2. Press `2` or `Keypad9`.
3. Confirm `boundaryWarningCount = 1`, `trackState = Active`.
4. When the same track is selected again at 0 mm, press `2` or `Keypad9` again.
5. Confirm `trackState = CensoredLow`, `finishReason = CensoredLow`.
6. Confirm CSV records both rows for the same selectedTrackId.

CensoredHigh check:

1. Wait for a selected track with `currentDistanceMm = 48`.
2. Press `1` or `Keypad6`.
3. Confirm `boundaryWarningCount = 1`, `trackState = Active`.
4. When the same track is selected again at 48 mm, press `1` or `Keypad6` again.
5. Confirm `trackState = CensoredHigh`, `finishReason = CensoredHigh`.
6. Confirm CSV records both rows for the same selectedTrackId.

NormalFinished check:

1. Watch `selectedTrackId` in Experimenter View.
2. When the same track returns, alternate One/Two responses.
3. Confirm `reversalCount` increases on direction changes.
4. Confirm `trackState = NormalFinished` at 5 reversals.
5. Confirm `trackThresholdMm` is the mean of reversal distances 3, 4, and 5.
6. Confirm CSV contains `reversalDistancesSoFar`, `trackThresholdMm`, and `trackThresholdSourceReversals = r3;r4;r5`.

## Remaining uncertainty

- Unity GUI Play-mode behavior was not manually inspected in this run.
- CSV row creation was verified by compile/static inspection, but not by running Play mode and pressing keys in the Unity editor.
- AUTD hardware/TwinCAT confirmation was not performed.

## Next phase

- Replace debug response keys with the production `1/2` selection plus Enter confirmation UI.
- Integrate participant registration with CSV metadata.
- Add Practice Mode details.
- Add Rest and Finished screen flow.
- Add production CSV schema if different from this debug staircase CSV.
- Add progress bar if required.
- Validate full flow in Unity GUI and with hardware.
