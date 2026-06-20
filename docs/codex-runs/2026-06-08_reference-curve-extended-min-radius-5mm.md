# Reference Curve Extended Min Radius 5mm

## Summary

Updated the tuning scene minimum extended display radius.

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/ReferenceCurveExtendedTuning.unity`

## Reason for change

- Set `rDisplayMinExtendedMm` from `10` to `5` as requested.

## Manual verification steps in Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/ReferenceCurveExtendedTuning.unity`.
2. Select the `ReferenceCurveExtendedTuning` GameObject.
3. Confirm `R Display Min Extended Mm` is `5`.
4. Press Play and confirm the scene still runs.

## Send-call-rate estimate

- `0 Hz`; this tuning scene does not use the AUTD send backend.

## Remaining uncertainty

- Unity Editor Play Mode was not run in this Codex session.
