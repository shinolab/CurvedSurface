# Experiment1 PositionGuide Main Integration

Date: 2026-06-08

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide.unity`
  - New production-like scene copied from the existing Staircase scene.
  - Enables PositionGuide flow, randomization master loading, R=5..2000 extended reference mapping, finger radius 7.8 mm, Plane YZ `(0, 0.21115, 0)`, and `gapM=-0.006`.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide.unity.meta`
  - Unity meta for the new scene.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseCondition.cs`
  - Updates profile to `Experiment1_260608_PositionOnly_R5_R2000_Theta25_45_65_85_Guide`.
  - Changes display range to R=5..2000 with 25 mm semicircle threshold.
  - Changes conditions to W=10/30/50, theta=25/45/65/85, method=Position only, start=HighStart/LowStart.
  - Adds Countdown, MovementGuide, and HapticFocus states.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseTrialManager.cs`
  - Adds TrialReady -> Countdown -> MovementGuide -> HapticFocus -> Response flow.
  - Keeps tactile stimulus active through guide/focus/response.
  - Draws countdown ring, red filled guide circle, and filled virtual finger only.
  - Hides reference curve until Response phase.
  - Writes schemaVersion 3 resume snapshots and extended CSV profile columns.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseUIController.cs`
  - Adds UI text/visibility handling for Countdown, MovementGuide, HapticFocus.
  - Response phase shows C/F selection and Enter confirmation.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseRandomization.cs`
  - Updates runtime validation from 36 tracks to 24 tracks.
  - Rejects non-Position rows and display-profile mismatches.
  - Parses optional guide/display profile columns.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseLogger.cs`
  - Adds requested output CSV columns for reference display, guide, haptic focus, endpoint pause, display range, finger radius, gap, and plane.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseResumeSnapshot.cs`
  - Updates resume schema to version 3.
  - Adds display/guide/finger profile fields so old profiles are rejected.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceCurveController.cs`
  - Adds opt-in extended normalized-log display mapping.
  - Supports R<25 mm as SmallSemicircle with display width 2R, and R>=25 mm as FixedWidthArc with 50 mm display width.
- `Assets/StreamingAssets/Experiment1_Staircase/randomization_master.csv`
  - Regenerated 20 participants x 5 stages x 24 tracks = 2400 data rows.
  - Seeds are `260608001` through `260608020`.
- `Assets/StreamingAssets/Experiment1_Staircase/randomization_validation_report.md`
  - Validation report for the regenerated randomization.
- `Assets/StreamingAssets/Experiment1_Staircase/randomization_validation_report.md.meta`
  - Unity meta for the validation report.

## Verification performed

- Ran `dotnet build Assembly-CSharp.csproj --no-restore`.
  - Result: build succeeded, 0 errors.
  - Remaining warnings were pre-existing Unity/package warnings (`System.Net.Http`, `System.Security.Cryptography.Algorithms`, nullable annotations, and an async method without await).
- Validated randomization generation.
  - Rows: 2400 data rows, 2401 lines including header.
  - Per participant-stage: all 24 tracks exactly once.
  - Each 12-row half-block: W counts 4/4/4, theta counts 3/3/3/3, start counts 6/6.
  - Max run lengths: W=3, theta=3, start=2.
  - Validation report result: PASS.
- Checked scene serialized values for:
  - `enablePositionGuideFlow=1`
  - `useRandomizationMaster=1`
  - `endpointPauseSec=0.1`
  - `guideCycles=2`
  - `hapticFocusSec=5`
  - `fingerRadiusM=0.0078`
  - `planeYZ.y=0.21115`
  - `gapM=-0.006`
  - extended reference min/semicircle/max = 5/25/2000.

## Manual verification steps in Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide.unity`.
2. Confirm Manager has:
   - `fingerRadiusM = 0.0078`
   - `planeYZ = (0, 0.21115, 0)`
   - `gapM = -0.006`
3. Enter participant number P001 and start the main experiment.
4. Confirm the first main trial follows:
   - TrialReady
   - 3 s countdown ring
   - MovementGuide with red filled circle starting at left endpoint, 2 cycles, 0.1 s endpoint pauses, filled virtual finger color `#E9CB87`
   - HapticFocus with minimal `Feel the curve.`
   - Response with reference curve and C/F selection.
5. During Response, press C or F, then Enter.
6. Check the runtime CSV under `_outputs/experiment1-staircase/` includes the new columns:
   - `referenceDisplayMode`
   - `referenceDisplayWidthMm`
   - `guideHalfRangeMm`
   - `guideSpeedMmPerSec`
   - `guideCycles`
   - `hapticFocusSec`
   - `endpointPauseSec`
   - `RDisplayMinExtendedMm`
   - `RDisplaySemicircleMm`
   - `RDisplayMaxMm`
   - `fingerRadiusMm`
   - `gapM`
   - `planeYz`
7. Force endpoint responses in a debug run:
   - At x=0, press F/DecreaseX twice and confirm `CensoredMinX`, PSE x=0, R=5, direction `BelowMinX`.
   - At x=1, press C/IncreaseX twice and confirm `CensoredMaxX`, PSE x=1, R=2000, direction `AboveMaxX`.
8. Stop and resume with a schemaVersion 3 snapshot. Confirm older schemaVersion 2 or old profile snapshots are rejected.

## Send-call-rate estimate

- AUTD preset remains `NoAwait500Hz`.
- Requested point rate is approximately `Frequency * PointsPerCycle = 5 * 100 = 500 focus updates/sec`.
- Countdown is visual-only.
- PositionGuide/HapticFocus/Response keep tactile stimulus active, so active phases can enqueue up to about 500 focus sends/sec when the finger is inside the valid tactile region.

## Remaining uncertainty

- I verified compilation and serialized configuration, but did not run the Unity scene in Play mode with hardware.
- The guide display calibration uses `calibrationBarPx=300`, `calibrationBarMeasuredMm=86.3` from the tuning helper defaults; confirm this matches the monitor calibration used in the lab.
- `ResponseTimeSec` still measures from trial start, so it includes countdown, guide, focus, and response decision time. If response-only decision time is required, move the timer reset to Response entry.
