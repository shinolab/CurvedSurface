# ReferenceCurveExtendedTuning Width-dependent R Range / Step Tuning

## Summary

Updated the `ReferenceCurveExtendedTuning.unity` confirmation scene so the visual reference width `W` now controls the displayed R range, x mapping, and semicircle boundary. The change is limited to the ReferenceCurveExtendedTuning scene and its tuning helper/controller.

W switching keeps the current `x` and recalculates `R_display` in the newly selected W range, making it easier to compare how the same normalized staircase position looks across W conditions.

## W-dependent R ranges

| W | R_min | R_semicircle | R_max |
|---:|---:|---:|---:|
| 10 mm | 2.5 mm | 5 mm | 100 mm |
| 30 mm | 7.5 mm | 15 mm | 750 mm |
| 50 mm | 12.5 mm | 25 mm | 2000 mm |

The display mode uses the W-specific `R_semicircle`:

- `FixedWidthArc`: `R_display >= R_semicircle(W)`, displayed width is `W`.
- `SmallSemicircle`: `R_display < R_semicircle(W)`, displayed width is `2 * R_display`.

## x mapping

- `x = log(R/R_min(W)) / log(R_max(W)/R_min(W))`
- `R = R_min(W) * pow(R_max(W)/R_min(W), x)`
- Up/Down uses the currently selected W range.

## Step schedule

- `Z = 0.20`
- `X = 0.05`
- `C = 0.015`

The debug panel shows:

- current `currentStepX`
- after one Up: `x - step`, `R`, `deltaR`, `ratio`
- after one Down: `x + step`, `R`, `deltaR`, `ratio`
- W-specific ratio estimates for the current step size

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/ReferenceCurveExtendedTuning.unity`
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1ReferenceCurveExtendedTuningController.cs`

## What was not changed

- `Experiment1_OneCurveCurvature_Staircase_PositionGuide.unity`
- Production Experiment1 staircase flow
- `randomization_master.csv`
- CSV schema
- Resume snapshot
- Endpoint censoring
- C/F response mapping
- AUTD send backend
- Practice flow

## Manual verification steps

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/ReferenceCurveExtendedTuning.unity`.
2. Enter Play Mode.
3. Press `Q` and confirm `W=10`, `R_min=2.5`, `R_semicircle=5`, `R_max=100`.
4. Press `W` and confirm `W=30`, `R_min=7.5`, `R_semicircle=15`, `R_max=750`.
5. Press `E` and confirm `W=50`, `R_min=12.5`, `R_semicircle=25`, `R_max=2000`.
6. For each W, press `1..8` and confirm the W-specific representative jumps.
7. Press `Z`, `X`, and `C` and confirm `currentStepX` changes to `0.20`, `0.05`, and `0.015`.
8. Press `Up` and `Down` and confirm `R_display` changes using the selected W range.
9. Check the debug panel for the W-dependent x mapping, after-step R values, deltas, ratios, and W-specific ratio comparison.

## Verification performed

- `dotnet build Assembly-CSharp.csproj --no-restore`
  - Result: passed with 0 errors.
  - Existing warnings remained: assembly version conflicts for `System.Net.Http` and `System.Security.Cryptography.Algorithms`, nullable annotation warnings in `TrackingAM.cs`, and an async-without-await warning in `FixedLM.cs`.
- `git diff --check`
  - Result: passed for the edited tuning files.

## Send-call-rate estimate

- No AUTD send-loop, focus generation, or haptic backend code was changed.
- Expected send-call-rate impact: none.

## Remaining uncertainty

- Unity Play Mode was not run from Codex.
- The final readability of the expanded debug panel should be checked on the actual monitor resolution.
