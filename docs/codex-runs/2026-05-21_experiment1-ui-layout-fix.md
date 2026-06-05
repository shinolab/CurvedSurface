# Experiment1 UI Layout Fix

## Edited Files
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceCurveController.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceArcGraphic.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1UIController.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1TrialManager.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1SceneLayoutController.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1CurveController1C2D.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1PlaneController1C2D.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`
- New `.meta` files for the new Experiment1 scripts

## Changes
- Replaced the reference arc `OnGUI` drawing with a Canvas UI mesh graphic.
- Switched participant and debug text to English-only TextMeshPro strings to avoid Japanese glyph warnings.
- Added Up / Down key repeat with `keyRepeatDelaySec` and `keyRepeatIntervalSec`.
- Added `Experiment1ViewMode` with `Experimenter` and `Participant` modes.
- Added runtime scene layout control:
  - Experimenter: upper-left virtual 3D view, lower-left real/AUTD view, upper-right reference preview, lower-right debug panel.
  - Participant: full-screen white background with only the reference arc, minimal instructions, and trial progress.
- Replaced copied scene curve/plane visual scripts with Experiment1-only versions that read `Experiment1Manager1C2D`, so the expected curve/plane mesh is visible again.
- Disabled the copied legacy Canvas in the Experiment1 scene to avoid overlap with the new runtime UI.

## OnGUI Replacement
The reference arc is now drawn by `Experiment1ReferenceArcGraphic`, a `MaskableGraphic` UI mesh. It creates thick quad segments along the reference arc polyline. The displayed arc uses the existing reference radius formula and inverts the visual sagitta so it appears as an upward convex curve.

The AUTD controller still has its old runtime `OnGUI` method in code, but `showRuntimeInfo` remains off in the scene. The active reference arc and debug/log UI no longer use `OnGUI`.

## ViewMode Usage
Select `Manager` in `Experiment1_OneCurveCurvature.unity`, then use `Experiment1UIController > View Mode`:
- `Experimenter`: shows 3D views, reference preview, and debug/log panel.
- `Participant`: hides 3D/debug information and shows only the response arc, basic controls, and trial progress.

## Inspector Adjustable UI Values
- `Experiment1UIController`: `viewMode`, panel colors, text color, debug font size, debug visibility.
- `Experiment1ReferenceCurveController`: arc color, line thickness, sample count, calibration bar visibility/color, participant/experimenter anchors, arc center offset, display scale, radius range, start radii, adjustment mode/ratio.
- `Experiment1TrialManager`: `keyRepeatDelaySec`, `keyRepeatIntervalSec`, rest interval, inter-trial delay, debug overlay visibility.
- `Experiment1SceneLayoutController`: camera references, experimenter camera rects, culling masks, participant background color, legacy canvas suppression.
- `Experiment1CurveController1C2D` / `Experiment1PlaneController1C2D`: visual width/color/quality values.

## Unity Verification Steps
1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`.
2. Confirm there are no compile errors.
3. Press Play in `Experimenter` mode.
4. Confirm upper-left 3D curve/plane view, lower-left AUTD/focus view, upper-right reference arc, and lower-right debug panel do not overlap.
5. Switch `Experiment1UIController > View Mode` to `Participant` and confirm only the reference arc, controls, and progress are visible.
6. Confirm the reference arc appears as an upward convex curve and is thick/blue.
7. Confirm Up / Down short press and hold both adjust `R_ref`.
8. Confirm Enter still writes CSV.
9. Confirm Esc still aborts safely.
10. Confirm existing production 1Curve and 2Curves scenes were not modified.

## Remaining Uncertainty
- Unity Editor compile and Play Mode layout were not run from Codex, so final visual spacing should be checked in the Unity Game view.
- The UI mesh uses screen-space Canvas geometry; final lab monitor calibration should still be checked with the calibration bar.
- The Experimenter camera culling masks are restored for visibility, but exact camera framing may still need small Inspector tuning after seeing the physical setup.
