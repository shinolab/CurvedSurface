# Experiment1 CSV Logger Quality Fix

## Summary

`Experiment1_OneCurveCurvature` のCSV loggerについて、既存32列の列名・列順は維持したまま、以下を修正した。

- `endpointType` が空欄にならないように保証
- `actualEnqueueRate` を trial 終了後のreset済み値ではなく、trial中の最後の非ゼロ値として保存
- `failedFocusSends` / `droppedFocusSends` を session累積値ではなく trial開始時からの差分として保存

UI、キー入力、trial flow、condition generation、AUTD送信方式、ReferenceCurveの挙動は変更していない。

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1Logger.cs`
  - CSV row出力時に `endpointType` を `None` / `MinRadius` / `MaxRadius` のいずれかへ正規化。
  - `isEndpointResponse` も正規化後の `endpointType` から出力するようにした。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1TrialManager.cs`
  - trial中の `actualLoopRate`, `actualEnqueueRate`, `effectiveLmFrequencyHz` の最後の非ゼロ値を保持。
  - `ConfirmResponse` / `AbortExperiment` で AUTD停止前にrateをcapture。
  - trial開始時の `DroppedFocusSends` / `FaultedFocusSends` をbaselineとして保存し、CSVにはtrial内差分を出力。

## endpointType

空欄防止のため、logger側でも最終ガードを入れた。

```csharp
if (finalControlU <= 0.0001f) endpointType = "MinRadius";
else if (finalControlU >= 1.0f - 0.0001f) endpointType = "MaxRadius";
else endpointType = "None";
```

`isEndpointResponse=False` の場合も、`endpointType` は必ず `None` として出力される。

## actualEnqueueRate

原因:

- 従来は `BuildLogEntry` 時点で `autdController.ActualEnqueueRate` を直接読んでいた。
- `ConfirmResponse` では先に `SetStimulusActive(false)` を呼ぶため、haptic loopのtiming resetにより `_actualEnqueueRate` が `0.0` に戻る可能性があった。

修正:

- `Experiment1TrialManager` が `StimulusActive` 中に `actualEnqueueRate` の最後の非ゼロ値を保持する。
- Enter / Esc 時は AUTD停止前にもう一度captureする。
- CSVの `actualEnqueueRate` には、そのtrial中の最後の非ゼロ値を保存する。

つまり、今回の `actualEnqueueRate` は「trial中の最後の非ゼロ観測値」であり、trial終了後の瞬間値や平均値ではない。

## failedFocusSends

確認した接続:

- CSVの `failedFocusSends` は `AUTDController1C2D_Experiment1.FaultedFocusSends` から来ていた。
- `FaultedFocusSends` は `Task.Run` 内の `_autd?.Send(focus)` が `catch` に入った回数で、実際のfocus send task faultを数える値。
- ただし従来CSVには session累積値をそのまま保存していたため、trialが進むほど大きく見える。

修正:

- trial開始時に `FaultedFocusSends` のbaselineを保存。
- CSVには `current FaultedFocusSends - trialStart FaultedFocusSends` を保存。

`failedFocusSends` は現時点でも実測のfaulted focus send数であり、暫定0ではない。
修正後もtrial内差分が大きい場合は、そのtrial中に `_autd.Send(focus)` 例外が多数発生している可能性が高く、CSV loggerではなくNoAwait送信実行側の追加確認が必要。

## droppedFocusSends

`droppedFocusSends` も同じく session累積値ではなく、trial開始時baselineとの差分にした。
これは stale focus / inactive drop がtrial単位で見えるようにするため。

## CSV header

列名・列順は変更していない。静的確認では32列で指定順と一致。

```text
participantId,sessionId,trialIndex,randomSeed,conditionId,method,stimulusWidthMm,thetaMaxDeg,thetaMaxRad,startType,finalReferenceRadiusMm,finalControlU,matchedVisualCurvature,isEndpointResponse,aborted,trialStartTime,trialEndTime,derivedRadiusMm,derivedHeightMm,derivedCurvaturePerMm,initialControlU,initialReferenceRadiusMm,responseTimeSec,adjustmentCount,upCount,downCount,endpointType,actualLoopRate,actualEnqueueRate,effectiveLmFrequencyHz,droppedFocusSends,failedFocusSends
```

## Static checks

- Header count: 32
- Header order: 指定順と一致
- `endpointType` 出力は `NormalizeEndpointType(...)` を通る
- `git diff --check` は対象ファイルで問題なし

## Manual verification steps

1. Unityを開き、Consoleにcompile errorがないことを確認する。
2. `Experiment1_OneCurveCurvature.unity` をPlayする。
3. 最低2 trialsを実施し、CSVを開く。
4. `endpointType` が空欄ではなく `None` / `MinRadius` / `MaxRadius` のいずれかであることを確認する。
5. NoAwait500Hz中の `actualEnqueueRate` が0.0ではなく、概ねtrial中の実測enqueue rateとして保存されることを確認する。
6. `failedFocusSends` がtrial内差分として出力されることを確認する。
7. `adjustmentCount = upCount + downCount`、`responseTimeSec`、1 trial 1 row、CSV header順が維持されていることを確認する。

## Remaining uncertainty

この環境ではUnity Play Modeを実行していないため、2 trialsの実CSV再確認は未実施。
`failedFocusSends` が修正後も大きい場合は、値はCSV接続ミスではなく `_autd.Send(focus)` のtask faultを示している可能性が高い。
その場合はUnity Console、AUTD接続状態、NoAwaitFireAndForgetの例外内容を別途確認する必要がある。
