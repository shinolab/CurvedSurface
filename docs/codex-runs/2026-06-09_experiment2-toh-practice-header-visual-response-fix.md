# Experiment2_ToH Practice Header, Visual, and Response Layout Fix

Date: 2026-06-09

## Edited Files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs`

## Reasons For Each Change

- Removed `Progress: ...` from the participant display while Practice is active.
- Moved `Practice x / 3` into the previous progress/status position at the top of the screen.
- Removed the duplicate `Practice x / 3` title from the lower Practice instruction and Response body for one-screen PositionOnly practice.
- Moved the Practice Response prompt `Please report the number of convex surfaces you perceived.` to the top status area directly under `Practice x / 3`.
- Kept the `If you felt...` response choices in the lower body area so the response text and `Press [Enter] to confirm.` have more vertical room.
- Hid the full-screen white runtime background panel during Practice 1's single-visual explanation phase. This was the likely cause of the virtual visual being invisible: the camera was rendering behind an opaque ScreenSpaceOverlay background.

## Cause Check For Practice 1 Visual

- The scene's `PlaneController`, `CurveController`, and a virtual `FingerCylinder` are on Default layer `0`.
- `Experiment2ToHSceneLayoutController.virtualCullingMask` is `1`, which renders Default layer `0`.
- The layer/culling-mask setup therefore appears compatible for the main virtual visual objects.
- The stronger failure cause was the UI background overlay: `Experiment2ToHBackground` was active and opaque during the new one-screen Practice 1 visual layout, covering the camera output.

## Manual Verification Steps In Unity

1. Open `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_4Theta_PositionOnly.unity`.
2. Enter Play Mode and start Practice 1.
3. Confirm the top status area shows `Practice 1 / 3` instead of `Progress`.
4. Confirm the virtual finger plus plane/convex visual appears in the upper-center area.
5. Confirm the Practice 1 explanation text remains below the visual.
6. Press `[S]` and confirm Practice 1 Response shows:
   - `Practice 1 / 3` at the old progress position.
   - `Please report the number of convex surfaces you perceived.` directly below it.
   - The `If you felt...` choices in the lower body area.
   - `Press [Enter] to confirm.` only after `[1]` or `[2]` is selected, without being clipped.
7. Continue through Practice 2 and Practice 3 and confirm all Practice phases show `Practice x / 3`, not `Progress`.

## Verification Performed

- Ran `dotnet build CurvedSurface.sln --no-restore`.
- Result: build succeeded with 0 errors.
- Existing warnings remain unchanged: Unity package reference conflicts, nullable warnings in `TrackingAM.cs`, and an async-without-await warning in `FixedLM.cs`.

## Send-Call-Rate Estimate

- No send-loop or AUTD output cadence changes were made in this pass.
- This change is UI/camera visibility only, so send-call-rate behavior is unchanged from the previous Practice flow fix.

## Remaining Uncertainty

- Play Mode screenshot verification was not performed in this run.
- The upper-center Practice 1 visual should be checked on the actual experiment display, since small camera-rect placement adjustments may still be needed.
