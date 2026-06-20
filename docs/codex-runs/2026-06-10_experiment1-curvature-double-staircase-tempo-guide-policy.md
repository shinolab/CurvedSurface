# Experiment1 Curvature Double Staircase Tempo Guide Policy

Date: 2026-06-10

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseCondition.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureTempoGuideView.cs`

## Reasons for each change

- Tempo guide speed was changed to a fixed `30 mm/s`.
- Tempo guide movement width was changed to a fixed `30 mm` regardless of stimulus width by using a fixed half-range of `15 mm`.
- Endpoint pause was changed to a fixed `0.2 s` at both left and right ends, regardless of stimulus width.
- The tempo guide scale bar line and endpoint ticks were removed from the on-screen drawing. The guide dot still moves across the same 30 mm span.
- The comparison scale bar above the response arc was not changed and remains visible.
- Debug Log guide text now includes the fixed pause value in addition to speed, range, and width.

## Manual verification steps in Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase.unity`.
2. Enter Play Mode and proceed to a response screen.
3. Confirm that the tempo guide shows only the moving dot, with no horizontal scale bar or endpoint ticks.
4. Confirm that the comparison scale bar above the response arc is still visible.
5. Confirm that W=10 and W=30 response screens both use the same 30 mm movement span.
6. Confirm that the guide speed is 30 mm/s and that the dot waits about 0.2 s at both endpoints.
7. Press `T` and confirm the Debug Log reports `guide: 30mm/s range +/-15mm width=30mm pause=0.2s`.

## Send-call-rate estimate

No AUTD send path or TwinCAT link type was changed. The expected haptic send behavior remains the existing active loop rate, approximately 500 Hz when stimulus output is active. These changes are visual tempo-guide settings only.

## Remaining uncertainty

- Unity Play Mode was not executed from Codex to avoid touching generated Unity folders. Please verify the dot-only guide visually in the Editor.
- The scene YAML may still contain an old serialized `barColor` value until Unity saves the scene, but the field is no longer used by `Experiment1CurvatureTempoGuideView`.
