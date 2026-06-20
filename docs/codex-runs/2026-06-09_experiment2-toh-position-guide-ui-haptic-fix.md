# Experiment2 ToH Position Guide UI And Haptic Fix

Date: 2026-06-09

## Scope

Updated the PositionGuide flow in:

- `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_4Theta_PositionOnly.unity`

The nested Unity project path was used:

- `D:\somei\unity\AUTDv29-CurveSurfaces\CurvedSurface`

## Edited Files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - Changed the virtual finger color default to `#E9CB87`.
  - Changed `MovementGuide` tactile output to OFF.
  - Removed the IMGUI MovementGuide instruction text under the guide bar.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs`
  - Removed MovementGuide participant text (`Follow the guide` / `Trace the red circle with your finger.`).
  - Moved flow text panels lower so they do not overlap the progress text.
- `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_4Theta_PositionOnly.unity`
  - Serialized `virtualFingerColor` as `#E9CB87`.

## Reason For Each Change

- Virtual finger color: user requested `#E9CB87`.
- Haptic ON/OFF: user requested tactile output only during `HapticFocus` and `Response`.
- Text removal: user requested MovementGuide wording to be removed.
- UI placement: screenshots showed the progress text overlapping the flow/response text.

## Flow Haptic Behavior

- `TrialReady`: OFF
- `Countdown`: OFF
- `MovementGuide`: OFF
- `HapticFocus`: ON
- `Response`: ON
- Confirmation / intertrial / break / resume: OFF

## Manual Unity Verification Steps

1. Open `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_4Theta_PositionOnly.unity`.
2. Enter Play Mode and start with `P001`.
3. Confirm the virtual finger is `#E9CB87`.
4. Confirm tactile output is OFF in `TrialReady`, `Countdown`, and `MovementGuide`.
5. Confirm tactile output turns ON in `HapticFocus` and stays ON in `Response`.
6. Confirm tactile output turns OFF after Enter confirmation.
7. Confirm MovementGuide shows only the virtual finger, red guide circle, and bar, without the removed instruction text.
8. Confirm Progress text no longer overlaps the Response text.

## Send-Call-Rate Estimate

No send-rate logic was changed. The existing AUTD controller still owns requested/effective point rates. This change only disables stimulus activity during `MovementGuide`.

## Verification

- `dotnet build CurvedSurface.sln --no-restore`: succeeded with 0 errors.
- Existing warnings remain:
  - `System.Net.Http` version conflict.
  - `System.Security.Cryptography.Algorithms` version conflict.
  - nullable annotation warnings in `TrackingAM.cs`.
  - async-without-await warning in `FixedLM.cs`.

## Remaining Uncertainty

- Unity Play Mode was not run in this Codex session.
- Final text positioning should be checked on the same display/window size as the screenshots, because TextMeshPro wrapping and status panel size depend on viewport dimensions.
