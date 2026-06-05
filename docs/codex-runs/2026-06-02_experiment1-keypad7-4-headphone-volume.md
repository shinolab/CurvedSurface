# Experiment1 Keypad 7/4 and Headphone Volume Instruction

## Summary

Updated Experiment1 participant adjustment input from keypad 8/5 to keypad 7/4 and added a headphone volume instruction line. AUTD send mode, randomization, CSV columns, practice flow, trial flow, and reference curve math were not changed.

## Edited Files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1TrialManager.cs`
  - Practice adjustment keys now use `UpArrow` / `Keypad7` for increasing curvature.
  - Practice adjustment keys now use `DownArrow` / `Keypad4` for decreasing curvature.
  - Main trial adjustment keys now use the same `UpArrow` / `Keypad7` and `DownArrow` / `Keypad4` mapping.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1UIController.cs`
  - Added the headphone volume instruction line.
  - Updated the experimenter-only stimulus-active hint from `Keypad8/5` to `Keypad7/4`.

## Input Mapping

```text
Increase curvature:
  UpArrow
  Keypad7

Decrease curvature:
  DownArrow
  Keypad4

Removed adjustment mapping:
  Keypad8
  Keypad5
```

The operation counts are still incremented through `Experiment1ReferenceCurveController.IncreaseCurvature(...)` and `DecreaseCurvature(...)`, so the new key mapping feeds the existing counters:

```text
upCount: UpArrow or Keypad7
downCount: DownArrow or Keypad4
adjustmentCount: upCount + downCount
```

## Headphone Instruction Text

```text
Please put on the headphones.

Ask the experimenter to adjust the volume.

The contact illustration shown during practice
will not appear in the main experiment.

In the main experiment, please rely on
what you feel and adjust the reference curve.

Press [S] to continue.
```

## Static Checks

- Confirmed `Experiment1TrialManager.cs` now references `Keypad7` / `Keypad4` for adjustment handling.
- Confirmed old `Keypad8` / `Keypad5` adjustment references are not present in the edited Experiment1 main files.
- Confirmed CSV header remains 29 columns and column order is unchanged:

```text
participantId,sessionId,trialIndex,randomSeed,conditionId,method,stimulusWidthMm,thetaMaxDeg,thetaMaxRad,startType,finalReferenceRadiusMm,finalControlU,matchedVisualCurvature,isEndpointResponse,aborted,trialStartTime,trialEndTime,derivedRadiusMm,derivedHeightMm,derivedCurvaturePerMm,initialControlU,initialReferenceRadiusMm,responseTimeSec,adjustmentCount,upCount,downCount,endpointType,startTrialIndex,isRetakeSession
```

## Manual Verification Steps in Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`.
2. Confirm there are no compile errors.
3. In Practice or Main trial, press `UpArrow` and confirm curvature increases and `upCount` increases.
4. Press `DownArrow` and confirm curvature decreases and `downCount` increases.
5. Press `Keypad7` and confirm curvature increases and `upCount` increases.
6. Press `Keypad4` and confirm curvature decreases and `downCount` increases.
7. Press `Keypad8` and confirm curvature does not change and `upCount` does not increase.
8. Press `Keypad5` and confirm curvature does not change and `downCount` does not increase.
9. Complete one or two main trials and confirm `adjustmentCount = upCount + downCount`.
10. Confirm CSV column count remains 29 and column order is unchanged.
11. Confirm Headphone Instruction shows:
    - `Please put on the headphones.`
    - `Ask the experimenter to adjust the volume.`

## Send-Call-Rate Estimate

No AUTD send implementation or NoAwait500Hz setting was changed. The existing Experiment1 NoAwait500Hz target remains nominally 5 Hz with 100 points per cycle, i.e. 500 focus send requests per second while stimulus is active.

## Remaining Uncertainty

- Unity Play Mode was not run from Codex, so keypad behavior and CSV counts still need manual Unity verification.
- The added Headphone Instruction line should fit the current instruction block, but final visual fit should be checked on the experiment display.
