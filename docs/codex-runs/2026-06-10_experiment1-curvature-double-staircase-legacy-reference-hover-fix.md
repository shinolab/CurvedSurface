# Experiment1 Curvature Double Staircase Legacy Reference / Hover Fix

Date: 2026-06-10

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseTrialManager.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseCondition.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseUIController.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1DisplayMmCalibrationHelper.cs`

## Reasons for each change

- The remaining Practice 1 ready arc/scale bar was caused by the legacy `Experiment1ReferenceCurveController`. Its component was disabled, but its `Awake()` could still create `Experiment1ReferenceCanvas`, and `showPreviewInExperimenterMode` could reactivate it. The suppression now forces the legacy reference controller into participant view, hides its reference and projected marker, then hides `Experiment1ReferenceCanvas` last.
- The legacy staircase runtime canvas is still hidden each update as a guard against Progress / old instruction overlays.
- W=10 tempo guide endpoint pause was changed to 0.5 seconds. W=30 remains at the existing 0.1 seconds.
- IMGUI label styles now keep the same text color for normal, hover, active, and focused states. This prevents text from fading when the mouse cursor overlaps instructions or labels.
- The shared `Experiment1TuningGuiDraw.MakeLabelStyle` now applies the same state-color fix for debug/status labels created through that helper.

## Manual verification steps in Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase.unity`.
2. Enter Play Mode and proceed to Practice 1 ready.
3. Confirm that the 3D preview remains visible, but the old right-side pink arc and black scale bar are gone.
4. Move the mouse cursor over title, instruction, response, and debug text. Confirm that text opacity/color does not change.
5. Enter a W=10 response screen, watch the tempo guide, and confirm it pauses at each endpoint for about 0.5 seconds.
6. Confirm W=30 guide behavior remains visually the same as before except for the already requested 20 mm/s speed.

## Send-call-rate estimate

No AUTD send path or TwinCAT link type was changed. The expected haptic send behavior remains the existing active loop rate, approximately 500 Hz when stimulus output is active. The legacy-reference suppression and hover-color fix are visual/UI-only.

## Remaining uncertainty

- Unity Play Mode was not executed from Codex to avoid touching generated Unity folders. Please verify visually in the Editor.
- If a different legacy object creates another canvas or camera-visible reference with a different name, it may need a similar runtime suppression pass. The known remaining source matched `Experiment1ReferenceCurveController` / `Experiment1ReferenceCanvas`.
