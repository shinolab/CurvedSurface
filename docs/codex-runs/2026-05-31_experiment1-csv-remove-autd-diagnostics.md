# Experiment1 CSV Remove AUTD Diagnostics

## Summary

`Experiment1_OneCurveCurvature` の主解析用CSVから、AUTD runtime diagnostic 5列を削除した。
CSV列名・列順を27列に固定し、最後の列が `endpointType` になるようにした。

AUTD送信方式、NoAwait500Hz、trial flow、condition table、ReferenceCurve、UI、キー入力は変更していない。

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1Logger.cs`
  - CSV header から AUTD診断5列を削除。
  - CSV row から同じ5列の出力値を削除。

## CSV header

```text
participantId,sessionId,trialIndex,randomSeed,conditionId,method,stimulusWidthMm,thetaMaxDeg,thetaMaxRad,startType,finalReferenceRadiusMm,finalControlU,matchedVisualCurvature,isEndpointResponse,aborted,trialStartTime,trialEndTime,derivedRadiusMm,derivedHeightMm,derivedCurvaturePerMm,initialControlU,initialReferenceRadiusMm,responseTimeSec,adjustmentCount,upCount,downCount,endpointType
```

## Removed columns

以下の5列をCSV header / rowから削除した。

```text
actualLoopRate
actualEnqueueRate
effectiveLmFrequencyHz
droppedFocusSends
failedFocusSends
```

## Log entry fields

`Experiment1TrialLogEntry` のfield自体は削除していない。
今回はCSV出力からだけ削除した。

理由:

- debug panelや既存runtime診断との依存を壊さないため。
- 今回の受け入れ条件は「CSV header / rowからAUTD診断列が消えること」なので、最小変更を優先した。

## File name

CSVファイル名形式は維持している。

```text
experiment1_{participantId}_{sessionId}_{yyyyMMdd_HHmmss}.csv
```

## Static checks

- CSV header count: 27
- CSV last column: `endpointType`
- CSV header matches requested order: true
- Removed columns in header: none
- Removed columns in row output: none
- `git diff --check`: whitespace errorなし

## Unity verification steps

1. Unityを開き、Consoleにcompile errorがないことを確認する。
2. `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity` をPlayする。
3. 最低2 trialsを実施し、CSVを開く。
4. header + 2 rows になることを確認する。
5. CSVが27列で、最後の列が `endpointType` であることを確認する。
6. `actualLoopRate`, `actualEnqueueRate`, `effectiveLmFrequencyHz`, `droppedFocusSends`, `failedFocusSends` が存在しないことを確認する。
7. `adjustmentCount = upCount + downCount` が維持されることを確認する。
8. `endpointType` が空欄ではなく `None` / `MinRadius` / `MaxRadius` のいずれかであることを確認する。

## Remaining uncertainty

この環境ではUnity Play Modeを実行していないため、2 trialsの実CSV確認は未実施。
1 trial 1 row、実CSVの27列、`adjustmentCount = upCount + downCount`、`endpointType` 非空はUnity上で確認が必要。
