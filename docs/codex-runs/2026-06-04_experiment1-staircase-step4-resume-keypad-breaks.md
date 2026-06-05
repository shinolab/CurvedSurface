# Experiment1 Staircase Step4 Resume / Keypad0 / Breaks

## Summary

Implemented Step4 for `Experiment1_OneCurveCurvature_Staircase`: Keypad0 progression, clearer experimenter direction debug, breaks after Stage 0/1/2/3, and resume snapshot / restore support.

Unity batchmode script compilation completed successfully:

```text
_outputs/unity-compile-experiment1-staircase-step4-resume-keypad-breaks.log
```

Remaining warnings are pre-existing unrelated warnings from other scenes/scripts (`TrackingAM`, `Simple12AUTDs`, `SimpleSTM`, `FixedLM`).

## What Was Kept

- NoAwait500Hz
- LatestOnlySingleSender
- AUTD send backend
- tactile geometry
- Position / Strength tactile generation
- staircase x update logic
- step schedule 0.32 -> 0.08 -> 0.02
- targetReversals = 5
- PSE calculation
- stage-synchronized progression logic
- randomization_master.csv contents
- C/F response mapping
- CSV Trial row header/schema
- Step3 practice conditions and progress calculation

## What Was Changed

- Participant-facing progress key changed from S to Keypad0.
- `allowLegacySStartKeyForDebug = false` was added; S only works as a debug progression key when enabled.
- Experimenter debug overlay now shows selected key/code/label, selected direction, last response code, last direction after response, previous/current direction, recommended key, and recommendation reason.
- Break timing changed to after completing Stage 0, Stage 1, Stage 2, and Stage 3.
- Added `ResumeConfirmation`.
- Added `.resume.json` snapshot save/restore.
- Resume starts a new `_resume_` CSV and writes a first `rowType=Resume` row.
- Breaks write `rowType=Break` rows using the existing CSV columns.

## Resume Snapshot Schema

The snapshot file is written beside the active CSV:

```text
experiment1_staircase_{participantId}_{sessionId}_{timestamp}.resume.json
experiment1_staircase_{participantId}_{sessionId}_resume_{timestamp}.resume.json
```

Top-level fields include:

```text
schemaVersion
experimentName
participantId
sessionId
randomSeed
currentState
currentStage
stageOrderIndex
stageCursor
globalTrialIndex
activeTrackId
selectedResponseCode
selectedResponseKey
selectedResponseLabel
completedBreakStages
approxProgressPercent
completedProgressUnits
totalProgressUnits
randomizationCsvPath
randomizationCsvIdentifier
currentCsvPath
resumedFromCsvPath
resumedFromSnapshotPath
savedAt
snapshotReason
tracks
```

Each track snapshot stores the 36 track states, including current x, step, reversal state, PSE values, trialsSinceLastReversal, censor metadata, totalResponseCountForTrack, lastResponseCode, lastDirectionAfterResponse, and lastUpdatedGlobalTrialIndex.

## Resume Validation

Resume validates:

- snapshot file exists
- schemaVersion = 1
- experimentName = `Experiment1_OneCurveCurvature_Staircase`
- participantId matches the scene participant number / `P001` style id
- sessionId matches the scene session id
- SHA256 of current `randomization_master.csv` matches the snapshot identifier
- tracks count = 36
- track ids are unique positive values
- currentStage is 0..4
- globalTrialIndex is valid

If validation fails, resume is aborted before practice/main flow starts.

## Break Schedule

Break stages are now:

```text
after Stage 0
after Stage 1
after Stage 2
after Stage 3
```

Stage 4 completion goes directly to Finished. Break screens stop AUTD stimulus and resume with Keypad0.

## CSV Behavior

The existing CSV header is unchanged. `Trial`, `Undo`, and `Abort` rows keep the previous schema.

New non-Trial rows:

- `rowType=Resume`
- `rowType=Break`

Resume/Break metadata such as progress and resumed-from paths is stored in `censorType` for those non-Trial rows so Trial row parsing remains stable.

## Edited Files

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseCondition.cs`
  - Added `ResumeConfirmation` and track metadata for debug/snapshot.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseResumeSnapshot.cs`
  - Added resume snapshot serializable schema and track restore helpers.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseResumeSnapshot.cs.meta`
  - Unity-generated meta file for the new script.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseTrialManager.cs`
  - Added Keypad0 progression, resume restore/validation, snapshot writes, Resume/Break rows, break stages 0/1/2/3, and direction debug.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseUIController.cs`
  - Updated participant-facing text to Keypad0 and added ResumeConfirmation display.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseLogger.cs`
  - Added optional run tag so resume CSV filenames include `_resume_`.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase.unity`
  - Serialized `allowLegacySStartKeyForDebug`, `enableResumeFromSnapshot`, and `resumeSnapshotPath` defaults.

## Send-Call-Rate Estimate

No AUTD send logic was changed. Scene values remain:

```text
preset: 1
sendMode: 1
noAwaitBackend: 1
Frequency: 5
PointsPerCycle: 100
LMRadius: 0.003
dropFocusSendsWhenInactive: 1
resendStaticEveryLoop: 0
showRuntimeInfo: 0
enableSendDiagnostics: 0
```

Expected requested point/send cadence remains 5 Hz x 100 points = 500 points/s with the existing NoAwait500Hz / LatestOnlySingleSender path.

## Manual Verification Steps

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase.unity`.
2. Play with `enableResumeFromSnapshot=false`.
3. Register participant `1` and press Space.
4. Verify Practice, Headphone Instruction, Main Instruction, TrialReady, and Break screens show Keypad0 text, not S text.
5. Press Keypad0 through practice/instructions/main TrialReady.
6. Verify S does not progress by default.
7. Run a few C/F responses and verify experimenter view shows Previous direction, Selected direction, Recommended key, and Recommended reason.
8. Confirm `.resume.json` is created after confirmed Trial rows.
9. Continue until Stage 0, 1, 2, and 3 completion and verify a Break screen appears after each.
10. Confirm Break screen stops AUTD stimulus and resumes with Keypad0.
11. Stop Play, set `enableResumeFromSnapshot=true`, and paste a `.resume.json` path into `resumeSnapshotPath`.
12. Play and verify ResumeConfirmation appears.
13. Press Keypad0 to resume; verify practice is skipped and TrialReady is reached.
14. Verify a new `_resume_` CSV is created and starts with `rowType=Resume`.
15. Confirm additional Trial rows append to the new resume CSV.
16. Test randomization mismatch by changing the snapshot identifier or using an incompatible snapshot and verify resume is rejected.

## Remaining Uncertainty

- I verified script compilation in Unity batchmode, but did not perform an interactive Play Mode run with hardware.
- Resume/Break metadata is stored in `censorType` for non-Trial rows to keep the existing Trial CSV header stable.
- Resume from an Abort snapshot is implemented, but should be manually checked for the exact desired experimenter workflow.
