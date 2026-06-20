# Expt2 Current Understanding Before Implementation

Date: 2026-06-10

## Scope

This was an inspection-only pass for the nested Unity project:

- `D:\somei\unity\AUTDv29-CurveSurfaces\CurvedSurface`

The outer project with the same folder names was not treated as the implementation target after the user clarified the nested structure.

The supplied plan was read from:

- `G:\My Drive\Research\conference\ToH2026\Plan\Expt2\Expt2-PlanBeforeImplement-260610.md`

User update applied on top of that plan:

- Tempo guide scale bar should be removed.
- Tempo guide movement width should be fixed at 30 mm.
- Tempo guide speed should be fixed at 40 mm/s.

## Current Implementation Summary

The active Experiment 2 candidate is:

- `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_4Theta_PositionOnly.unity`

The scene is a copied experiment scene using the shared scripts under:

- `Assets/Scenes/Experiment2_ToH/`

Current `PositionOnly4Theta` support is already present:

- Profile enum: `PositionOnly4Theta`.
- Method: `Position` only.
- Theta values: 25, 45, 65, 85 deg.
- Width W: 10 mm.
- Distance range: 0..48 mm.
- LowStart: 0 mm.
- HighStart: 24 mm.
- Track count: 8 tracks, meaning 4 theta values x 2 starts.
- Randomization CSV path: `Assets/StreamingAssets/Experiment2_ToH_4Theta_PositionOnly/randomization_master.csv`.
- Runtime output folder: `_outputs/experiment2_toh_4theta_position_only`.

Current staircase differs from the new plan:

- Target reversals are still 5.
- Threshold is still mean of reversals 3, 4, and 5.
- Step schedule is still 4 -> 2 -> 1 mm for Position-only.
- Stage count is still 5.
- Scheduler still advances by reversal stage across all active tracks, not condition-by-condition completion.

Current trial flow differs from the new plan:

- Current main flow with position guide enabled is:
  - `TrialReady`
  - `Countdown`
  - `MovementGuide`
  - `HapticFocus`
  - `Response`
- New plan wants:
  - `TrialReady`
  - `Response`

Current haptic gating:

- `TrialReady`: off.
- `Countdown`: off.
- `MovementGuide`: off.
- `HapticFocus`: on.
- `Response`: on.
- Practice 1 explanation is a special tactile-on visual/tactile confirmation phase.

Current tempo/position guide:

- Serialized scene value `guideHalfRangeMm` is 30.
- This means the current guide moves from -30 mm to +30 mm, so the displayed travel width is 60 mm.
- Serialized `guideSpeedMmPerSec` is 40.
- Serialized `guideRoundTrips` is 1.5.
- Serialized `endpointPauseSec` is 0.1.
- Current drawing still includes the guide bar and endpoint ticks.

Current break behavior:

- `PositionOnly4Theta` enters a short break after completed stage 0, meaning after the first reversal stage is complete.
- The new plan wants a break after Condition 2 / 4 completes, so this needs to move from stage-based to condition-completion-based.

Current participant progress:

- Participant UI still shows approximate progress / progress bar style status.
- The new plan wants condition-level progress such as `Condition 1 / 4`.

Current practice:

- Practice 1: theta 85 deg, d 24 mm, expected Two, special visual/tactile explanation then direct Response.
- Practice 2: theta 85 deg, d 0 mm, expected One, currently uses the five-phase position-guide flow.
- Practice 3: theta 85 deg, d 9 mm, ambiguous, currently uses the five-phase position-guide flow.

Current CSV logging:

- Existing method-specific guide columns include:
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
- Existing staircase columns include float distance and step fields, including `distanceBeforeResponseMm`, `currentStepMm`, `distanceAfterResponseMm`, `reversalDistancesSoFar`, and `trackThresholdMm`.
- New plan-specific columns such as condition progress labels, target reversal range 3..6, response duration, and fixed tempo-guide policy are not yet represented exactly.

## Implementation Map For The Next Pass

