# Experiment 1 curvature double staircase Phase 1 - 2026-06-10

## Summary

Implemented the Phase 1 minimum main experiment for Experiment 1 in the nested Unity project under `CurvedSurface/`.

This implementation is isolated from the existing WMatchedArc scene and old Staircase runtime flow. It adds a new scene, new folder, and dedicated scripts for the curvature-axis double staircase.

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase.meta`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase.unity`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase.unity.meta`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseCondition.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseCondition.cs.meta`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseLogger.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseLogger.cs.meta`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseTrialManager.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseTrialManager.cs.meta`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseUIController.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseUIController.cs.meta`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureReferenceView.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureReferenceView.cs.meta`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureTempoGuideView.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureTempoGuideView.cs.meta`
- `docs/codex-runs/2026-06-10_experiment1-curvature-double-staircase-phase1.md`

## Reason for each change

- New folder and scene: created the requested isolated Phase 1 scene without modifying the existing WMatchedArc scene.
- `Experiment1CurvatureDoubleStaircaseCondition.cs`: added curvature-axis condition, Low/High staircase track state, C/F update direction, 6 reversal finish, and last 4 reversal PSE logic.
- `Experiment1CurvatureDoubleStaircaseTrialManager.cs`: added participant-number seeded condition shuffle, Practice 1/2/3, TrialReady -> Response flow, Low/High random presentation within each condition, breaks after conditions 2/4/6, and Finished after condition 8.
- `Experiment1CurvatureDoubleStaircaseLogger.cs`: added a dedicated CSV writer with kappa/R/reversal/PSE/responseTime/AUTD-rate columns and no log-normalized `x` or finger-speed columns.
- `Experiment1CurvatureDoubleStaircaseUIController.cs`: added lightweight Phase 1 UI for registration, practice, main response, break countdown, and debug status.
- `Experiment1CurvatureReferenceView.cs`: added direct `kappaDisplay` visual reference drawing with 30 mm target width and W-specific scale bar.
- `Experiment1CurvatureTempoGuideView.cs`: added the upper-right circle + bar tempo guide at 40 mm/s with W-specific range and endpoint pause.
- Scene wiring: duplicated PositionGuide as the base scene, disabled old Staircase runtime components only in the new scene, and attached the new Phase 1 components.

## Scope exclusions

- Finger velocity measurement was not implemented.
- No `meanFingerSpeedMmPerSec`, `validTrackingSampleCount`, `trackingValidRatio`, trajectory, or sweep-speed CSV columns were added.
- Undo and Resume were not implemented in Phase 1.
- Package versions, ProjectSettings, existing scenes, and existing Staircase scripts were not edited by this task.

## Static verification performed

- Confirmed the new folder contains the new scene and six dedicated scripts.
- Confirmed the new scene references the new script GUIDs.
- Confirmed the copied old StaircaseTrialManager, StaircaseUIController, StaircaseLogger, and old ReferenceCurveController components are disabled in the new scene.
- Confirmed no forbidden finger-speed or old `xBeforeResponse` columns appear in the new folder.
- Confirmed the CSV header includes `kappaBeforeResponse`, `RDisplayBeforeResponseMm`, reversal, PSE, `responseTimeSec`, and AUTD rate/send columns.

Unity Editor was not launched from Codex because doing so may modify `Library`, `Logs`, or `UserSettings`.

## Manual verification steps in Unity

1. Open `CurvedSurface/` as the Unity project.
2. Open `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase.unity`.
3. Enter Play Mode and verify participant registration appears.
4. Enter a participant number and session ID, then press Space.
5. Verify Practice 1 starts with haptics on during TrialReady and advances with Space.
6. Verify Practice 1/2/3 Response accepts `Keypad7` for C, `Keypad4` for F, and confirms with Enter.
7. Verify Practice 2 and 3 show the tempo guide, with W=30 using +/-15 mm and W=10 using +/-5 mm.
8. Verify the main experiment shows `Condition x / 8` and starts Response with `Keypad0`.
9. Verify each main Response shows a direct-kappa visual arc, W-specific scale bar, C/F instructions, and tempo guide.
10. Verify each condition alternates unfinished Low/High tracks randomly, and the remaining track continues alone after the other finishes.
11. Verify each Low/High track finishes at 6 reversals and the CSV row contains track PSE from the last 4 reversals.
12. Verify condition PSE appears after both Low and High finish.
13. Verify breaks appear after conditions 2, 4, and 6 with a 3 minute countdown and Space-to-continue.
14. Verify condition 8 ends in Finished.
15. Inspect `_outputs/experiment1-curvature-double-staircase/*.csv` and confirm there are no finger-speed columns.

## Send-call-rate estimate

No AUTD send logic was changed. The new manager only toggles `AUTDController1C2D_Experiment1.SetStimulusActive`.

With the existing `NoAwait500Hz` preset in the PositionGuide base scene, the requested point/send cadence is approximately:

- `Frequency = 5 Hz`
- `PointsPerCycle = 100`
- requested point rate = `5 * 100 = 500 focus sends/sec` during active haptic periods

The actual loop/enqueue/effective LM frequency values are captured per main trial in CSV as `actualLoopRate`, `actualEnqueueRate`, and `effectiveLmFrequencyHz`.

## Remaining uncertainty

- Unity compilation and Play Mode were not run by Codex to avoid editor-generated filesystem changes.
- The visual reference uses the same geometry-safe behavior as the direct-curvature tuning reference: for radii smaller than half of 30 mm, the drawable arc is clamped to a valid small semicircle while the experiment variable remains direct `kappaDisplay`.
- The OnGUI UI is intentionally minimal for Phase 1; visual polish can be improved after confirming the end-to-end experimental flow.
