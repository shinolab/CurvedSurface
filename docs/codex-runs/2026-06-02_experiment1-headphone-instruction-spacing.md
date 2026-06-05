# Experiment1 Headphone Instruction Spacing

## Summary

Adjusted only the Headphone Instruction text spacing so the volume instruction appears immediately after the headphone instruction, without an empty line between the two sentences.

## Edited Files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1UIController.cs`
  - Changed `Please put on the headphones.\n\nAsk the experimenter to adjust the volume.` to `Please put on the headphones.\nAsk the experimenter to adjust the volume.`

## Updated Text

```text
Please put on the headphones.
Ask the experimenter to adjust the volume.

The contact illustration shown during practice
will not appear in the main experiment.

In the main experiment, please rely on
what you feel and adjust the reference curve.

Press [S] to continue.
```

## What Was Not Changed

- Trial flow was not changed.
- Practice flow was not changed.
- AUTD / NoAwait settings were not changed.
- Randomization and CSV logging were not changed.
- Reference curve calculation was not changed.

## Manual Verification Steps in Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`.
2. Enter Play Mode.
3. Proceed to Headphone Instruction.
4. Confirm there is no blank line between:
   - `Please put on the headphones.`
   - `Ask the experimenter to adjust the volume.`
5. Confirm the remaining paragraph spacing is unchanged.

## Send-Call-Rate Estimate

No send implementation was changed. The existing Experiment1 NoAwait500Hz target remains unchanged.

## Remaining Uncertainty

- Unity Play Mode was not run from Codex, so the final visual spacing should be checked in Unity.
