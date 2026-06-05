# Experiment2_ToH Undo Last Trial

## Summary

Added a one-step manual undo for the last confirmed main-experiment trial in `Experiment2_ToH`.

Undo uses a full pre-confirmation snapshot instead of reverse-applying deltas. Pressing `Backspace` or `U` during the main experiment restores the selected track, distance, stage, staircase state, randomization selection state, and global trial index to the state immediately before the last Enter confirmation.

Practice undo is intentionally disabled.

## Edited files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - Added undo snapshot capture, restore, input handling, undo CSV row writing, and experimenter debug fields.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHLogger.cs`
  - Added CSV columns for Trial/Undo row typing and undo target metadata.
- `docs/codex-runs/2026-06-02_experiment2-toh-undo-last-trial.md`
  - This report.

## Snapshot design

The snapshot is captured immediately before applying a confirmed main-trial response.

Global snapshot fields:

- `trialState`
- `trialPhase`
- `currentStage`
- `previousConditionId`
- `stageCandidateCount`
- `staircaseComplete`
- `nextGlobalTrialIndex`
- `selectedTrackId`
- `selectedResponse`
- `responseSelectedAt`
- selected randomization entry and whether it is valid

Track snapshot fields are deep-copied for all 16 tracks:

- `trackId`
- `trackOrderId`
- `conditionId`
- `method`
- `thetaMaxRad`
- `startType`
- `currentDistanceMm`
- `currentStepMm`
- `dMinMm`
- `dMaxMm`
- `lastResponse`
- `lastDirection`
- `currentDirection`
- `reversalCount`
- `reversalDistances`
- `trialCountInTrack`
- `trialCountInStage`
- `boundaryWarningCount`
- `trackState`
- `finishReason`
- `trackThresholdMm`
- `trackThresholdSourceReversals`

`reversalDistances` is copied into a new list on capture and restored into a new list, so the restored state does not share the mutated list reference.

## Undo key

Undo keys:

- `Backspace`
- `U`

Undo is accepted only in:

- `TrialReady`
- `StimulusActive`
- `Finished`

Registration and Practice states do not respond to undo.

## CSV undo row

The CSV schema now includes:

- `rowType`
- `isUndoRow`
- `undoTargetGlobalTrialIndex`
- `undoTargetTrackId`
- `undoReason`

Normal rows write:

- `rowType = Trial`
- `isUndoRow = 0`
- undo target columns empty

Undo rows write:

- `rowType = Undo`
- `isUndoRow = 1`
- `undoTargetGlobalTrialIndex = snapshot target globalTrialIndex`
- `undoTargetTrackId = snapshot target trackId`
- `undoReason = ManualUndo`

Undo rows are appended. Previous Trial rows are not deleted or edited.

After undo, `nextGlobalTrialIndex` is restored to the snapshot value, so the redone Trial row uses the same `globalTrialIndex` as the undone Trial row. Analysis should use `rowType=Undo` to invalidate the previous Trial row.

## Finished undo behavior

Undo is allowed from `Finished` if a main-trial snapshot exists.

When undoing from `Finished`:

- stimulus is stopped
- `staircaseComplete` is restored from the snapshot
- all track states are restored to pre-confirmation values
- selected track is restored
- manager condition/distance is reapplied
- state returns to `TrialReady`
- progress returns according to the restored stage state
- an Undo row is appended to CSV

## What was not changed

- NoAwait lockless send implementation
- SendStaticSafely lockless behavior
- `openAutdOnStart`
- WTheta haptic geometry
- Position / Strength geometry
- Curve / Plane / Finger visual logic
- Practice Mode flow or conditions
- Registration UI
- Headphone instruction
- Main instruction
- response key mapping
- stimulus key mapping
- randomization loader
- `randomization_master.csv`
- stage-local track priority order
- 1-up 1-down response update rule
- reversal definition
- endpoint censoring 2-confirm rule
- stage-synchronized interleaving
- Finished transition condition
- manual method/theta/distance controls
- manual AUTD open gating

## Verification

- Static code review confirmed snapshot restore uses a fresh `Experiment2ToHTrack` object per saved track.
- Static code review confirmed `reversalDistances` is deep-copied on capture and restore.
- CSV schema now has 69 columns; added Trial/Undo row fields are present in the header and row output.
- Normal main Trial rows set `rowType=Trial`.
- Practice rows set `rowType=Trial`; Practice undo is not enabled.
- Undo rows set `rowType=Undo`, `isUndoRow=1`, and `undoReason=ManualUndo`.
- Searched `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity`; no `m_Script: {fileID: 0}` Missing Script marker was found.
- Unity Editor was already open, so a second batchmode project open was not run.
- Checked the current Unity Editor log tail; no `error CS`, `Compilation failed`, `Scripts have compiler errors`, `NullReferenceException`, `Missing Script`, or `Exception` matches were found in the inspected tail.
- A `dotnet build` attempt was not usable because only the .NET runtime is installed; no .NET SDK is available.

## Manual check procedure

1. In Unity Play Mode, proceed through Registration, Practice, Headphone, and Main instruction.
2. Confirm one main trial with `S -> 1 -> Enter`.
3. Confirm CSV has a `rowType=Trial` row.
4. Press `Backspace` or `U`.
5. Confirm state returns to `TrialReady`.
6. Confirm `stimulusActive=false`.
7. Confirm selected track, distance, stage, reversal count, and reversal distances return to pre-confirmation values.
8. Confirm CSV has a new `rowType=Undo` row.
9. Redo the same trial with `S -> 2 -> Enter`.
10. Confirm CSV sequence is `Trial`, `Undo`, `Trial`.
11. Repeat around a reversal and confirm `reversalCount` / `reversalDistances` restore correctly.
12. Repeat after endpoint censoring and confirm censored state restores to the pre-confirmation track state.
13. Repeat immediately after `Finished` and confirm it returns to `TrialReady`.

## Remaining uncertainty

- GUI Play Mode was not manually exercised by Codex.
- AUTD hardware behavior was not tested.
- Finished-after-undo behavior was implemented by snapshot restore and should be manually checked in Unity.

## Next phase

- Manually validate normal, reversal, censored, and Finished undo paths in Unity.
- Decide whether analysis scripts should explicitly collapse `Trial -> Undo -> Trial` groups by `globalTrialIndex`.
