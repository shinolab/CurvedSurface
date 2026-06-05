# Experiment1 Practice Flow Registration / Layout / Preview Fix

## Summary

Adjusted the Experiment1 practice flow UI so registration is a full-screen participant-number entry screen, practice ready states show the preview/reference before AUTD output starts, and the participant practice preview uses the same display theta for both the surface mesh and finger visualization.

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1UIController.cs`
  - Replaced runtime `participantId` / `sessionId` text inputs with a single `Participant number` TMP input.
  - Converts participant numbers `1..20` into `P001..P020`.
  - Fixes `sessionId` to `S001`.
  - Makes the registration panel full-screen opaque white.
  - Moves participant practice instruction text into the right-side reference area and reduces practice font size.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1TrialManager.cs`
  - Shows the reference curve already in `Practice1Ready` / `Practice2Ready`.
  - Keeps AUTD inactive during practice ready, then activates it only after Space/Keypad0 starts practice.
  - Uses the generated `participantId` / fixed `sessionId` for randomization and logging.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceCurveController.cs`
  - Adjusted practice participant reference panel anchors to sit in the right half with room for instructions and the Practice 2 note.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1SceneLayoutController.cs`
  - Applies the practice participant display theta override to both surface preview and finger preview controllers.
- `Assets/Scenes/Experiment1_OneCurveCurvature/FingerController1C2D_Experiment1.cs`
  - Added a visual-only preview theta override for finger display.

## Participant Number Input

The registration screen now asks only for:

```text
Participant number:
[ 1 ]
```

Valid input is `1` through `20`. The conversion is:

```text
1  -> participantId=P001
3  -> participantId=P003
20 -> participantId=P020
```

`sessionId` is fixed as:

```text
S001
```

Invalid or blank input keeps the flow on registration and shows:

```text
Please enter a number from 1 to 20.
```

The existing start-key behavior was kept: Space and Keypad0 confirm registration. The UI label `[S]` corresponds to the taped Keypad0 label used for participants.

## Full-screen Registration Background

The registration panel now stretches over the full screen with an opaque white background. It is created last in the runtime canvas hierarchy, so it covers camera previews, debug panels, black borders, and previous UI while registration is active.

## Practice Ready Display

`Practice1Ready` and `Practice2Ready` now call `referenceCurve.SetVisible(true)`. This means preview/reference UI is visible before starting the haptic output. AUTD output remains off in ready states because `autdController.SetStimulusActive(false)` is still called there.

Flow:

```text
PracticeReady:
  preview/reference visible
  AUTD inactive

PracticeActive:
  preview/reference visible
  AUTD active
```

Practice rows are still not written to CSV.

## Practice Participant Layout

Participant practice view keeps only the intended two areas visible:

- left: virtual surface/finger preview
- right: reference curve and instructions

The real/AUTD view is disabled, debug panel is hidden by participant mode, and the reference curve calibration bar remains hidden in participant mode.

## Practice 2 Preview Theta

The participant-side practice preview now applies `displayThetaMax = pi/4` to:

- `Experiment1CurveController1C2D` surface mesh
- `FingerController1C2D_Experiment1` virtual finger display

The finger controller maps the current tactile finger X into a normalized travel coordinate and then reprojects it into the display-theta travel width. It also recomputes display-only `curveRadius`, `curveHeightDepth`, and `delay` from `displayThetaMax`.

This is visual-only. `Experiment1Manager1C2D`, AUTD focus calculation, and the Practice 2 tactile condition remain unchanged:

```text
Practice 2 tactile condition:
  W=20 mm
  theta_max=pi/2
```

## Practice 2 Note

The Practice 2 participant note remains:

```text
Even if the touched area feels narrower,
match how strongly it feels raised, not its width.
```

It is displayed in the right-side instruction area under the reference/instruction text and uses the reduced practice participant font size so it is less likely to run off-screen.

## Static Verification

Checked from the repository:

- `P001` exists in `randomization_master.csv` with 48 rows and seed `260601001`.
- `P003` exists with 48 rows and seed `260601003`.
- `P020` exists with 48 rows and seed `260601020`.
- `Experiment1Logger.cs` still writes 27 CSV columns.
- No AUTD diagnostic columns were added.
- `logger.AppendTrial` is still only used for main completed/aborted trials, not practice completion.
- No `Packages/`, `ProjectSettings/`, or `UserSettings/` files were edited.

## Manual Verification Steps in Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`.
2. Enter Play Mode.
3. Confirm registration is full-screen white and no preview/reference/debug/black border is visible behind it.
4. Click the participant number input and type `1`; confirm with Space or Keypad0.
5. Confirm debug/randomization uses `participantId=P001`, `sessionId=S001`, and seed `260601001`.
6. Repeat with `3`; confirm `participantId=P003`, `sessionId=S001`, and seed `260601003`.
7. Try blank, `0`, and `21`; confirm the flow does not proceed and the error message appears.
8. Confirm `Practice1Ready` shows preview and reference before pressing Space/Keypad0.
9. Confirm AUTD output is off during `Practice1Ready` / `Practice2Ready` and on during active practice.
10. In participant practice view, confirm left-bottom AUTD/focus preview, debug panel, calibration bar, and registration background are not visible.
11. Confirm Practice 2 participant preview shows the surface and finger aligned to the `pi/4` display curve.
12. Confirm the Practice 2 note appears only in Practice 2 and does not overlap the preview/reference.
13. Confirm practice trials are not saved to CSV and the first main trial is CSV row 1 with `trialIndex=1`.
14. Confirm the CSV has 27 columns and `endpointType` is populated.

## Send-call-rate estimate

No AUTD send logic was changed. The existing NoAwait500Hz target remains `5 Hz * 100 points/cycle = 500 focus sends/s`.

## Remaining uncertainty

- Unity Play Mode was not run from Codex, so final TMP input focus behavior and exact on-screen layout need editor confirmation.
- The finger preview alignment is a visual-only geometric remap; it should be checked visually in Practice 2 participant mode with mouse/finger movement.
- The on-screen `[S]` text still refers to the participant keypad label. The actual begin keys remain Space and Keypad0 to avoid changing the established key-input specification.
