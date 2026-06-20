# Experiment1 Curvature Double Staircase Practice 1 Tempo / Debug Default

Date: 2026-06-10

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseTrialManager.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseUIController.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseCondition.cs`

## Reasons for each change

- Practice 1 response now hides the tempo guide by setting only Practice 1 `ShowTempoDuringResponse` to `false`.
- Practice 2 response, Practice 3 response, and all main response screens still show the tempo guide.
- Debug Log now starts hidden on Play by forcing `showDebugOverlay = false` in `Awake()` and `Start()`, even if the scene has an older serialized `showDebugOverlay: 1` value.
- The UI controller default debug flag is also false for newly added components.
- Tempo guide speed was changed to `40 mm/s`.
- The response arc comparison scale bar was not changed and remains visible.

## Manual verification steps in Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase.unity`.
2. Enter Play Mode and confirm that the upper-left status/debug text and lower-left Debug Log are hidden initially.
3. Press `T` and confirm the Debug Log appears; press `T` again and confirm it hides.
4. Go to Practice 1 response and confirm the tempo guide dot is not shown.
5. Confirm the arc and its comparison scale bar are still visible on Practice 1 response.
6. Proceed to Practice 2 response and Practice 3 response and confirm the tempo guide dot is shown.
7. In main response screens, confirm the tempo guide dot is shown.
8. With Debug Log visible on a response where the guide is shown, confirm it reports `guide: 40mm/s ...`.

## Send-call-rate estimate

No AUTD send path or TwinCAT link type was changed. The expected haptic send behavior remains the existing active loop rate, approximately 500 Hz when stimulus output is active. These changes are visual/UI state changes only.

## Remaining uncertainty

- Unity Play Mode was not executed from Codex to avoid touching generated Unity folders. Please verify the initial Debug Log state and Practice 1 response in the Editor.
