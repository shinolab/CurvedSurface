# Experiment1 Instruction Position / Text Fix

## Summary

Adjusted the Headphone Instruction and Main Experiment instruction body layout, enlarged the body font, and replaced the Main Experiment instruction text with the requested wording.

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1UIController.cs`
  - Moved the participant instruction body block for `HeadphoneInstruction` / `MainExperimentReady` upward.
  - Increased participant instruction font cap from `38` to `44` for those instruction pages.
  - Added a larger instruction body area for Experimenter view instruction pages as well.
  - Updated the Main Experiment wording.

## Layout change

Participant view instruction body blocks for:

```text
HeadphoneInstruction
MainExperimentReady
```

now use:

```text
anchorMin = (0.13, 0.32)
anchorMax = (0.87, 0.74)
fontSize cap = 44
```

The title/status area is unchanged.

Experimenter view instruction body blocks for the same states now use a larger right-side area:

```text
anchorMin = (0.55, 0.48)
anchorMax = (0.98, 0.88)
fontSize = experimenterInstructionFontSize * 1.15
```

## Main Experiment text

The Main Experiment body now reads:

```text
In the main experiment, the touched width may change
from trial to trial.

Please do not match the width itself.
Adjust the curve based on how strongly curved it feels.

Press [S] to continue.
```

## Headphone Instruction

The Headphone Instruction wording was kept, but it now uses the same raised body position and enlarged font treatment as Main Experiment.

## Registration ID check

Static checks performed:

- `P002` exists in `randomization_master.csv` with 48 rows and seed `260601002`.
- `P020` exists in `randomization_master.csv` with 48 rows and seed `260601020`.
- `Experiment1UIController.TryGetRegistrationValues()` still converts participant number to `P###`.
- `Experiment1Logger.Open()` still creates filenames as `experiment1_{participantId}_{sessionId}_{timestamp}.csv`, so `P002` / `P020` will appear in the CSV filename when those IDs are generated from registration.

## Manual verification steps

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`.
2. Enter Play Mode and proceed through practice.
3. Confirm Headphone Instruction title stays in place while the body appears higher and larger.
4. Confirm Main Experiment title stays in place while the body appears higher and larger.
5. Confirm the Main Experiment text matches the requested wording exactly.
6. Register participant number `2`; confirm `participantId=P002`, `randomSeed=260601002`, and the CSV filename contains `P002`.
7. Register participant number `20`; confirm `participantId=P020`, `randomSeed=260601020`, and the CSV filename contains `P020`.

## Send-call-rate estimate

No AUTD send logic was changed. The existing NoAwait500Hz target remains `5 Hz * 100 points/cycle = 500 focus sends/s`.

## Remaining uncertainty

- Unity Play Mode was not run from Codex, so exact on-screen spacing and font fit need visual confirmation in the editor.
