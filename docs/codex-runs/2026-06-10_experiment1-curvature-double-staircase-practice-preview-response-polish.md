# Experiment1 Curvature Double Staircase Practice Preview / Response Polish

Date: 2026-06-10

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseUIController.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseTrialManager.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureReferenceView.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureTempoGuideView.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseCondition.cs`

## Reasons for each change

- Practice 1 ready now keeps the old 3D preview camera layout but suppresses legacy runtime UI canvases (`Experiment1StaircaseCanvas`, `Experiment1ReferenceCanvas`) and disables the old reference curve controller output. This targets the unwanted Progress display, old reference arc/scale bar, and `Press [S] to begin.` overlay without deleting or moving scene assets.
- Practice 1 ready no longer shows the new response reference arc during the ready state. The ready screen uses only the 3D preview plus the current instruction/space prompt.
- Practice 1 ready instruction text uses the normal body size again instead of the smaller fallback style.
- Response reference view now draws the screen curve and a black comparison scale bar only. The adjacent `10 mm` / `30 mm` label, the three vertical width markers, and the on-screen kappa/R label were removed.
- Reference kappa/R and tempo guide speed/range/width were moved into Debug Log output so they are only visible when the `T` debug toggle is enabled.
- `Press [Enter] to confirm.` is now shown only after C or F has been selected.
- Tempo guide speed was changed from `40 mm/s` to `20 mm/s`.
- Tempo guide bar length now uses the actual configured range without the previous 80 px minimum, so W=10 displays a 10 mm guide span and W=30 displays a 30 mm span.

## Manual verification steps in Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase.unity`.
2. Enter Play Mode and register a participant number from 1 to 20.
3. On Practice 1 ready, confirm that only the 3D preview, current instruction text, and `Press [Space] to continue.` are visible. Confirm that Progress, old right-side reference arc/scale bar, and `Press [S] to begin.` are hidden.
4. Press Space to enter Practice 1 response. Confirm that the arc is visible, the scale bar above it is black, there is no `10 mm` / `30 mm` label, and there are no vertical marker lines overlapping the arc.
5. Confirm that `Press [Enter] to confirm.` is hidden before selecting a response, then press C or F and confirm that it appears.
6. Press `T` to toggle Debug Log. Confirm that reference kappa/R and guide speed/range/width appear only in the debug overlay.
7. Check Practice 3 or a W=10 condition and confirm that the tempo guide span is visibly shorter than W=30 and reports width `10mm` in Debug Log.
8. Confirm that the break screen still allows Space before Remaining reaches 00:00 while showing the Space prompt only after 00:00.

## Send-call-rate estimate

No AUTD send path or TwinCAT link type was changed. Expected haptic send behavior remains the existing active loop rate, approximately 500 Hz when stimulus output is active. The response/reference/tempo guide changes are visual/debug-only and should not add AUTD send calls.

## Remaining uncertainty

- Unity Play Mode was not executed from Codex to avoid touching generated Unity folders. Visual verification should be done in the Editor.
- If another legacy runtime Canvas with a different object name is created by scene-local components, it may still need the same runtime suppression treatment. The observed overlays match `Experiment1StaircaseCanvas` and `Experiment1ReferenceCanvas`.
