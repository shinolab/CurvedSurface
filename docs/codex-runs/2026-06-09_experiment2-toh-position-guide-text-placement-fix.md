# Experiment2 ToH Position Guide Text Placement Fix

Date: 2026-06-09

## Scope

Updated participant-facing text for the PositionGuide flow in:

- `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_4Theta_PositionOnly.unity`

Work was done in the nested Unity project:

- `D:\somei\unity\AUTDv29-CurveSurfaces\CurvedSurface`

## Edited Files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs`
  - Removed Countdown text.
  - Replaced HapticFocus text with `Keep moving and decide the number.`
  - Removed Response lead text.
  - Changed Response confirm text so it appears only after selecting `[1]` or `[2]`.
  - Moved PositionGuide flow text panels below the guide bar and virtual finger.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - Removed the old IMGUI HapticFocus text under the guide bar to avoid duplicate or conflicting text.

## Reason For Each Change

- Countdown text removal: user requested no `Get ready` / `The guide will start soon` copy.
- HapticFocus copy replacement: user requested the single message `Keep moving and decide the number.`
- Response lead text removal: user requested no `Choose the answer that feels closer.`
- Conditional Enter text: user requested `Press [Enter] to confirm.` only after `[1]` or `[2]` has been selected.
- Text placement: screenshots showed participant text still too high, overlapping the progress area and appearing above the guide.

## Manual Verification Steps In Unity

1. Open `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_4Theta_PositionOnly.unity`.
2. Enter Play Mode and register a participant.
3. In `Countdown`, confirm only the countdown visual remains; no `Get ready` or `The guide will start soon` text appears.
4. In `HapticFocus`, confirm only `Keep moving and decide the number.` appears and it is below the guide bar / virtual finger.
5. In `Response`, confirm `Choose the answer that feels closer.` does not appear.
6. In `Response`, before pressing `[1]` or `[2]`, confirm `Press [Enter] to confirm.` does not appear.
7. Press `[1]` or `[2]`, then confirm `Press [Enter] to confirm.` appears below the guide bar / virtual finger.
8. Confirm no participant text overlaps the top progress display.

## Send-Call-Rate Estimate

No haptic send-rate or AUTD send-loop logic was changed in this pass. The change is participant UI text and overlay text only.

## Verification

- `dotnet build CurvedSurface.sln --no-restore`: succeeded with 0 errors.
- Existing warnings remain:
  - `System.Net.Http` version conflict.
  - `System.Security.Cryptography.Algorithms` version conflict.
  - nullable annotation warnings in `TrackingAM.cs`.
  - async-without-await warning in `FixedLM.cs`.

## Remaining Uncertainty

- Unity Play Mode was not run in this Codex session.
- Final placement should be checked on the same participant window size as the screenshots, because TextMeshPro wrapping and RectTransform anchors are viewport-dependent.
