# Experiment2 ToH 4Theta Position Guide Flow

Date: 2026-06-09

## Scope

Implemented the Experiment1 PositionGuide-style flow in:

- `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_4Theta_PositionOnly.unity`

The existing `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_3Theta.unity` scene was not edited.

## Edited Files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHCondition.cs`
  - Added explicit enum values for existing trial states and appended `Countdown`, `MovementGuide`, `HapticFocus`, and `Response`.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - Added PositionGuide flow settings, timers, guide motion, overlay drawing, haptic ON/OFF sequencing, logging values, resume normalization, undo guarding, and experimenter debug fields.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHLogger.cs`
  - Added method-specific CSV columns for guide phase settings and timestamps.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs`
  - Added participant text for `Countdown`, `MovementGuide`, `HapticFocus`, and `Response`.
- `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_4Theta_PositionOnly.unity`
  - Enabled `enablePositionGuideFlow`, serialized guide settings, and changed the logger output folder.

## Source Processes Ported

From `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide_WMatchedArc.unity` and `Experiment1StaircaseTrialManager.cs`:

- Countdown timer.
- Real-size movement guide using `Experiment1DisplayMmCalibrationHelper`.
- Virtual finger sampling from screen x with gap compensation.
- Red guide circle motion with endpoint pause and half-trip counting.
- Haptic focus phase.
- Response after haptic focus.

## Trial State / Phase Flow

New PositionOnly4Theta flow:

1. `TrialReady`
2. `Countdown`
3. `MovementGuide`
4. `HapticFocus`
5. `Response`

Legacy `PracticeStimulus` and `StimulusActive` remain for scenes where PositionGuide flow is disabled.

## Guide Settings

Serialized in the target scene:

- `countdownSec = 2`
- `guideHalfRangeMm = 35`
- `guideSpeedMmPerSec = 40`
- `guideRoundTrips = 1.5`
- `endpointPauseSec = 0.1`
- `guideCircleRadiusMm = 4`
- `guideFingerRadiusM = 0.0078`
- `guideGapM = -0.006`

Motion starts at x = -35 mm and counts half-trips. With 1.5 round trips it moves:

`-35 -> +35 -> -35 -> +35`

## Haptic Focus

- `hapticFocusSec = 5`
- AUTD stimulus is ON during `HapticFocus`.

## Response ON/OFF Behavior

- `TrialReady`: OFF
- `Countdown`: OFF
- `MovementGuide`: ON
- `HapticFocus`: ON
- `Response`: ON
- After Enter confirmation, break, resume, or finish: OFF

## Logging Columns Added

Method-specific CSV rows now include:

- `guideEnabled`
- `countdownSec`
- `guideHalfRangeMm`
- `guideSpeedMmPerSec`
- `guideRoundTrips`
- `endpointPauseSec`
- `hapticFocusSec`
- `movementGuideStartedAt`
- `movementGuideEndedAt`
- `hapticFocusStartedAt`
- `hapticFocusEndedAt`
- `responseStartedAt`

Existing method-specific columns are preserved, including:

- `method`
- `thetaMaxDeg`
- `thetaMaxRad`
- `startType`
- `stimulusWidthMm`
- `distanceBeforeResponseMm`
- `dMinMm`
- `dMaxMm`
- `currentStepMm`
- `fingerRadiusMm`
- `gapMm`
- `planeY`
- `planeZ`

## Resume / Undo

Resume:

- Snapshot now records guide settings and phase timestamps.
- If interrupted during `Countdown`, `MovementGuide`, `HapticFocus`, or `Response`, the snapshot state is normalized to `TrialReady`.
- Track, staircase, randomization, stage cursor, and trial index remain unconfirmed, so the same trial is re-presented through the full new flow.

Undo:

- Undo remains scoped to the last confirmed main trial.
- During unconfirmed PositionGuide phases, Undo is disabled and does not mark the current trial answered.
- After Undo, the restored trial starts from `TrialReady`, then re-enters the new flow on `S`.

## Output Folder

Target scene logger output folder:

- `_outputs/experiment2_toh_4theta_position_only`

## Send-Call-Rate Estimate

No extra send loop was added. The new flow only controls whether the existing AUTD stimulus is active:

- OFF during `TrialReady` and `Countdown`.
- ON during `MovementGuide`, `HapticFocus`, and `Response`.

Expected send behavior remains governed by the existing `AUTDController2C2D_Experiment2ToH` requested/effective point rates shown in the experimenter debug panel.

## Verification

Static checks:

- `dotnet build CurvedSurface.sln --no-restore`: succeeded with 0 errors.
- Existing warnings remain:
  - `System.Net.Http` version conflict.
  - `System.Security.Cryptography.Algorithms` version conflict.
  - nullable annotation warnings in `TrackingAM.cs`.
  - async-without-await warning in `FixedLM.cs`.

Scene/static checks:

- Target scene contains `enablePositionGuideFlow: 1`.
- Target scene contains `countdownSec: 2`, `guideHalfRangeMm: 35`, `guideSpeedMmPerSec: 40`, `guideRoundTrips: 1.5`, `hapticFocusSec: 5`, and `endpointPauseSec: 0.1`.
- Target scene output folder is `_outputs/experiment2_toh_4theta_position_only`.
- Existing `Experiment2_ToH_3Theta.unity` did not match the new `enablePositionGuideFlow` setting.
- Randomization CSV contains Position rows for theta 25/45/65/85, dMin 0, dMax 48.

## Manual Unity Verification Steps

1. Open `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_4Theta_PositionOnly.unity`.
2. Enter Play Mode.
3. Register as `P001`.
4. Confirm practice starts and uses `S -> Countdown -> MovementGuide -> HapticFocus -> Response`.
5. Confirm the main experiment starts and uses the same flow.
6. Confirm no Strength condition is presented in the 4Theta PositionOnly flow.
7. Confirm theta values are only 25, 45, 65, and 85 degrees.
8. During one trial, confirm:
   - `TrialReady` has tactile OFF.
   - `Countdown` lasts 2 seconds.
   - `MovementGuide` shows virtual finger and red circle.
   - Red circle travels +/-35 mm at 40 mm/s for 1.5 round trips.
   - `HapticFocus` lasts 5 seconds.
   - `Response` accepts 1/2 plus Enter while tactile remains ON.
   - Tactile turns OFF after Enter confirmation.
9. Check the CSV in `_outputs/experiment2_toh_4theta_position_only/` for the new guide columns.
10. Test Undo after one confirmed main trial and confirm the restored trial re-enters the full new flow.
11. Test Resume after interrupting during a new flow phase and confirm the unconfirmed trial resumes from `TrialReady`.

## Play Mode Result

Play Mode was not run in this Codex session. Only static scene checks and `dotnet build --no-restore` were completed.

## Remaining Uncertainty

- Visual real-size accuracy still depends on the display calibration values (`calibrationBarPx = 300`, `calibrationBarMeasuredMm = 86.3`) matching the actual monitor.
- AUTD tactile timing and ON/OFF behavior should be verified with hardware in Play Mode.
- The guide overlay uses the existing Experiment1 IMGUI draw helper, so final visual layering should be checked in Unity participant view.
