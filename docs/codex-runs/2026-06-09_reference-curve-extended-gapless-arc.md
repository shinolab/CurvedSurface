# ReferenceCurveExtendedTuning Gapless Arc Drawing

Date: 2026-06-09

## Edited Files

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1DisplayMmCalibrationHelper.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1ReferenceCurveExtendedTuningController.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/ReferenceCurveExtendedTuning.unity`

## Reason For Each Change

- `Experiment1DisplayMmCalibrationHelper.cs`
  - Updated the tuning GUI polyline drawer to fill each polyline vertex with a same-color filled circle.
  - This covers the white gaps that can appear between short rotated GUI line segments.
- `Experiment1ReferenceCurveExtendedTuningController.cs`
  - Increased the default arc sample count from `128` to `512`.
  - Increased the default arc thickness from `12 px` to `14 px`.
  - Raised the validation minimum sample count so the arc remains dense if edited in the Inspector.
- `ReferenceCurveExtendedTuning.unity`
  - Serialized the tuning scene to use `sampleCount = 512` and `lineThicknessPx = 14`.

## Manual Verification Steps In Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/ReferenceCurveExtendedTuning.unity`.
2. Enter Play Mode.
3. Press `Q`, `W`, and `E` to inspect `W=10`, `W=30`, and `W=50`.
4. Press representative radius keys, especially `1`, `2`, `3`, `4`, and `5`, and confirm the pink arc no longer shows white vertical gaps.
5. Check small semicircle cases such as `W=50` with `R=2.5`, `R=5`, `R=10`, and `R=15`.

## Send-Call-Rate Estimate

- No AUTD send-loop, focus generation, or haptic backend code was changed.
- Expected send-call-rate impact: none.

## Verification Performed

- `dotnet build Assembly-CSharp.csproj --no-restore`
  - Result: passed with 0 errors.
  - Existing warnings remained: assembly version conflicts for `System.Net.Http` and `System.Security.Cryptography.Algorithms`, nullable annotation warnings in `TrackingAM.cs`, and an async-without-await warning in `FixedLM.cs`.
- `git diff --check`
  - Result: passed.

## Remaining Uncertainty

- Unity Play Mode was not run from Codex.
- The final visual result should be checked on the actual display. If tiny anti-aliasing speckles remain, the next adjustment would be increasing `lineThicknessPx` slightly more.
