# Experiment1 Staircase Step2 Randomization / Stage / Undo

## Summary

Implemented Step 2 production-operation support for `Experiment1_OneCurveCurvature_Staircase`: fixed participant randomization, stage-synchronized staircase progression, C/F response keys, one-step Undo, Abort rows, and expanded CSV columns.

Unity batchmode compile succeeded. Log:
`_outputs/unity-compile-experiment1-staircase-step2.log`

## What was kept

- NoAwait500Hz
- LatestOnlySingleSender
- existing tactile geometry
- Step1 staircase core
- 5-reversal track finish rule
- reference curve radius mapping

## What was changed

- response keys C/F
- Keypad7 / Keypad4 mapping
- stage-synchronized progression
- randomization_master.csv
- randomization loader / validator
- one-step Undo
- abort row
- CSV columns

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseCondition.cs`
  - Added `TrackOrderId`, response code helpers, reversal radius text, endpoint clamp censor flags, and deep-copy support for Undo.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseRandomization.cs`
  - Added CSV loader and participant validator for `randomization_master.csv`.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseTrialManager.cs`
  - Added participant number resolution, production randomization loading, stage-synchronized track selection, C/F key handling, one-step Undo, Abort row logging, and experimenter debug status.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseLogger.cs`
  - Expanded Step 2 CSV schema and row serialization.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseUIController.cs`
  - Updated participant-facing response text to C/F and added stage info to experimenter status.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase.unity`
  - Serialized Step 2 defaults: participant number, randomization master enabled, fallback disabled, legacy numeric keys disabled.
- `Assets/StreamingAssets/Experiment1_Staircase/randomization_master.csv`
  - Added fixed P001-P020 randomization table.

## Randomization CSV schema

`participantId, randomSeed, stageIndex, stageOrderIndex, trackOrderId, trackId, conditionId, method, stimulusWidthMm, thetaMaxDeg, thetaMaxRad, startType, xStart, xMin, xMax, stepInitial, stepAfterFirstReversal, stepAfterSecondReversal, targetReversals`

Generated participants:

- `P001` to `P020`
- seeds `260604001` to `260604020`
- each participant has `5 stages * 36 tracks = 180 rows`
- total data rows: `3600`

Validation performed outside Unity confirmed P001-P020 row counts, stage counts, unique track counts, and 36 unique W/theta/method/start combinations.

## Response mapping

- `Keypad7` / `C`: `responseCode=C`, `responseKey=Keypad7` or `C`, `responseLabel=VisualMoreCurvedThanTactile`, `directionAfterResponse=IncreaseX`
- `Keypad4` / `F`: `responseCode=F`, `responseKey=Keypad4` or `F`, `responseLabel=VisualFlatterThanTactile`, `directionAfterResponse=DecreaseX`
- legacy `1/2` keys are disabled by default and only work when `allowLegacyNumericResponseKeysForDebug=true`.

## Manual verification steps

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase.unity`.
2. Confirm no Console compile errors.
3. Confirm AUTD values are unchanged: `NoAwait500Hz`, `NoAwaitFireAndForget`, `LatestOnlySingleSender`, `Frequency=5`, `PointsPerCycle=100`, `LMRadius=0.003`, `SampleIndex`, `SpatialUniform`, `resendStaticEveryLoop=false`, `dropFocusSendsWhenInactive=true`.
4. Confirm manager values: `participantNumber=1`, `useRandomizationMaster=true`, `allowFallbackRandomizationForDebug=false`, `allowLegacyNumericResponseKeysForDebug=false`.
5. Press Play and start P001.
6. Confirm `trackCount=36`, `currentStage=0`, and a valid `stageOrderIndex`.
7. Press `S` or `Space` to start a trial.
8. Press `Keypad7`, then Enter; confirm `C` and `IncreaseX` in the CSV/debug overlay.
9. Press `Keypad4`, then Enter; confirm `F` and `DecreaseX`.
10. Confirm stage advances from 0 to 4 as all tracks reach each stage target.
11. Press Backspace or `U` after a confirmed response; confirm the same trial can be redone and an `Undo` row is saved.
12. Press Esc during an active run; confirm stimulus stops and an `Abort` row is saved.
13. Confirm Trial/Undo/Abort rows appear in `_outputs/experiment1-staircase/*.csv`.

## Remaining uncertainty

- Unity batchmode compile passed, but Play mode interaction, actual CSV row examples, and hardware tactile output should be verified in the Editor.
- Undo restores the previous trial state and reuses the target `globalTrialIndex`; analysis should exclude the Trial row referenced by the subsequent Undo row.
- Endpoint clamp censoring only records `EndpointClampMin` / `EndpointClampMax`; it does not finish tracks.
- Practice screens, rest screens, and polished participant instructions are intentionally left for a later step.

## Send-call-rate estimate

The tactile send candidate rate is unchanged:

`Frequency * PointsPerCycle = 5 Hz * 100 = 500 focus candidates/sec`

`LatestOnlySingleSender` remains the active backend, so actual send success rate remains hardware/backend dependent.
