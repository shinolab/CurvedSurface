# Experiment2_ToH Debug Block Fields

## Summary

Updated the Experimenter view debug block so the requested staircase and undo fields are shown with the requested labels.

## Edited files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - Added the requested fields to the top of the `Staircase` debug section.
- `docs/codex-runs/2026-06-02_experiment2-toh-debug-block-fields.md`
  - This report.

## Reason for change

The debug block already showed many of these values, but some labels differed from the requested names and `trackOrderId` was not guaranteed to be shown from the currently selected track. The requested fields are now grouped near the top of the Staircase block for quick inspection.

## Displayed fields

- `selectedTrackId`
- `trackOrderId`
- `stageOrderIndex`
- `currentStage`
- `stageTargetReversal`
- `currentDistanceMm`
- `currentStepMm`
- `lastResponse`
- `lastDirection`
- `reversalCount`
- `reversalDistances`
- `boundaryWarningCount`
- `trackState`
- `finishReason`
- `Undo available`
- `Undo target globalTrialIndex`
- `Undo target trackId`
- `Last action`

## Manual verification steps in Unity

1. Open `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity`.
2. Enter Play Mode.
3. Switch to Experimenter view.
4. Confirm the `Staircase` debug block shows the fields listed above.
5. Run a main trial and confirm values update after selection, confirmation, and Undo.

## Verification

- Unity batchmode compile completed with exit code 0.
- Log checked: `error CS`, `Compilation failed`, `Scripts have compiler errors`, `NullReferenceException`, `Missing Script`, and `Exception` were all 0.
- Scene YAML check found no `m_Script: {fileID: 0}` Missing Script marker.

## Send-call-rate estimate

Not relevant for this UI/debug text-only change. No AUTD send logic was changed.

## Remaining uncertainty

- Visual confirmation in the Unity Game view was not performed by Codex.
