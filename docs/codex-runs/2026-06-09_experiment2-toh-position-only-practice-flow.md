# Experiment2_ToH PositionOnly Practice Flow Fix

Date: 2026-06-09

## Edited Files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs`
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHSceneLayoutController.cs`

## Reasons For Each Change

- `Experiment2ToHTrialManager.cs`
  - Updated PositionOnly4Theta practice conditions to Theta 85 deg with distances 24 mm, 0 mm, and 9 mm.
  - Added a special Practice 1 flow: PracticeInstruction acts as the visual/tactile explanation phase, keeps tactile output active, and then goes directly to Response.
  - Kept Practice 2 and Practice 3 on the same five-phase position-guide flow as the main trials.
  - Suppressed the guide-bar overlay during Practice 1 Response so the old two-view visual and the guide overlay do not mix.
  - Disabled legacy practice two-view layout for PositionOnly4Theta while preserving it for non-position-guide practice.

- `Experiment2ToHUIController.cs`
  - Added the requested Practice 1/2/3 English instruction text via the practice definitions.
  - Added Practice-specific Response wording for reporting perceived convex surface count.
  - Added Practice 2 and Practice 3 HapticFocus text variants for complete and slight convex-surface overlap.
  - Moved one-screen practice instruction text lower on the participant display.
  - Preserved the behavior where `Press [Enter] to confirm.` appears only after [1] or [2] is selected.

- `Experiment2ToHSceneLayoutController.cs`
  - Added a one-screen, centered-upper virtual visual camera layout for Practice 1 explanation.
  - Kept real camera hidden for participant practice display.

## Manual Verification Steps In Unity

1. Open `D:\somei\unity\AUTDv29-CurveSurfaces\CurvedSurface\Assets\Scenes\Experiment2_ToH_3Theta\Experiment2_ToH_4Theta_PositionOnly.unity`.
2. Enter Play Mode, complete participant registration, and confirm Practice 1 starts with the virtual finger and convex/plane visual centered in the upper screen area.
3. Confirm Practice 1 explanation text is below the visual and tactile output is active during this explanation phase.
4. Press `[S]` in Practice 1 and confirm it moves directly to Response, without Countdown or MovementGuide.
5. In Practice 1 Response, confirm the detailed convex-surface response wording appears, `Selected: -` is visible, and `Press [Enter] to confirm.` appears only after `[1]` or `[2]`.
6. Continue to Practice 2 and confirm TrialReady shows the "actual trials" and "finger-speed guide" explanation, then `[S]` enters Countdown -> MovementGuide -> HapticFocus -> Response.
7. Confirm Practice 2 HapticFocus shows: `Keep moving. In some trials, the convex surfaces may overlap completely.`
8. Continue to Practice 3 and confirm TrialReady shows "Let's practice one more time.", then `[S]` enters the five-phase flow.
9. Confirm Practice 3 HapticFocus shows: `Keep moving. In some trials, the convex surfaces may overlap slightly.`
10. Confirm tactile output is off in TrialReady, Countdown, and MovementGuide, and on in HapticFocus and Response, except Practice 1 explanation where it is intentionally on.

## Verification Performed

- Ran `dotnet build CurvedSurface.sln --no-restore`.
- Result: build succeeded with 0 errors.
- Existing warnings remain: Unity/package reference conflicts for `System.Net.Http` and `System.Security.Cryptography.Algorithms`, nullable warnings in `TrackingAM.cs`, and an async-without-await warning in `FixedLM.cs`.

## Send-Call-Rate Estimate

- The requested changes do not add a new send loop or increase the per-frame send cadence.
- Position guide drawing is IMGUI-only and does not enqueue AUTD focus sends.
- Tactile output remains gated off in TrialReady, Countdown, and MovementGuide, and active only in HapticFocus and Response, with the requested Practice 1 explanation exception.
- Practice 1 adds an additional active tactile window during the explanation phase; the actual call rate should remain governed by the existing AUTD controller loop and can be checked with `ActualLoopRate`, `ActualEnqueueRate`, queued sends, and dropped sends in the debug/status output.

## Remaining Uncertainty

- Play Mode visual placement was not verified with a live Unity screenshot in this run.
- The new Practice 1 visual camera rect should be checked on the actual experiment display resolution, and may need small tuning if the visual appears too high or too low.
