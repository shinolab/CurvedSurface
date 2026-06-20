# Expt2 Double Staircase Implementation Feasibility

Date: 2026-06-10

## Summary

The attached implementation plan is feasible. The safest route is to follow the plan's new-folder approach and build a dedicated Experiment 2 double-staircase scene and class set, instead of continuing to mutate the existing `Experiment2_ToH` runtime profile in place.

Recommended new folder:

- `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/`

Recommended new scene:

- `Experiment2_ToH_4Theta_DoubleStaircase.unity`

## Why This Is Feasible

The latest Experiment 1 curvature double staircase implementation already contains most of the desired control structure:

- Participant number registration with `P001..` style conversion.
- Condition-order CSV loading.
- Condition object containing Low/High tracks.
- Condition-seeded online Low/High selection.
- TrialReady -> Response flow.
- Practice flow.
- Condition progress text.
- Break UI with timer.
- Resume snapshot and resume CSV behavior.
- Undo by deep-copy snapshot.
- T-toggle debug overlay, hidden by default.
- Dot-only tempo guide in the upper-right.

Experiment 2 can reuse that structure while replacing the adaptive variable and haptic condition application:

- Experiment 1 adaptive variable: `kappaDisplay`.
- Experiment 2 adaptive variable: two-convex center distance `d`.
- Experiment 1 response: C/F.
- Experiment 2 response: One/Two.
- Experiment 1 haptic condition: one convex surface.
- Experiment 2 haptic condition: two convex surfaces through `Experiment2ToHManager2C2D.ApplyCondition(...)`.

## Main Complexity

The task is large because it is really a new experimental runtime, not a small patch.

Largest work items:

- New Experiment2-specific condition/track model using distance `d`.
- New randomization CSV and generator/validation report.
- New trial manager copied from Experiment 1 but wired to Experiment 2 stimulus generation.
- New logger schema.
- Scene duplication and serialized component wiring.
- Resume/Undo snapshots for the new Experiment2 profile.
- Practice 1 visual/tactile preview behavior from old Experiment2.

## Recommended Implementation Split

### Pass 1: Core Files And Randomization

- Add `Experiment2ToHDoubleStaircaseCondition.cs`.
- Add `Experiment2ToHDoubleStaircaseRandomization.cs`.
- Add/generate `Assets/StreamingAssets/Experiment2_ToH_4Theta_DoubleStaircase/randomization_master_experiment2_4theta_double_staircase.csv`.
- Add validation report.
- Add script-level sanity checks where possible.

### Pass 2: Runtime Flow

- Add `Experiment2ToHDoubleStaircaseTrialManager.cs`.
- Copy the Experiment 1 state machine and replace:
  - `kappaDisplay` with `distanceMm`.
  - C/F response with One/Two response.
  - `Experiment1Condition` with `Experiment2ToHCondition`.
  - reference arc calls with no-op or removed calls.
  - AUTD control with `AUTDController2C2D_Experiment2ToH`.
- Add `Experiment2ToHTempoGuideView.cs`.
- Add `Experiment2ToHDoubleStaircaseLogger.cs`.

### Pass 3: UI And Scene Wiring

- Add `Experiment2ToHDoubleStaircaseUIController.cs`.
- Duplicate the existing PositionOnly4Theta scene to the new folder.
- Disable or avoid old runtime UI/TrialManager components in the new scene.
- Attach the new manager/UI/logger/tempo guide components.
- Preserve old Experiment2 geometry, AUTD, finger, curve, and plane components.

### Pass 4: Resume/Undo/Break Polish

- Confirm snapshot profile isolation:
  - `Experiment2_260610_4Theta_DoubleStaircase_MovingPressStyle_RandomizationCsv`
- Confirm resume skips practice.
- Confirm resume writes a new `_resume_` CSV and `rowType=Resume`.
- Confirm Undo writes a `rowType=Undo` row and restores condition/track state.
- Confirm Break after Condition 2 / 4 only.

## Files Read

- `C:\Users\somei\.codex\attachments\0ec347fd-0729-4cee-a557-9f804983418a\pasted-text.txt`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseTrialManager.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseCondition.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseRandomization.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseLogger.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureTempoGuideView.cs`
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHManager2C2D.cs`
- Current `Assets/Scenes/Experiment2_ToH/*.cs` references by search.

## Edited Files

- `docs/codex-runs/2026-06-10_expt2-double-staircase-implementation-feasibility.md`

## Reason For Each Change

- Added this feasibility report so the implementation decision and recommended split are recorded before code changes begin.

No Unity scene, C# runtime script, package, ProjectSettings, or StreamingAssets implementation file was edited in this pass.

## Manual Verification Steps In Unity

After implementation, verify:

1. Open `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2_ToH_4Theta_DoubleStaircase.unity`.
2. Confirm old `Experiment2ToHTrialManager` is not driving the new scene.
3. Enter participant number `1` and confirm `P001`, `S001`, and no session input.
4. Confirm Practice 1/2/3 flow.
5. Confirm main trials are only TrialReady -> Response.
6. Confirm Response-only haptics.
7. Confirm dot-only tempo guide in upper-right, color `#E9CB87`, span 30 mm, speed 40 mm/s, endpoint pause 0.2 s.
8. Confirm condition order comes from the new CSV.
9. Confirm Low/High double staircase completes each theta condition before moving on.
10. Confirm Break appears after Condition 2 / 4.
11. Confirm Undo and Resume rows in CSV.

## Send-Call-Rate Estimate

No send-loop changes were made in this feasibility pass.

The new implementation should keep the existing Experiment2 AUTD send path:

- `AUTDController2C2D_Experiment2ToH`
- default `Frequency = 5`
- default `PointsPerCycle = 100`
- requested/enqueued point cadence about 500 points/s while stimulus is active.

Because the new flow turns haptics on only during Response, actual active send duration will be participant-controlled and should be checked via `ActualLoopRate`, `ActualEnqueueRate`, `EffectiveLmFrequencyHz`, queued sends, and faulted sends.

## Remaining Uncertainty

- New scene wiring is the biggest practical risk because Unity serialized component references must point at the new manager/UI/logger while preserving the old AUTD/finger/geometry objects.
- If Unity is unavailable, scene YAML edits can be made, but final reference integrity must be checked in Unity.
- The old Experiment2 code has many existing changes and untracked files in the working tree; the new-folder approach avoids reverting or destabilizing them.
