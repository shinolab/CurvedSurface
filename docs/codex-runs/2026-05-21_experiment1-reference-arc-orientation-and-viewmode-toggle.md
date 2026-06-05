# Experiment1 Reference Arc Orientation and ViewMode Toggle

## Purpose

Fix the reference arc so it appears as an upward convex curve in both Experimenter preview and Participant view, and add a runtime key toggle between Experimenter and Participant view modes.

## Edited Files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceCurveController.cs`
  - Flipped the visual sagitta sign used for UI arc vertices.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1UIController.cs`
  - Added `toggleViewModeKey`, defaulting to `KeyCode.Tab`.
  - Added runtime view mode toggle methods.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1TrialManager.cs`
  - Polls the UI view mode toggle every frame, independent of trial state.
  - Adds current `viewMode` to the debug panel text.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`
  - Serialized `toggleViewModeKey: 9` (`Tab`) on the Experiment1 UI controller.

No production 1Curve or 2Curves files were edited by this task. A pre-existing tracked change remains visible in `Assets/Scenes/1Curve/Manager1C2D.cs`; it was not touched. `Packages/`, `ProjectSettings/`, and `UserSettings/` were not edited.

## Cause of Concave Display

The reference shape equation produces a positive sagitta at the arc ends and zero at the center:

`y = R_ref - sqrt(R_ref^2 - x^2)`

The previous UI mapping used `center.y + yMm * displayScalePxPerVirtualMm`. In the actual Unity UI display, that made the ends appear above the center, so the reference looked like a downward/concave cue instead of an upward convex cue.

## Coordinate Fix

The UI vertex mapping now subtracts the visual sagitta:

`center.y - yMm * displayScalePxPerVirtualMm`

This keeps the center visually above the endpoints. The physical/reference calculations and CSV values are unchanged; only the UI vertex position sign changed.

## Up / Down Mapping

- `UpArrow` still decreases `R_ref`, increasing curvature.
- With the flipped UI sign, `UpArrow` now makes the upward convex arc visually steeper.
- `DownArrow` still increases `R_ref`, decreasing curvature.
- With the flipped UI sign, `DownArrow` makes the arc visually flatter.

## Runtime ViewMode Toggle

- `Experiment1UIController.toggleViewModeKey` is the Inspector-exposed key setting.
- Default key is `Tab`.
- `Experiment1TrialManager.Update()` calls `uiController.HandleViewModeToggleInput()` every frame before state-specific input handling.
- The toggle only changes UI/view layout. It does not reset trial state, conditions, AUTD state, or CSV logging.
- Existing `RefreshUi()` propagation updates:
  - `Experiment1ReferenceCurveController.SetViewMode(...)`
  - `Experiment1SceneLayoutController.SetViewMode(...)`
  - `Experiment1UIController` panels and debug visibility

## Manual Unity Verification

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`.
2. Confirm there are no compile errors.
3. Enter Play Mode.
4. In Experimenter mode, confirm the right-top reference preview is upward convex.
5. Press `Tab` and confirm Participant mode shows the same upward convex reference arc.
6. Start a trial with Space.
7. Press Up and confirm `R_ref` decreases and the upward convex arc becomes steeper.
8. Press Down and confirm `R_ref` increases and the arc becomes flatter.
9. Repeatedly press and hold Up/Down and confirm old arcs do not remain.
10. Press `Tab` during TrialReady, StimulusActive, Rest, and Finished states and confirm mode changes without resetting the trial.
11. Confirm the debug panel shows `viewMode` in Experimenter mode.
12. Confirm Participant mode hides 3D/debug/condition-detail views.
13. Confirm Experimenter mode shows 3D views, reference preview, and debug panel.
14. Press Enter and confirm CSV logging still works.
15. Press Esc on another run and confirm abort still works.
16. Confirm existing 1Curve and 2Curves scenes were not changed by this task.

## Send-Call-Rate Estimate

Not applicable. This was a UI-only change; AUTD send logic, Position/Strength calculation, condition table, and CSV columns were not intentionally changed.

## Remaining Uncertainty

- Unity Editor visual verification was not run inside Codex, so the final perceived orientation should be confirmed in Play Mode.
- If the curve still appears inverted after this sign flip, the next likely place to inspect is a parent RectTransform scale or Canvas transform with a negative Y scale.
