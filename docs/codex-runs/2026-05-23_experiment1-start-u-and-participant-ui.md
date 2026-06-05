# Experiment1 Start-U and Participant UI Update

## Purpose

Apply the ReferenceCurveTuning decision to the production Experiment1 scene: LowStart and HighStart are now defined on the ExponentialControl normalized control axis, and Participant mode is simplified for subjects.

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceCurveController.cs`
  - Added `ReferenceStartDefinitionMode`.
  - Added ControlU-based LowStart/HighStart settings.
  - Added computed start-radius properties for debug and CSV logging.
  - Hid the calibration bar in Participant mode and added a small Experimenter-mode offset.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1TrialManager.cs`
  - Added start-definition values to the debug panel and trial log entry.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1Logger.cs`
  - Appended start-definition columns to the CSV without renaming existing columns.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1UIController.cs`
  - Enlarged Participant trial/instruction text.
  - Removed abort text from Participant instructions.
  - Moved Participant instruction/status panels to subject-facing positions.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`
  - Set production Inspector defaults for ControlU starts and participant text sizes.

No production `1Curve` or `2Curves` files were edited by this task.

## ControlU mode

`ReferenceStartDefinitionMode.ControlU` initializes the reference curve on the same normalized axis used by `ExponentialControl`.

- HighStart trial: `controlU = highStartInitialU`
- LowStart trial: `controlU = lowStartInitialU`
- Then `R_ref` is computed from `controlU` using the existing ExponentialControl mapping.

Production defaults:

- `startDefinitionMode = ControlU`
- `highStartInitialU = 0.15`
- `lowStartInitialU = 0.85`

With the current production tuning values (`R_ref_min = 2`, `R_ref_max = 150`, `beta = 6.5`), the computed start radii are approximately:

- `computedHighStartRadius = 2.021584 mm`
- `computedLowStartRadius = 10.151504 mm`

## Computed radius formula

The existing ExponentialControl formula is unchanged:

```text
f(u) = (exp(beta * u) - 1) / (exp(beta) - 1)
R_ref = R_ref_min * exp(log(R_ref_max / R_ref_min) * f(u))
```

For very small `beta`, the existing safe fallback treats `f(u) = u`.

## Trial initialization timing

`Experiment1TrialManager` already calls `referenceCurve.ResetForStartType(...)` in both `EnterTrialReady()` and `StartCurrentTrial()`. The reset now initializes both `controlU` and `R_ref`, so a previous trial's adjusted value is not carried into the next trial.

## Participant UI changes

- Participant mode hides the calibration bar.
- Experimenter mode still shows the calibration bar, offset upward by 18 px.
- Participant `Trial x / 56` is shown near the top center with `participantTrialFontSize = 72`.
- Participant instruction text is centered below the reference arc with `participantInstructionFontSize = 72`.
- Participant mode no longer displays `Press Esc to abort`.
- The adjustment instruction uses ASCII fallback text:

```text
Adjust the curve with [Up] / [Down]
Press Enter to confirm
```

This avoids possible TextMeshPro glyph warnings from arrow characters.

## CSV columns appended

Existing CSV columns were preserved. These columns were appended at the end:

- `startDefinitionMode`
- `highStartInitialU`
- `lowStartInitialU`
- `computedHighStartRadius`
- `computedLowStartRadius`
- `initialControlU`

The previous ExponentialControl and arc-display columns remain in place.

## Inspector items to verify

On `Experiment1_OneCurveCurvature` / `Experiment1ReferenceCurveController`:

- `Start Definition Mode = ControlU`
- `High Start Initial U = 0.15`
- `Low Start Initial U = 0.85`
- `Adjustment Mode = ExponentialControl`
- `Exponential Control Beta = 6.5`
- `Single Press Control Step = 0.01`
- `Hold Control Step = 0.015`
- `Calibration Bar Measured Mm = 83`

On `Experiment1UIController`:

- `Toggle View Mode Key = Tab`
- `Participant Trial Font Size = 72`
- `Participant Instruction Font Size = 72`

## Unity manual verification

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`.
2. Confirm there are no compile errors.
3. Enter Play mode.
4. Confirm `Start Definition Mode` is `ControlU`.
5. In Experimenter mode, confirm debug panel shows `highStartInitialU`, `lowStartInitialU`, computed start radii, and `initialControlU`.
6. On a HighStart trial, confirm `initialControlU = 0.15`.
7. On a LowStart trial, confirm `initialControlU = 0.85`.
8. Confirm Up/Down short press and hold still adjust the curve using ExponentialControl.
9. Press Tab and confirm Participant mode hides debug/condition details and the calibration bar.
10. Confirm Participant mode shows large `Trial x / 56` at top center.
11. Confirm TrialReady shows large `Press Space to start` below the reference arc.
12. Confirm StimulusActive shows `[Up] / [Down]` and `Press Enter to confirm`, with no abort instruction.
13. Press Enter and confirm CSV output includes the appended start-definition columns.
14. Press Esc and confirm abort still works.

## Send-call-rate estimate

Not relevant for this task. AUTD send logic, condition generation, and haptic timing were not changed.

## Remaining uncertainty

- Unity compile and visual layout need to be confirmed in the editor.
- The chosen `LowStartU = 0.85` maps to about `10.15 mm` with `beta = 6.5`; this is expected from the requested normalized-control definition, but the perceptual start point should still be checked in Play mode.
