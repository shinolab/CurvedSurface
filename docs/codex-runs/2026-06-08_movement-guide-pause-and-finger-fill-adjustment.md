# Movement Guide Pause and Finger Fill Adjustment

## Summary

Adjusted the MovementGuide UI pause and virtual finger appearance.

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1MovementGuideTuningController.cs`
- `Assets/Scenes/1Curve/WTheta/1Curve_WTheta_MovementGuideTuning.unity`
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/MovementGuideTuning.unity`

## Changes

- Changed `endpointPauseSec` default from `0.25` to `0.2`.
- Changed the virtual finger color to `#E9CB87`.
- Removed the virtual finger vertical line rendering.
- The virtual finger is now only a filled circle.
- The red guide circle is still drawn after the virtual finger, so it remains visually above the virtual finger when overlapping.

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
4. Confirm endpoint pauses are now shorter, about `0.2` seconds.
5. Confirm the virtual finger is a filled `#E9CB87` circle.
6. Confirm no vertical line is attached to the virtual finger.
7. Confirm the red guide circle remains above the virtual finger when overlapping.

## Remaining uncertainty

- Unity Editor Play Mode was not run in this Codex session.
- The visual feel of the `0.2` second endpoint pause should be checked on the target display.
