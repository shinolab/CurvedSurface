# Experiment1 CSV Logger Format Fix

## Summary

`Experiment1_OneCurveCurvature` の trial summary CSV を、本解析用の指定ヘッダー順・列名・保存内容へ整理した。
trial flow、48 trial condition table、AUTD send、ReferenceCurve の見た目/操作、UI、キー入力は変更していない。

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1Logger.cs`
  - CSV ファイル名を `experiment1_{participantId}_{sessionId}_{yyyyMMdd_HHmmss}.csv` に変更。
  - CSV header を指定された32列だけに固定。
  - CSV row 出力を header と同じ順番に整理。
  - `trialStartTime` / `trialEndTime` を `yyyy-MM-dd HH:mm:ss.fff` 形式で出力。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1TrialManager.cs`
  - `Experiment1TrialLogEntry` に渡す値として、endpoint 判定、aborted、operation count、failed focus send 数を接続。
  - `matchedVisualCurvature` は `finalReferenceRadiusMm` に対応する `1 / R_ref` として `CurrentReferenceCurvatureVirtual` を保存。

## CSV file name

形式:

```text
experiment1_{participantId}_{sessionId}_{yyyyMMdd_HHmmss}.csv
```

例:

```text
experiment1_P001_S001_20260530_143012.csv
```

出力先フォルダは既存の `_outputs/experiment1-onecurve-curvature/` を維持。

## CSV header

```text
participantId,sessionId,trialIndex,randomSeed,conditionId,method,stimulusWidthMm,thetaMaxDeg,thetaMaxRad,startType,finalReferenceRadiusMm,finalControlU,matchedVisualCurvature,isEndpointResponse,aborted,trialStartTime,trialEndTime,derivedRadiusMm,derivedHeightMm,derivedCurvaturePerMm,initialControlU,initialReferenceRadiusMm,responseTimeSec,adjustmentCount,upCount,downCount,endpointType,actualLoopRate,actualEnqueueRate,effectiveLmFrequencyHz,droppedFocusSends,failedFocusSends
```

ヘッダーは指定順と一致することを静的チェックで確認した。

## Value sources

- `participantId`, `sessionId`, `randomSeed`, `trialIndex`: `Experiment1TrialManager`
- condition columns: `Experiment1Condition`
- `finalReferenceRadiusMm`: `Experiment1ReferenceCurveController.CurrentReferenceRadiusVirtualMm`
- `finalControlU`: `Experiment1ReferenceCurveController.ControlU`
- `matchedVisualCurvature`: `Experiment1ReferenceCurveController.CurrentReferenceCurvatureVirtual`
- `initialControlU`: `Experiment1ReferenceCurveController.InitialControlU`
- `initialReferenceRadiusMm`: `Experiment1ReferenceCurveController.InitialReferenceRadiusVirtualMm`
- `actualLoopRate`, `actualEnqueueRate`, `effectiveLmFrequencyHz`, `droppedFocusSends`: `AUTDController1C2D_Experiment1`
- `failedFocusSends`: `AUTDController1C2D_Experiment1.FaultedFocusSends`

## Operation count

- `upCount`: `NumIncreaseKeyPresses`
- `downCount`: `NumDecreaseKeyPresses`
- `adjustmentCount = upCount + downCount`

通常キーとテンキーのどちらでも、既存の `IncreaseCurvature` / `DecreaseCurvature` 経由で同じカウンタに入る。
長押し中の連続更新は、既存実装通り 1 update を 1 count として扱う。

## Endpoint judgment

判定閾値:

```csharp
const float endpointEpsilon = 0.0001f;
```

- `finalControlU <= endpointEpsilon`: `isEndpointResponse=True`, `endpointType=MinRadius`
- `finalControlU >= 1.0f - endpointEpsilon`: `isEndpointResponse=True`, `endpointType=MaxRadius`
- otherwise: `isEndpointResponse=False`, `endpointType=None`

## Aborted trial logging

既存の `AbortExperiment` 経路を維持し、`status == "aborted"` の場合に `aborted=True` を保存する。
trial 開始前に中断された場合は、既存方針に合わせて終了時刻を開始時刻として扱い、`responseTimeSec=0` になる。

## Static checks

- CSV header は32列で、指定順と一致することを PowerShell で確認。
- `trialStartTime` と `trialEndTime` は隣接。
- `upCount`, `downCount`, `droppedFocusSends`, `failedFocusSends` が指定位置にあることを確認。
- `git diff --check` は対象ファイルで whitespace error なし。

## Manual verification steps in Unity

1. Unity を開き、Console に compile error がないことを確認する。
2. `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity` を開く。
3. Play して 1 trial を開始し、曲率を上げる/下げる操作を行って Enter で確定する。
4. `_outputs/experiment1-onecurve-curvature/` に `experiment1_{participantId}_{sessionId}_{yyyyMMdd_HHmmss}.csv` が生成されることを確認する。
5. 1 trial 完了で1行追加されることを確認する。
6. CSV header が上記指定順であることを確認する。
7. `responseTimeSec`, `adjustmentCount`, `upCount`, `downCount`, `isEndpointResponse`, `endpointType`, AUTD関連列が保存されることを確認する。
8. Esc 中断時に `aborted=True` の行が保存されることを確認する。

## Remaining uncertainty

Unity Play Mode はこの作業環境では実行していない。
実際のCSV生成、1 trial 1行保存、テンキー/通常キーの operation count、endpoint 判定、aborted row は Unity 上で確認が必要。
