# Experiment2 ToH Undo Row ID and UI Text Update

## Edited files

- `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2ToHDoubleStaircaseLogger.cs`
- `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2ToHDoubleStaircaseTrialManager.cs`
- `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2ToHDoubleStaircaseUIController.cs`

## Reason for each change

- Added CSV columns `trialRowId` and `undoTargetTrialRowId` so analysis can exclude only the exact Trial row undone, even when the same `globalTrialIndex` is retried.
- Added `csvRowIndex` and `undoTargetCsvRowIndex` for easier debugging of row provenance.
- Added runtime counters `_nextTrialRowId` and `_nextCsvRowIndex`; Trial rows consume both, Undo/Resume rows consume only `csvRowIndex`.
- Stored `nextTrialRowId` and `nextCsvRowIndex` in resume snapshots. On resume, counters continue from the snapshot; older snapshots fall back to scanning the previous CSV for max IDs.
- Kept Undo state restoration as the existing deep-copy rollback, without deleting prior Trial rows and without rewinding row ID counters.
- Changed the Undo UI text from `Undo applied: Trial x was reverted.` to `Undo applied.`.
- Replaced practice instruction text with natural English translations of the requested Japanese text.
- Changed response labels from `[1] One` / `[2] Two` to black `[1] One convex surface` / `[2] Two convex surfaces`.

## Verification performed

- Confirmed CSV header and `ToCsvLine()` both contain 67 fields.
- Confirmed `trialRowId`, `undoTargetTrialRowId`, `csvRowIndex`, and `undoTargetCsvRowIndex` are present in logger output.
- Confirmed `nextTrialRowId` and `nextCsvRowIndex` are present in resume snapshot data.
- Confirmed Undo row creation writes `undoTargetTrialRowId` and `undoTargetCsvRowIndex` from the last confirmed Trial row.
- Confirmed Undo restoration does not restore or decrement row ID counters, so a retried Trial with the same `globalTrialIndex` will receive a new `trialRowId`.
- Confirmed old visible strings `Undo applied: Trial`, standalone `[1] One` / `[2] Two`, and `Select One or Two` are no longer used in the target scripts.

## Manual verification steps in Unity

1. Open `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2_ToH_4Theta_DoubleStaircase.unity`.
2. Run a short Main session and confirm Trial rows have non-empty `csvRowIndex` and `trialRowId`.
3. Confirm one Trial, press `U`, and confirm the Undo row has `undoTargetTrialRowId` equal to the undone Trial row's `trialRowId`.
4. Redo the same `globalTrialIndex` and confirm its `trialRowId` differs from the undone Trial row.
5. Stop during Main, resume from snapshot, and confirm new Trial rows continue with non-duplicated `trialRowId`.
6. Confirm Practice screens show the updated English text.
7. Confirm response labels are black and read `[1] One convex surface` and `[2] Two convex surfaces`.
8. Confirm TrialReady after Undo shows only `Undo applied.`.

## Send-call-rate estimate

- No AUTD controller or haptic loop logic was changed.
- Requested focus update rate remains the scene default estimate: `Frequency=5` and `PointsPerCycle=100`, approximately `500` focus updates/sec while stimulus is active.
- The logging/UI changes add no AUTD sends.

## Remaining uncertainty

- Unity Editor was not launched in this run, so compile-time and runtime UI layout still need confirmation in Unity.
- Existing resume snapshots created before this change do not contain `nextTrialRowId`; fallback scanning handles new-format CSVs and uses `lastCompletedTrialIndex + 1` otherwise.
