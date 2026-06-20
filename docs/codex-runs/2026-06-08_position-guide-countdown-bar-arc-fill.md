# PositionGuide Countdown Bar And Arc Fill

Date: 2026-06-08

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseTrialManager.cs`
  - Shows the endpoint bar, left/right ticks, center tick, red guide circle, and virtual finger during Countdown.
  - Keeps the red guide circle at the left endpoint during Countdown.
  - Keeps the virtual finger linked to the actual mouse/finger input during Countdown and MovementGuide.
  - Shows the same endpoint bar during MovementGuide.
  - Changes guide cycles to 3 round trips.
  - Keeps tactile output off during Countdown and MovementGuide, then turns tactile on at HapticFocus and keeps it on through Response.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide.unity`
  - Sets `guideCycles=3`.
  - Adds explicit guide bar colors.
  - Raises reference arc `sampleCount` from 64 to 192 for smoother rendering.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceArcGraphic.cs`
  - Replaces separate per-segment quad rendering with a continuous thick polyline strip mesh.
  - This removes the white wedge/gap artifacts caused by disconnected segment joins.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseRandomization.cs`
  - Updates optional `guideCycles` fallback from 2 to 3.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseResumeSnapshot.cs`
  - Updates default `GuideCycles` in schemaVersion 3 snapshots from 2 to 3.
- `Assets/StreamingAssets/Experiment1_Staircase/randomization_master.csv`
  - Updates all `guideCycles` values to 3 without changing row order.
- `Assets/StreamingAssets/Experiment1_Staircase/randomization_validation_report.md`
  - Records guide cycles as 3.

## Manual verification steps in Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide.unity`.
2. Start a main trial.
3. During Countdown, confirm:
   - tactile is off;
   - endpoint bar with left/right ticks is visible;
   - red guide circle is fixed at the left endpoint;
   - virtual finger is visible and follows the real input.
4. During MovementGuide, confirm:
   - tactile remains off;
   - endpoint bar remains visible;
   - red guide circle moves for 3 round trips;
   - virtual finger continues following input.
5. During HapticFocus, confirm tactile turns on and the guide/bar disappear.
6. During Response, confirm tactile remains on and the reference arc is solid without white join gaps.

## Verification performed

- Ran `dotnet build Assembly-CSharp.csproj --no-restore`.
  - Result: succeeded, 0 errors.
  - Existing Unity/package warnings remain.
- Rechecked randomization CSV:
  - rows: 2400
  - `guideCycles`: all 3
  - per participant-stage track coverage: PASS
  - half-block W/theta/start balance: PASS
- Ran `git diff --check` on the touched files.
  - Result: no whitespace errors in the touched files.

## Send-call-rate estimate

- Countdown and MovementGuide are tactile-off, so expected focus send rate during those phases is 0 active tactile sends/sec.
- HapticFocus and Response use the existing `NoAwait500Hz` preset, so active phases can enqueue about 500 focus updates/sec when the finger is in the valid tactile region.

## Remaining uncertainty

- I verified compilation and serialized values, but did not run Unity Play Mode or AUTD hardware.
- The continuous strip mesh should remove the visible white join gaps; final visual confirmation should be done in the Unity game view at the actual experiment resolution.
