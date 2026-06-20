# Movement Guide Left Start and Red Circle Only

## Summary

Updated the MovementGuide UI so the guide starts from the left edge after countdown, endpoint pause is shorter, and the red guide is only a filled circle without its previous vertical line.

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1MovementGuideTuningController.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/MovementGuideTuning.unity`
- `Assets/Scenes/1Curve/WTheta/1Curve_WTheta_MovementGuideTuning.unity`

## Changes

- Set `endpointPauseSec` to `0.1`.
- Changed guide reset offset to `-guideHalfRangeMm`, so the movement starts from the left edge.
- Countdown now displays the guide at the prepared left-edge start position after pressing the start key.
- Removed the red guide target vertical line.
- Kept the red guide as a filled circle.

## What was not changed

- Original `Assets/Scenes/1Curve/WTheta/1Curve_WTheta.unity`
- AUTD send backend
- 1Curve W/theta haptic geometry
- Production Experiment1 Staircase scene
- randomization, CSV, resume, endpoint censoring

## Manual verification steps

1. Open `Assets/Scenes/1Curve/WTheta/1Curve_WTheta_MovementGuideTuning.unity`.
2. Press Play.
3. Press `S` or `Keypad0`.
4. Confirm the red guide is a circle only, with no guide-position line.
5. Confirm the guide starts moving from the left edge after countdown.
6. Confirm the endpoint pause is about `0.1` seconds.

## Remaining uncertainty

- Unity Editor Play Mode was not run in this Codex session.
