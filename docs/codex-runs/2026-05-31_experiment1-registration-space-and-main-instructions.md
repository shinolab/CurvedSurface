# Experiment1 Registration Space Key / Main Instruction Fix

## Summary

Updated the Experiment1 registration and pre-main-experiment flow so participant number entry starts blank, registration advances only with Space, and the headphone/main instruction pages are split before the first main trial.

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1UIController.cs`
  - Participant number input now starts blank.
  - Registration instruction now says `Press [Space] to continue.`
  - Added the new `HeadphoneInstruction` explanatory text.
  - Added the new `MainExperimentReady` explanatory text.
  - Reduced participant instruction font size for the two main instruction pages.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1TrialManager.cs`
  - Registration confirmation now responds only to `KeyCode.Space`.
  - `Keypad0` is no longer a registration confirmation key.
  - `HeadphoneInstruction` now advances to `MainExperimentReady`.
  - `MainExperimentReady` now waits for the normal begin key before entering `TrialReady`.
  - Logger opening is delayed until the first `EnterTrialReady()` call.

## Registration Input

The participant number field is created with an empty value:

```text
Participant number:
[    ]
```

The conversion remains:

```text
1  -> P001
2  -> P002
20 -> P020
```

`sessionId` remains fixed internally:

```text
S001
```

This value is still used for the CSV filename, CSV `sessionId` column, and debug panel.

## Registration Confirmation Key

Registration now checks only:

```csharp
Input.GetKeyDown(KeyCode.Space)
```

The shared begin-key helper still includes:

```text
Space
Keypad0
```

but it is used only after registration, preserving Practice / HeadphoneInstruction / MainExperimentReady / TrialReady behavior. `Keypad0` can no longer confirm registration.

## HeadphoneInstruction Text

The new HeadphoneInstruction text is:

```text
Please put on the headphones.

The contact illustration shown during practice
will not appear in the main experiment.

In the main experiment, please rely on
what you feel and adjust the reference curve.

Press [S] to continue.
```

## MainExperimentReady Text

The new MainExperimentReady text is:

```text
In the main experiment, the touched width may change
from trial to trial.

Please do not match the width itself.
Adjust the curve based on how strongly the surface
feels raised or curved.

Press [S] to continue.
```

## MainExperimentReady Stop

The flow is now:

```text
HeadphoneInstruction
  Space / Keypad0
  -> MainExperimentReady

MainExperimentReady
  Space / Keypad0
  -> TrialReady

TrialReady
  Space / Keypad0
  -> StimulusActive
```

`MainExperimentReady` no longer immediately falls through into `TrialReady`.

## CSV / Randomization Checks

Static checks performed:

- CSV header remains 27 columns.
- `P002` exists in `randomization_master.csv` with 48 rows and seed `260601002`.
- `P020` exists in `randomization_master.csv` with 48 rows and seed `260601020`.
- `logger.AppendTrial` is still only used for completed/aborted trial responses.
- `HeadphoneInstruction` and `MainExperimentReady` do not write CSV rows.

## What Was Not Changed

- AUTD send mode
- NoAwait500Hz implementation
- `randomization_master.csv`
- Randomization loader schema
- Experiment CSV columns/order
- Main condition table
- Practice conditions
- Practice and main begin-key mapping after registration
- Production `1Curve` / `2Curves`
- `Packages/`, `ProjectSettings/`, `UserSettings/`

## Manual Verification Steps

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`.
2. Enter Play Mode.
3. Confirm the Participant number input starts blank.
4. Confirm blank, `0`, and `21` do not advance.
5. Type `2` and press Space; confirm `participantId=P002`, `sessionId=S001`, random seed `260601002`.
6. Restart and type `20`, then press Space; confirm `participantId=P020`, `sessionId=S001`, random seed `260601020`.
7. Confirm pressing Keypad0 on the registration screen does not advance.
8. Complete practice and confirm `HeadphoneInstruction` displays the new headphone/contact-illustration text.
9. Press Space or Keypad0 and confirm the flow stops at `MainExperimentReady`.
10. Confirm `MainExperimentReady` displays the width/raised-or-curved instruction.
11. Press Space or Keypad0 and confirm `TrialReady` appears.
12. Confirm `TrialReady` stays short, e.g. `Trial 1 / 48` and `Press [S] to begin`.
13. Complete the first main trial and confirm it is the first CSV row with `trialIndex=1`.
14. Confirm CSV remains 27 columns and uses the participant ID generated from the registration number.

## Send-call-rate estimate

No AUTD send logic was changed. The existing NoAwait500Hz target remains `5 Hz * 100 points/cycle = 500 focus sends/s`.

## Remaining uncertainty

- Unity Play Mode was not run from Codex, so input focus behavior and page layout should be confirmed in the editor.
- If TMP input consumes Space while focused differently on the target Unity version, registration may require clicking outside the input before pressing Space; this should be verified during Play Mode.
