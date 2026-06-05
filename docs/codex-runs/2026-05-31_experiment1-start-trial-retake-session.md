# Experiment1 Start Trial / Retake Session

## Summary

Experiment1 registration now accepts a participant number and a start trial index. Start trial 1 keeps the normal practice flow. Start trial 2-48 is treated as a retake session, skips practice, shows Headphone Instruction and Main Experiment screens, then resumes from the requested main-experiment trial.

## Edited Files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1UIController.cs`
  - Added the Start trial input field to the registration screen.
  - Participant number is validated as 1-20 and converted to `P001`-`P020`.
  - Start trial is validated as 1-48, with empty input treated as 1.
  - Registration confirmation text remains Space-only.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1TrialManager.cs`
  - Added `startTrialIndex` and `isRetakeSession` runtime state.
  - Start trial 1 enters Practice 1/2 as before.
  - Start trial 2-48 skips practice and starts the main experiment at `startTrialIndex - 1`.
  - Debug panel now includes `startTrialIndex` and `isRetakeSession`.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1Logger.cs`
  - Added `startTrialIndex` and `isRetakeSession` to the CSV row tail.

## Flow

- Normal session:
  - Registration: participant number `1`, start trial `1`
  - Participant/session: `P001` / `S001`
  - Flow: Practice 1 -> Practice 2 -> Headphone Instruction -> Main Experiment -> Trial 1
  - CSV: `startTrialIndex=1`, `isRetakeSession=False`
- Retake session:
  - Registration: participant number `1`, start trial `30`
  - Participant/session: `P001` / `S001`
  - Flow: Headphone Instruction -> Main Experiment -> Trial 30
  - CSV: first saved row should have `trialIndex=30`, `startTrialIndex=30`, `isRetakeSession=True`

## CSV Header

The logger now writes 29 columns:

```text
participantId,sessionId,trialIndex,randomSeed,conditionId,method,stimulusWidthMm,thetaMaxDeg,thetaMaxRad,startType,finalReferenceRadiusMm,finalControlU,matchedVisualCurvature,isEndpointResponse,aborted,trialStartTime,trialEndTime,derivedRadiusMm,derivedHeightMm,derivedCurvaturePerMm,initialControlU,initialReferenceRadiusMm,responseTimeSec,adjustmentCount,upCount,downCount,endpointType,startTrialIndex,isRetakeSession
```

`startTrialIndex` and `isRetakeSession` were appended at the right end. Existing column names and order before these two columns were preserved.

## Static Checks

- Confirmed the CSV header has 29 columns and ends with:
  - `endpointType`
  - `startTrialIndex`
  - `isRetakeSession`
- Confirmed `Assets/StreamingAssets/Experiment1/randomization_master.csv` includes:
  - `P001`: 48 rows, randomSeed `260601001`
  - `P002`: 48 rows, randomSeed `260601002`
  - `P020`: 48 rows, randomSeed `260601020`
- Confirmed registration confirmation uses `Space`; begin/continue screens still accept `Space` and `Keypad0`.

## Manual Verification Steps in Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`.
2. Confirm there are no compile errors.
3. Run Play Mode and enter participant number `1`, start trial `1`.
4. Press Space on registration and confirm the flow enters Practice 1 and Practice 2 before the main experiment.
5. Complete one main trial and confirm the CSV filename contains `P001` and the row has `startTrialIndex=1`, `isRetakeSession=False`.
6. Run Play Mode again and enter participant number `1`, start trial `30`.
7. Press Space on registration and confirm practice is skipped.
8. Continue through Headphone Instruction and Main Experiment screens, then confirm the first main trial is Trial 30.
9. Complete one trial and confirm the CSV row has `trialIndex=30`, `startTrialIndex=30`, `isRetakeSession=True`.
10. Run participant number `2`, start trial `1`, and confirm `P002`, randomSeed `260601002`, and a filename containing `P002`.
11. Run participant number `20`, start trial `1`, and confirm `P020`, randomSeed `260601020`, and a filename containing `P020`.

## Send-Call-Rate Estimate

No AUTD send implementation or NoAwait500Hz setting was changed in this task. The existing Experiment1 NoAwait500Hz target remains the scene/controller setting, with a nominal 5 Hz LM cycle and 100 points per cycle, i.e. 500 focus send requests per second while stimulus is active.

## Remaining Uncertainty

- Unity Play Mode was not run from Codex, so the normal/retake flows and generated CSV rows still need the manual Unity checks above.
- The randomization CSV was inspected statically, but the active runtime path should still be confirmed in Unity through the debug panel and generated CSV.
