# Codex Run Report - WMatchedArc Runtime Target Width Fix

Date: 2026-06-09

## Summary

Fixed a runtime issue where the WMatchedArc scene could still draw the reference arc using the old 50 mm target display scale even when the active track had `stimulusWidthMm = 10`.

## Edited Files

### `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceCurveController.cs`

Reason:
- Added an overload of `ConfigureNormalizedLogDisplayMapping` that also accepts `targetReferenceWidthMm`.
- The method now updates `targetDisplayWidthMm` and recomputes display scale before applying the active R mapping.
- This ensures W=10, W=30, and W=50 trials use 10 mm, 30 mm, and 50 mm visual reference widths at runtime.

### `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseTrialManager.cs`

Reason:
- Passes the active track's `VisualReferenceWidthMm` into the reference curve configuration.
- Practice/default calls still fall back to the existing 50 mm width.

### `docs/codex-runs/2026-06-09_wmatched-arc-target-width-runtime-fix.md`

Reason:
- Added this run report per repository instructions.

## Verification

- Confirmed P003 stage 0 order 1 in `randomization_master_wmatched_arc.csv` is Track 8 with:
  - `stimulusWidthMm = 10`
  - `visualReferenceWidthMm = 10`
  - `RDisplaySemicircleMm = 5`
  - `RDisplayLowStartMm = 50`
- Ran `dotnet build Assembly-CSharp.csproj --no-restore`.
  - Result: build succeeded with 0 errors.
  - Existing unrelated warnings remain from Unity/.NET reference conflicts, nullable annotations in `TrackingAM.cs`, and an async warning in `FixedLM.cs`.
- Ran `git diff --check` on the edited files.
  - Result: no whitespace errors; Git printed only LF-to-CRLF warnings for C# files.

## Manual Verification Steps in Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide_WMatchedArc.unity`.
2. Set participant number to `3`.
3. Start the experiment and enter the first response phase.
4. Confirm the debug overlay shows Track 8 / stimulus width 10 mm.
5. Confirm the right-side reference arc is physically 10 mm wide, not 50 mm.
6. Check later W=30 and W=50 trials to confirm the visual reference width changes to 30 mm and 50 mm.

## Send-Call-Rate Estimate

No send-call-rate change is expected. This only changes visual reference scaling. AUTD send backend and haptic geometry were not changed.

## Remaining Uncertainty

- Unity Play Mode was not manually rerun in this Codex session after the fix.
