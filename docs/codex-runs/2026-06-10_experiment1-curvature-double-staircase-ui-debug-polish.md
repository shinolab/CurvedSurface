# Experiment 1 Curvature Double Staircase UI/Debug Polish

Date: 2026-06-10

## Edited Files

- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseUIController.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureDoubleStaircaseTrialManager.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureReferenceView.cs`
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1CurvatureTempoGuideView.cs`

## Reasons For Changes

- Added a `T` key debug toggle that hides both the top-left status line and bottom-left debug overlay.
- Removed the Session ID field from participant registration, made the participant number initially blank, limited it to digits, and only shows the Space prompt for values 1-20.
- Converted participant, practice, main response, and response-choice copy to natural English.
- Updated response labels to `[C]` and `[F]`, and made the selected response display only `C` or `F`.
- Removed the practice-only note that responses are not saved as main trial rows.
- Removed the extra main-ready Japanese instruction text while keeping the `Press [S] to start.` footer.
- Delayed the break resume prompt and Space resume action until the countdown reaches 0:00.
- Added an animated Practice 1 preview with a green plane, pink convex surface, and virtual finger moving over the convex profile.
- Set UI, reference arc, and tempo guide execution order and pushed the full-screen white background behind other IMGUI elements so the arc and tempo guide are not covered.
- Made debug condition text show the active practice condition during practice and added an `appliedHaptic` line from `Experiment1Manager1C2D.CurrentCondition`.

## Manual Verification Steps In Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase.unity`.
2. Enter Play Mode.
3. Confirm participant registration starts with an empty participant number and no Session ID field.
4. Enter `1`; confirm `Press [Space] when ready.` appears. Try `21`; confirm it does not appear and Space shows a validation error.
5. Press `T`; confirm both the top-left status and bottom-left debug overlay disappear. Press `T` again; confirm both return.
6. In Practice 1 ready, confirm the bottom preview shows a green plane, pink convex surface, and a virtual finger moving over the convex profile.
7. In Practice response screens, confirm response labels are `[C]` and `[F]`, selected text is `Selected: C` or `Selected: F`, and the practice-save note is gone.
8. Confirm the reference arc and tempo guide are visible on response screens.
9. In debug overlay during Practice 1, confirm the condition line shows `W=30.0 theta=85.0` and `appliedHaptic` matches the active haptic condition.
10. At a break, confirm the Space prompt is hidden while remaining time is above 0:00, then appears at 0:00.

## Send-Call-Rate Estimate

No AUTD send-loop or TwinCAT link type code was changed. The expected send-call behavior remains the existing controller behavior, with the debug overlay still reporting the runtime loop/enqueue values. Based on the existing screenshots and code defaults, the nominal loop display remains approximately 500 Hz when active.

## Remaining Uncertainty

- Unity Editor was not launched from Codex to avoid touching `Library`, `Logs`, `obj`, or `UserSettings`.
- The Practice 1 preview is an isolated IMGUI schematic rather than a re-enabled legacy 3D preview flow; it should be visually close to the requested concept but still needs visual confirmation in Play Mode.
- The reference arc and tempo guide visibility fix relies on Unity script execution order for `OnGUI`; verify once in Play Mode.
