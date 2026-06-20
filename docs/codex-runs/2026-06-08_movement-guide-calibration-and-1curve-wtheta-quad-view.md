# Movement Guide Calibration and 1Curve WTheta Quad View

## Summary

Updated the movement-guide physical display calibration from `calibrationBarMeasuredMm = 83` to `86.3` so the on-screen 50 mm, 70 mm, and 35 mm guide markers should shrink by about 3.8%.

Created a new copied 1Curve W/theta confirmation scene with the existing haptic setup preserved and a MovementGuide overlay added in the top-right quadrant.

## Calibration update

- Previous measured values:
  - 50 mm reference line measured about 52 mm.
  - 70 mm guide range line measured about 73 mm.
  - 35 mm guideHalfRange measured about 36 mm.
- Previous calibration:
  - `calibrationBarPx = 300`
  - `calibrationBarMeasuredMm = 83`
- New calibration:
  - `calibrationBarPx = 300`
  - `calibrationBarMeasuredMm = 86.3`
- Expected physical lengths after remeasure:
  - 50 mm reference line -> about 50 mm.
  - 70 mm guide range line -> about 70 mm.
  - guideHalfRange line -> about 35 mm.

## Created scene

- `Assets/Scenes/1Curve/WTheta/1Curve_WTheta_MovementGuideTuning.unity`

This scene is a copy of `Assets/Scenes/1Curve/WTheta/1Curve_WTheta.unity`; the original scene was not edited by this task.

## Layout

- Top-left:
  - Existing `CameraVirtual` view moved to viewport `x=0, y=0.5, width=0.5, height=0.5` in the copied scene.
  - Intended to show the existing plane/convex/virtual finger view.
- Top-right:
  - `MovementGuideQuadOverlay`.
  - Draws the red guide, virtual finger, center/range markers, 50 mm reference line, 70 mm guide range line, guideHalfRange marker, countdown ring, and compact debug text.
- Bottom-left:
  - Existing copied lower display is left in place.
- Bottom-right:
  - Existing copied lower display is left in place.

## MovementGuide integration

- Added quadrant support to `Experiment1MovementGuideTuningController` using `drawAreaNormalized`.
- Standalone `MovementGuideTuning.unity` uses full-screen `drawAreaNormalized = (0, 0, 1, 1)`.
- `1Curve_WTheta_MovementGuideTuning.unity` uses top-right `drawAreaNormalized = (0.5, 0, 0.5, 0.5)`.
- The controller does not scale physical lengths for the quadrant. It still uses the same `pxPerMm = calibrationBarPx / calibrationBarMeasuredMm`.
- The MovementGuide overlay does not reference or control AUTD. Haptic output remains owned by the copied `1Curve_WTheta` controllers.
- Start keys remain serialized as `S` and `Keypad0`; if `Keypad0` conflicts with the copied W/theta method toggle, adjust the guide key fields in the Inspector.

## What was not changed

- Original `Assets/Scenes/1Curve/WTheta/1Curve_WTheta.unity` was not edited by this task.
- Production Experiment1 staircase scene and main flow were not changed by this task.
- AUTD send backend was not changed.
- Randomization, CSV, resume, endpoint censoring, `NoAwait500Hz`, and `LatestOnlySingleSender` were not changed.
- Package versions and ProjectSettings were not changed by this task.

Note: the correct Unity project already had unrelated dirty files before this task. They were not reverted or intentionally modified.

## Manual verification steps

1. Open Unity with project root `D:\somei\unity\AUTDv29-CurveSurfaces\CurvedSurface`.
2. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/MovementGuideTuning.unity`.
3. Press Play.
4. Measure the 50 mm, 70 mm, and 35 mm lines with a ruler on the actual display.
5. Press `S` or `Keypad0` and confirm countdown and red guide motion.
6. Move mouse/touch and confirm the virtual finger follows.
7. Open `Assets/Scenes/1Curve/WTheta/1Curve_WTheta_MovementGuideTuning.unity`.
8. Press Play.
9. Confirm the top-left existing virtual scene appears and the top-right MovementGuide appears.
10. Confirm the bottom-left and bottom-right copied 1Curve W/theta displays remain usable.
11. Confirm the MovementGuide right-top 50 mm, 70 mm, and 35 mm lines still measure physically correct and are not scaled down.
12. Confirm the existing haptic output path still works while the MovementGuide is moving.
13. If `Keypad0` toggles the W/theta method and starts the guide at the same time, change the guide start key fields in the Inspector and retest.

## Remaining uncertainty

- Unity Editor Play Mode and target-display ruler verification were not run in this Codex session.
- The 86.3 mm calibration is based on the provided measurements and should be remeasured on the target display.
- The copied 1Curve W/theta scene inherits the current dirty state of the source scene file as it existed in the working tree.
- The right-top debug panel may need minor Inspector layout tuning on non-1920x1080 displays.