Likely files to edit for the new plan:

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHCondition.cs`
  - Change `PositionOnly4Theta` target reversals from 5 behavior to 6 behavior.
  - Change threshold to mean of reversals 3, 4, 5, and 6.
  - Change step schedule for this profile to 2 -> 1 -> 0.5 mm.
  - Update schedule labels.

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - Replace stage-based all-track scheduler with condition-by-condition scheduler for `PositionOnly4Theta`.
  - Keep LowStart and HighStart as the two active tracks inside each theta condition.
  - Remove or bypass Countdown, MovementGuide, and HapticFocus for the new main flow.
  - Make `Response` start immediately after `TrialReady`.
  - Keep haptics on during Response.
  - Keep tempo guide visible during Response.
  - Move break trigger to after Condition 2 / 4 completion.
  - Add response duration timing and condition progress logging.
  - Update undo/resume so unconfirmed Response trials resume safely from `TrialReady`.

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs`
  - Replace approximate progress text with `Condition x / 4` for the new profile.
  - Update break screen to the 3-minute break wording and timer.
  - Update main instruction text to match the simplified flow.

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHLogger.cs`
  - Add or rename columns for condition progress, fixed tempo guide policy, 6-reversal threshold metadata, response timing, and condition completion state.

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHRandomizationLoader.cs`
  - Current CSV order is an 8-track order reused across reversal stages.
  - New condition-by-condition flow may only need theta-condition order plus Low/High order inside each condition, or it may keep the existing CSV but interpret it differently.

- `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_4Theta_PositionOnly.unity`
  - If the serialized guide values remain scene-owned, update them only in this copied scene.
  - Do not edit the old 3-theta scene.

## Edited Files

- `docs/codex-runs/2026-06-10_expt2-current-understanding-before-implementation.md`

## Reason For Each Change

- Added this inspection report to satisfy the repository reporting requirement and to capture the current implementation state before the next implementation pass.

No C# scripts, Unity scenes, packages, ProjectSettings, or runtime output files were edited in this pass.

## Verification Performed

- Read the supplied Expt2 plan.
- Confirmed the target is the nested `CurvedSurface` Unity project.
- Inspected current git status and noted existing user/uncommitted changes.
- Inspected current reports under `docs/codex-runs/`.
- Inspected current Experiment2_ToH scripts and the copied 4-theta scene.
- Inspected the Position-only 4-theta randomization CSV and generator.
- Did not run Unity.
- Did not run `dotnet build`, because build tools may write into `obj/` and the repository instructions say not to edit `obj/`.

## Manual Verification Steps In Unity

1. Open `D:\somei\unity\AUTDv29-CurveSurfaces\CurvedSurface\Assets\Scenes\Experiment2_ToH_3Theta\Experiment2_ToH_4Theta_PositionOnly.unity`.
2. Confirm the trial manager profile is `PositionOnly4Theta`.
3. Enter Play Mode with participant `P001`.
4. Confirm the current implementation still uses the five-phase flow before the next implementation pass.
5. Confirm current Debug shows target reversals/stage behavior consistent with the existing stage scheduler.
6. Confirm current guide travel is -30..+30 mm if `guideHalfRangeMm` remains 30.
7. Confirm current MovementGuide still shows the guide bar and endpoint ticks.
8. Confirm current haptics are off in TrialReady, Countdown, and MovementGuide, and on in HapticFocus and Response.
9. Confirm the current break appears after the first reversal stage, not after Condition 2 / 4.
10. After implementation, repeat the same scene and confirm the new flow is TrialReady -> Response only, with fixed tempo guide inside Response.

## Send-Call-Rate Estimate

No send-loop code was edited in this inspection pass.

Current AUTD settings in `AUTDController2C2D_Experiment2ToH.cs` are:

- `Frequency = 5`
- `PointsPerCycle = 100`
- Requested point/enqueue cadence is therefore about 500 points/s while output is active.

The controller uses `NoAwaitFireAndForget` with `LatestOnlySingleSender` by default, so actual completed send rate may be lower and should be checked through `ActualLoopRate`, `ActualEnqueueRate`, `EffectiveLmFrequencyHz`, queued sends, dropped sends, and faulted sends in the experimenter/debug view.

The new plan should not require a new send loop if it only changes phase gating and UI guide drawing. It will likely increase active haptic time because Response begins immediately and remains active until confirmation.

## Remaining Uncertainty

- The phrase "movement width 30 mm" needs one implementation decision:
  - If it means total travel width is 30 mm, `guideHalfRangeMm` should become 15.
  - If it means half range is 30 mm, the current serialized value already represents -30..+30 mm, total 60 mm.
- Whether randomization should still be participant-balanced through a CSV, or simply condition-order balanced, should be decided before changing the scheduler.
- The new 3-minute break timer has not been implemented yet; current break is only a short instruction screen.
- Play Mode and AUTD hardware were not exercised in this pass.
