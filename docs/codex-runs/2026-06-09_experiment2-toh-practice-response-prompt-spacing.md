# Experiment2_ToH Practice Response Prompt Spacing

Date: 2026-06-09

## Edited Files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs`

## Reason For Change

- Added a small spacer line between `Practice x / 3` and `Please report the number of convex surfaces you perceived.` during Practice Response.
- This keeps the Practice header in the same top status position while lowering the prompt slightly so it is not visually crowded.

## Manual Verification Steps In Unity

1. Open `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_4Theta_PositionOnly.unity`.
2. Enter Play Mode and advance to Practice Response.
3. Confirm `Practice x / 3` remains at the top.
4. Confirm `Please report the number of convex surfaces you perceived.` is slightly lower than before and no longer too close to `Practice x / 3`.
5. Confirm the lower `If you felt...`, `Selected`, and `Press [Enter] to confirm.` layout is unchanged.

## Verification Performed

- Ran `dotnet build CurvedSurface.sln --no-restore`.
- Result: build succeeded with 0 errors.
- Existing warnings remain unchanged.

## Send-Call-Rate Estimate

- No AUTD send-loop or tactile output changes were made.
- Send-call-rate behavior is unchanged.

## Remaining Uncertainty

- Play Mode screenshot verification was not performed in this run.
- The exact spacing should be checked once on the experiment display.
