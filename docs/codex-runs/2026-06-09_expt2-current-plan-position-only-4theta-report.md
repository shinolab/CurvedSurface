# Codex Run Report: Expt2 current plan rewrite

Date: 2026-06-09

## Edited files

- `docs/codex-runs/2026-06-09_expt2-current-plan-position-only-4theta.md`
- `docs/codex-runs/2026-06-09_expt2-current-plan-position-only-4theta-report.md`

## Reason for each change

- `2026-06-09_expt2-current-plan-position-only-4theta.md`
  - Rewrote the attached Experiment 2 plan as a full current-specification document.
  - Reflected the differences from the attached 3-theta Position/Strength plan: current profile is `PositionOnly4Theta`, theta values are 25/45/65/85 deg, method is Position only, tracks are 8, distance range is 0..48 mm, Practice is 3 trials, and main trials use the position-guide 5-phase flow.
  - Included current Practice behavior, haptic phase gating, UI text behavior, randomization CSV, staircase, logging, send-rate wording, and analysis plan.

- `2026-06-09_expt2-current-plan-position-only-4theta-report.md`
  - Added this run report to satisfy the repository `AGENTS.md` reporting requirement.

## Verification performed

- Read the attached plan file as UTF-8 from:
  - `G:/マイドライブ/Research/conference/ToH2026/Plan/Expt2/Expt2-Plan-260606.md`
- Checked current implementation/report context under:
  - `Assets/Scenes/Experiment2_ToH/Experiment2ToHCondition.cs`
  - `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs`
  - `Assets/Scenes/Experiment2_ToH/Experiment2ToHRandomizationLoader.cs`
  - `Assets/Scenes/Experiment2_ToH/Experiment2ToHSceneLayoutController.cs`
  - `Assets/Scenes/Experiment2_ToH/AUTDController2C2D_Experiment2ToH.cs`
  - existing `docs/codex-runs/2026-06-09_*` Experiment2 reports
- Computed the current theta-derived radius/height/curvature values for W=10 mm.
- No Unity build or Play Mode run was performed because this task only created documentation.

## Manual verification steps in Unity

1. Open `D:\somei\unity\AUTDv29-CurveSurfaces\CurvedSurface\Assets\Scenes\Experiment2_ToH_3Theta\Experiment2_ToH_4Theta_PositionOnly.unity`.
2. Confirm the inspector/debug profile is `PositionOnly4Theta`.
3. Start Play Mode with a participant ID such as `P001`.
4. Confirm Practice shows `Practice 1 / 3`, `Practice 2 / 3`, `Practice 3 / 3`, without `Progress`.
5. Confirm Practice 1 shows the single-screen virtual finger/convex visual and tactile output is active during the explanation phase.
6. Confirm Practice 2 and 3 use TrialReady -> Countdown -> MovementGuide -> HapticFocus -> Response.
7. Confirm main trials use theta 25, 45, 65, and 85 deg only, method `Position` only, LowStart 0 mm, HighStart 24 mm, dMin 0 mm, dMax 48 mm, and step 4 -> 2 -> 1 mm.
8. Confirm tactile output is OFF in TrialReady, Countdown, and MovementGuide, and ON in HapticFocus and Response.
9. Confirm runtime CSV rows are written under `_outputs/experiment2_toh_4theta_position_only`.
10. Confirm no automatic Break appears during `PositionOnly4Theta` unless the implementation is later changed.

## Send-call-rate estimate

- No AUTD send-loop or tactile output cadence changes were made in this documentation task.
- The current plan describes the existing runtime estimate: `Frequency = 5 Hz` and `PointsPerCycle = 100`, so the requested/enqueued point sequence is approximately `500 points/s` while stimulus output is active.
- This should be described as a requested/enqueued point sequence, not guaranteed physical 500 Hz output.

## Remaining uncertainty

- The rewritten document is based on current source code and recent run reports, but Play Mode was not run during this documentation-only task.
- Exact on-screen spacing and visual layout should still be checked on the actual experiment display.
- If the experimental operation needs scheduled breaks during `PositionOnly4Theta`, the current implementation does not auto-enter Break; that would require either manual operation or a future code change.
