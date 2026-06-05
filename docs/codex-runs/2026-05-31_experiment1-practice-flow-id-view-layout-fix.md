# Experiment1 Practice Flow ID / View Layout Fix

## Summary

Updated the Experiment1 practice flow so participant/session IDs can be entered on the runtime registration screen, practice layouts differ between Experimenter and Participant views, and the selected view mode is preserved when moving from practice into the main experiment.

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1UIController.cs`
  - Added runtime TMP input fields for `participantId` and `sessionId`.
  - Added registration error text and English registration/practice instructions.
  - Hid the normal instruction/status panels while the registration panel is active.
  - Added the Practice 2 participant-only note.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1TrialManager.cs`
  - Moved randomization loading from `Start()` to registration confirmation.
  - Uses registration-entered IDs for randomization, logger filename, CSV rows, and debug panel.
  - Keeps practice trials out of the CSV and starts the main experiment at trial index 1.
  - Preserves the current view mode when entering the main experiment.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceCurveController.cs`
  - Added a practice participant reference-panel anchor so the right reference display can sit beside the practice preview.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1SceneLayoutController.cs`
  - Added a practice participant layout that hides the real/AUTD view and shows only the virtual preview camera.
  - Applies the participant-only practice preview theta override.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1CurveController1C2D.cs`
  - Added a visual-only preview theta override used for participant practice view.

## Registration input

The runtime registration panel now shows:

```text
Participant Registration
Participant ID:
[ P001 ]
Session ID:
[ S001 ]
Press [S] to continue.
```

The Inspector values are used only as initial field values. When registration is confirmed, the entered values replace the manager fields and are used by:

- `randomization_master.csv` participant row selection
- Experiment CSV filename
- Experiment CSV `participantId` / `sessionId` columns
- Experimenter debug panel

If either field is blank, the flow stays on registration and displays:

```text
Please enter participantId and sessionId.
```

If the participant is missing or invalid in `randomization_master.csv`, the loader error is shown on the registration panel and the flow does not proceed.

## Practice Experimenter View

Experimenter mode keeps the normal debug panel visible and uses the actual practice haptic condition for the visual surface preview:

- Practice 1: `W=40 mm`, `theta=45 deg`
- Practice 2: `W=20 mm`, `theta=90 deg`

The debug panel uses the active practice condition while in practice. CSV status is shown as:

```text
currentCsvPath: practice not logged
```

## Practice Participant View

Participant mode during practice hides the real/AUTD/focus view and calibration bar. It shows two main areas instead:

- left: virtual surface preview
- right: reference curve adjustment panel

The participant-side practice preview uses a visual-only `theta_max = pi/4` override so the shown surface curvature does not reveal the practice haptic theta. This override only changes the preview mesh; `Experiment1Manager1C2D` and AUTD haptic conditions are unchanged.

Practice 2 participant view shows this English note:

```text
Even if the touched area feels narrower,
match how strongly it feels raised, not its width.
```

The note is not shown in Practice 1 or main experiment.

## View Mode Preservation

The flow no longer forces Experimenter view when moving from practice/headphone instruction into the main experiment. If the user is in Participant view during practice, main trial 1 starts in Participant view; if they are in Experimenter view, main trial 1 starts in Experimenter view.

The existing `T` view-mode toggle and Tab no-action behavior were left unchanged.

## CSV / Randomization Checks

Static checks performed:

- `Assets/StreamingAssets/Experiment1/randomization_master.csv` exists.
- `P001` has 48 rows and random seed `260601001`.
- `P002` has 48 rows and random seed `260601002`.
- P001 trial 1/2 rows are still read from the master CSV order.
- `Experiment1Logger.cs` header remains 27 columns.
- No AUTD diagnostic columns were added back to the CSV header.
- Practice phases still do not call `logger.AppendTrial`.

## Not Changed

- AUTD send implementation
- NoAwait500Hz settings
- ReferenceCurve adjustment equations
- Main condition table
- Randomization loader schema
- CSV column order or count
- Production `1Curve` / `2Curves` files
- `Packages/`, `ProjectSettings/`, `UserSettings/`

## Manual Verification Steps in Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`.
2. Enter Play Mode and confirm the registration panel has editable `Participant ID` and `Session ID` fields.
3. Leave either field blank and press Space/Keypad0; confirm the flow does not proceed and the error text is shown.
4. Enter `P001` / `S001`; confirm P001 randomization is loaded with seed `260601001`.
5. Enter `P002` / `S003`; confirm P002 randomization is loaded with seed `260601002` and the output filename uses `P002_S003`.
6. In practice Experimenter view, confirm the debug panel appears and the preview matches the actual practice condition.
7. Toggle to Participant view during practice; confirm the left-bottom AUTD/focus view and calibration bar are hidden.
8. In Practice 2 Participant view, confirm the note appears; confirm it does not appear in Practice 1 or main experiment.
9. Confirm participant practice preview uses `theta_max = pi/4` visually while the haptic practice condition remains unchanged.
10. Start the main experiment from Participant view and confirm trial 1 stays in Participant view.
11. Complete the first main trial and confirm the CSV first row has `trialIndex=1`.
12. Confirm practice trials are not written to the CSV.
13. Confirm the CSV has 27 columns and `endpointType` is always populated.

## Send-call-rate estimate

No AUTD send logic was changed in this task. The existing NoAwait500Hz target remains `5 Hz * 100 points/cycle = 500 focus sends/s`.

## Remaining uncertainty

- Unity Play Mode was not run from Codex, so TMP input focus behavior and final layout positions need visual confirmation in the editor.
- The participant preview theta override is visual-only by code inspection; tactile equivalence should still be confirmed with the AUTD hardware active.
- The repository has unrelated pre-existing tracked/untracked changes outside this task, so only the Experiment1 practice-flow files listed above were considered for this report.
