# Experiment1 Reference Arc Debug

## Purpose

Fix the Experiment1 reference arc display so changing `R_ref` leaves only the current arc visible, and make the participant/preview reference panel easier to tune visually.

## Edited Files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceArcGraphic.cs`
  - Clears the `CanvasRenderer` before accepting new arc points.
  - Keeps `VertexHelper.Clear()` at the start of every `OnPopulateMesh` call.
  - Clears the renderer again when the graphic is disabled.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceCurveController.cs`
  - Reuses one runtime reference canvas/panel when present.
  - Removes duplicate `Experiment1ReferenceCanvas` and `ReferenceArc` objects while preserving the active arc graphic.
  - Marks arc geometry dirty only when the radius, layout, or view settings change.
  - Sets tuning defaults for steeper maximum curvature.
  - Sets default panel and arc colors for white background plus pink curve.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`
  - Serialized the new reference arc defaults for the Experiment1 scene.

No production `Assets/Scenes/1Curve/*` or `Assets/Scenes/2Curves/*` files were edited by this UI task. A pre-existing tracked change is visible in `Assets/Scenes/1Curve/Manager1C2D.cs`; it was left untouched. `Packages/`, `ProjectSettings/`, and `UserSettings/` were not edited.

## Ghosting Cause

The reference arc graphic already used a UI mesh, but stale geometry could remain visible if old runtime reference arc objects survived or if the canvas renderer kept previous mesh data until the next rebuild. Duplicate cleanup also risked keeping a different `ReferenceArc` child than the one cached by the controller.

## Ghosting Fix

- `Experiment1ReferenceArcGraphic.SetArc()` now clears the current `CanvasRenderer` before replacing points.
- `OnPopulateMesh(VertexHelper vh)` starts with `vh.Clear()` every time.
- `Experiment1ReferenceCurveController` now reuses an owned `Experiment1ReferenceCanvas` first, removes extra canvases, and removes duplicate `ReferenceArc` children while preserving the currently cached arc graphic.
- The controller updates the arc mesh only when needed, reducing unnecessary redraw churn during runtime.

## Maximum Curvature Defaults

- `R_ref_min`: `2.0 mm`
- `R_ref_max`: `100.0 mm`
- `arcHalfWidth`: `1.5 mm`
- `LowStartReferenceRadius`: `60.0 mm`
- `HighStartReferenceRadius`: `6.0 mm`

`HighStart` remains above the minimum radius, so Up/Increase Curvature can still make the arc sharper.

## Inspector-Tunable Values

- `referenceRadiusMinMm`
- `referenceRadiusMaxMm`
- `lowStartInitialRadiusMm`
- `highStartInitialRadiusMm`
- `arcHalfWidthMm`
- `adjustmentMode`
- `adjustmentStepRatio`
- `displayScalePxPerVirtualMm`
- `calibrationBarPx`
- `calibrationBarMeasuredMm`
- `sampleCount`
- `lineThicknessPx`
- `panelBackgroundColor`
- `arcColor`
- `calibrationColor`
- `showCalibrationBar`
- `clampArcHalfWidthToRadius`
- participant and experimenter panel anchors
- `arcCenterOffsetPx`

## Default Colors

- Participant/preview reference panel background: white (`1, 1, 1, 1`)
- Reference arc: pink (`1.0, 0.6352941, 0.6352941, 1`)
- Calibration bar: neutral gray (`0.35, 0.35, 0.35, 1`)
- Default curve thickness: `14 px`

## Manual Unity Verification

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`.
2. Confirm there are no compile errors.
3. Enter Play Mode.
4. Press Space to start a trial.
5. Press and hold Up/Down and confirm `R_ref` changes repeatedly.
6. Confirm only one current reference arc is visible after repeated short presses and long holds.
7. Confirm the maximum curvature is sharper than before, and `HighStart` can still be increased.
8. Confirm the participant/preview reference panel is white with a thick pink curve.
9. Press Enter and confirm CSV logging still works.
10. Press Esc on another run and confirm abort still stops safely.
11. Confirm existing 1Curve and 2Curves scenes have no changes from this task.

## Send-Call-Rate Estimate

Not applicable for this UI-only change. AUTD send logic, Position/Strength calculation, condition generation, and CSV columns were not intentionally changed.

## Remaining Uncertainty

- Unity Play Mode visual verification was not run inside Codex; final confirmation must be done in the Unity Editor.
- If ghosting still appears, the next likely cause is multiple Experiment1 controller instances in the scene or camera/post-processing behavior outside the reference arc component.
- The exact maximum curvature range may still need participant-facing tuning in a dedicated future `ReferenceCurveTuning` scene.
