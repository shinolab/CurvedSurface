# Experiment2_ToH UI Registration Practice Visual Fix

## Summary

Applied the Task 5b UI fixes for Experiment2_ToH:

- Registration now shows only a Participant ID input.
- Participant ID remains editable and still maps numeric input to `P001` style IDs.
- Practice two-view no longer hides the left-side `CameraVirtual` visualization behind the full-screen UI background.
- Practice 1 distance changed from 24 mm to 48 mm.
- Practice/Main stimulus text now shows `Selected` before `Press [Enter]`.
- Main stimulus text now explicitly says `about 3 strokes`.

## Edited files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs`
  - Removed visible Session ID and Random Seed inputs from the runtime registration UI.
  - Changed the visible label to `Participant ID:`.
  - Kept the input default as `1` and explicitly left it editable.
  - Changed registration validation text to `Please enter a valid participant ID.`
  - Derived `sessionId = S001` and `randomSeed = participant number` internally.
  - Disabled the full-screen background panel during practice participant two-view.
  - Swapped stimulus response text order to `Selected` then `Press [Enter]`.
  - Updated main stimulus text to include `about 3 strokes`.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - Changed Practice 1 distance from 24 mm to 48 mm.

## Registration UI changes

Registration now displays only:

```text
Participant ID:
```

The input starts as:

```text
1
```

Mapping remains:

```text
1   -> P001
2   -> P002
12  -> P012
101 -> P101
```

Internal values are now fixed/derived:

- `sessionId = S001`
- `randomSeed = participant number`

Registration transition remains Space only. S, Keypad0, and Enter are not used to advance registration.

## Practice condition change

Practice conditions are now:

- Practice 1: Position, W=15 mm, theta=pi/4, distance=48 mm, expected=Two
- Practice 2: Position, W=15 mm, theta=pi/4, distance=0 mm, expected=One
- Practice 3: Position, W=15 mm, theta=pi/4, distance=12 mm, expected=ambiguous / depends on perception

Only Practice 1 distance changed.

## Practice two-view visualization fix

Cause:

- The runtime canvas is `ScreenSpaceOverlay`.
- The participant `_backgroundPanel` was full-screen and active during practice two-view.
- That full-screen panel could cover the left-side `CameraVirtual` preview.

Fix:

- During participant practice two-view, `_backgroundPanel` is inactive.
- `_mainPanel` remains on the right side with `panelBackgroundColor`, so the instruction text stays readable.
- Main participant view still hides bump/finger visualization and uses text-only UI.

## Text order change

Practice stimulus now uses:

```text
Move your finger left and right about 3 strokes.

If it feels like one bump, press [1].
If it feels like two bumps, press [2].

Selected: -

Press [Enter] to confirm.
```

Main stimulus now uses:

```text
Move your finger left and right about 3 strokes.

If it feels like one, press [1].
If it feels like two, press [2].

Selected: -

Press [Enter] to confirm.
```

The existing behavior remains: 1/2 only selects a response; staircase updates only on Enter/KeypadEnter confirmation.

## What was not changed

- Randomization CSV loader / generator.
- Stage order CSV.
- Undo / one-trial-back.
- Retake / resume.
- Practice 2 and Practice 3 conditions.
- Staircase core.
- NoAwait lockless send implementation.
- `SendStaticSafely` behavior.
- `openAutdOnStart=true`.
- WTheta geometry.
- Position / Strength geometry.
- Curve / Plane / Finger visual scripts.
- Response key mapping.
- Registration Space-only transition.
- Stimulus start keys after registration: S / Space / Keypad0.
- Manual method/theta/distance controls disabled.
- O manual AUTD open disabled.
- Old Experiment2 scene.

## Verification

- Unity batch run completed with exit code 0.
- Log checked: no `error CS`, compilation failed, exception, NullReferenceException, or Missing Script strings.
- `Experiment2_ToH.unity` checked: no `m_Script: {fileID: 0}` pattern.
- Registration strings checked: `Participant ID:` remains, Session ID / Random Seed visible labels are removed from `CreateRegistrationUi`.
- Practice 1 condition checked: distance is `48.0f`.
- NoAwait-related code remains present with `NoAwaitFireAndForget` and `SendLockUsedInNoAwait => false`.
- Scene settings checked:
  - `sendMode: 1`
  - `openAutdOnStart: 1`
  - `enableManualDebugControls: 0`
  - `widthMaxMm: 15`

## Manual check procedure

1. Open `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity`.
2. Press Play.
3. Confirm Registration shows only `Participant ID:`.
4. Confirm initial value is `1`.
5. Click the input field and edit it with keyboard to `2` or `12`.
6. Confirm S / Keypad0 / Enter do not advance Registration.
7. Confirm Space advances to Practice.
8. In Experimenter debug or CSV, confirm `1 -> P001`, `2 -> P002`, `12 -> P012`.
9. Confirm Practice 1 distance is 48 mm.
10. Confirm Practice 2 distance is 0 mm and Practice 3 distance is 12 mm.
11. In Practice participant view, confirm the left-side virtual bump/finger visualization is visible.
12. Confirm the right-side instruction text remains readable on a white panel.
13. Confirm Practice stimulus and Main stimulus show `Selected` before `Press [Enter]`.
14. Confirm Main stimulus includes `about 3 strokes`.
15. Confirm Main participant view does not show bump/finger visualization.

## Remaining uncertainty

- Unity GUI Play-mode interaction was not performed in this batch-only environment.
- AUTD hardware/TwinCAT behavior was not tested.
- The visualization fix is based on the identified overlay cause and code inspection; final confirmation should be done in Unity GUI.

## Next phase

- Run the manual GUI checklist above.
- If Participant ID input still cannot be edited, inspect EventSystem focus and TMP input raycast behavior in Play mode.
- If the left preview is still hidden, inspect canvas sorting and any additional overlay objects in the active scene.
