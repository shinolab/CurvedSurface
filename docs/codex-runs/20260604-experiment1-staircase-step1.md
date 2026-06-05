# Experiment 1 Staircase Step 1 Run Report

Date: 2026-06-04

## Summary

Implemented a minimal 2AFC staircase flow for Experiment 1 in a duplicated scene:

- New scene: `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase.unity`
- Source scene preserved: `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`
- Unity batchmode compile completed successfully.

## Edited Files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceCurveController.cs`
  - Added `SetNormalizedLogRadiusX(float x)` plus x/R-display conversion helpers.
  - Reason: staircase uses `x = normalizedLogRadius`; the existing curve controller only exposed manual radius/control adjustment.

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseCondition.cs`
  - Added response/direction/state enums, 36-track generation, step schedule, reversal detection, x update, and PSE calculation.
  - Reason: keep staircase state independent from the 260603 free-adjustment flow.

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseLogger.cs`
  - Added CSV logger with core analysis columns plus future Step 2 extension columns.
  - Reason: each Enter-confirmed response must be reconstructable from CSV.

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseUIController.cs`
  - Added minimal participant/experimenter UI for TrialReady, StimulusActive, selected 1/2 response, and debug overlay.
  - Reason: main staircase flow should not show Up/Down free-adjustment instructions.

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseTrialManager.cs`
  - Added simple runtime flow: generate/shuffle tracks, show reference curve, start/stop AUTD, collect 1/2 response, confirm with Enter, update staircase, log CSV, advance until all tracks finish.
  - Reason: implement the Step 1 end-to-end staircase loop while reusing existing Experiment1 tactile generation.

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase.unity`
  - Duplicated the existing Experiment1 scene and swapped Manager components to the Staircase TrialManager/UI/Logger.
  - Reason: preserve the existing 260603 free-adjustment scene.

- Added Unity `.meta` files for the new folder, scene, and scripts.
  - Reason: keep Unity GUID references stable.

## Verification

- Ran Unity batchmode compile:
  - Command used Unity 2022.3.62f2 with project path `D:\somei\unity\BumpySurface-v29`.
  - Log: `_outputs/unity-compile-experiment1-staircase.log`
  - Result: compile succeeded, `Tundra build success`.
  - Observed warnings were pre-existing unrelated warnings in `TrackingAM`, `Simple12AUTDs`, `SimpleSTM`, and `FixedLM`.

## Manual Verification Steps In Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase.unity`.
2. Press Play.
3. Confirm the screen starts at TrialReady and shows a reference curve plus `Press [S] or [Space] to start`.
4. Confirm the debug overlay in Experimenter mode reports `trackCount: 36`.
5. Press `S` or `Space`; confirm AUTD stimulus becomes active and the reference curve remains visible.
6. Press `1`, then `Enter`; confirm x decreases or clamps at 0, CSV gains one row.
7. Press `2`, then `Enter`; confirm x increases or clamps at 1, CSV gains one row.
8. Alternate `1`/`2` on a track and confirm reversal count increases only on direction changes, not on the first response.
9. Continue a track to 5 reversals and confirm it becomes `Finished` and PSE columns are populated from reversals 3-5.
10. Confirm CSV is created under `_outputs/experiment1-staircase/`.
11. Open the original `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity` and confirm its free-adjustment flow still compiles and is not overwritten.

## Send-Call-Rate Estimate

The AUTD generation path was intentionally reused without changing `AUTDController1C2D_Experiment1`.

- Default preset remains `NoAwait500Hz`.
- Requested point/send loop rate estimate while stimulus is active: `Frequency * PointsPerCycle = 5 * 100 = 500 Hz`.
- Actual runtime rates are captured in CSV columns `actualLoopRate`, `actualEnqueueRate`, and `effectiveLmFrequencyHz` at response confirmation.

## Remaining Uncertainty

- Interactive Play mode with real AUTD hardware was not performed in this run; only Unity batchmode compile/import was verified.
- Participant registration remains minimal for Step 1: `participantId`, `sessionId`, and seed are Inspector fields.
- No production `randomization_master.csv`, strict P001-P020 fixed randomization, undo, retake, practice, or rest screens were implemented, matching Step 1 scope.
- Endpoint censoring is not implemented; repeated outward responses at x=0 or x=1 can stall a track until the response direction reverses.
