# Experiment1 Randomization Master Loader

## Summary

`Experiment1_OneCurveCurvature` が `Assets/StreamingAssets/Experiment1/randomization_master.csv` から participantId 対応の固定提示順を読み込み、その順番で48 trialsを提示するようにした。

CSV loggerの列、practice phase、AUTD送信方式、ReferenceCurve、UI、キー入力は変更していない。

## Changed / Added Files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1RandomizationLoader.cs`
  - `Application.streamingAssetsPath + "/Experiment1/randomization_master.csv"` を読み込むloaderを追加。
  - participantId一致rowsの抽出、trialIndex順sort、検証、`Experiment1Condition`変換を実装。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1RandomizationLoader.cs.meta`
  - 新規script用meta。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1TrialManager.cs`
  - 既存shuffle生成を使わず、master CSV loaderをtrial生成に接続。
  - 読み込み失敗時はrandom fallbackせず、Console errorを出して`Aborted`へ遷移し本実験を開始しないようにした。
  - master CSV由来の`randomSeed`を`_resolvedRandomSeed`へ反映。
  - 実験者debug panelにrandomization source / seed / loadedTrialsを追加。

## Randomization Path

```text
Application.streamingAssetsPath + "/Experiment1/randomization_master.csv"
```

Unity project上の実体:

```text
Assets/StreamingAssets/Experiment1/randomization_master.csv
```

## Row Extraction

1. CSV headerを期待列と照合。
2. `participantId` が現在のTrialManagerの`participantId`と一致するrowsだけを抽出。
3. `trialIndex` 昇順にsort。
4. 48 rowsを`Experiment1Condition`へ変換。

`trialIndex`は内部list順で保持し、CSV保存時は既存通り`_currentTrialIndex + 1`なので、master CSVの1始まりtrialIndexと一致する。

## Validation

読み込み後に以下を検証する。

- selected rows count = 48
- `trialIndex` が1〜48を1回ずつ含む
- `conditionId` が1〜48を1回ずつ含む
- `randomSeed` がparticipant内で一貫している
- `method`: `Position` / `Strength`のみ
- method counts: Position=24, Strength=24
- `startType`: `LowStart` / `HighStart`のみ
- start counts: LowStart=24, HighStart=24
- `stimulusWidthMm`: 10 / 30 / 50のみ
- W counts: 10/30/50 mm = 16 each
- `thetaMaxDeg`: 22.5 / 45.0 / 67.5 / 90.0のみ
- theta counts: each 12
- `thetaMaxRad` が `thetaMaxDeg` と一致する

## Failure Behavior

以下の場合はfallbackせず、`Debug.LogError("Randomization error: ...")`を出して本実験を開始しない。

- file missing
- invalid header
- participantId not found
- selected rows not 48
- invalid / duplicate / missing trialIndex
- invalid / duplicate / missing conditionId
- unexpected method / W / theta / startType
- invalid counts

TrialManagerは`Aborted`へ遷移し、random shuffleには戻らない。

## Existing Shuffle Disabled

`Experiment1TrialManager.GenerateTrials()` で `Experiment1ConditionTable.CreateRandomizedDefaultConditions(...)` を呼ばず、`Experiment1RandomizationLoader.TryLoadParticipant(...)` の成功結果だけを使用するようにした。

`randomSeed`はmaster CSVの値を`_resolvedRandomSeed`へ入れる。これにより本実験CSVの`randomSeed`もmaster CSV由来になる。

## Static Verification

PowerShellでmaster CSVを確認した。

```text
participants=20
totalRows=960
P001 rows=48
P001 seed=260601001
P001 trial1 condition/method/W/thetaDeg/thetaRad/start=25/Strength/10/22.5/0.3926991/LowStart
P001 trial2 condition/method/W/thetaDeg/thetaRad/start=40/Strength/30/90.0/1.570796/HighStart
```

P001について以下も確認した。

```text
conditionUnique=48
trialUnique=48
methodCounts=Strength:24;Position:24
startCounts=LowStart:24;HighStart:24
widthCounts=10:16;30:16;50:16
thetaCounts=22.5:12;45.0:12;67.5:12;90.0:12
```

CSV loggerは27列のまま維持されている。

```text
CSV header count=27
CSV last=endpointType
actualLoopRate in_header=False
actualEnqueueRate in_header=False
effectiveLmFrequencyHz in_header=False
droppedFocusSends in_header=False
failedFocusSends in_header=False
```

`git diff --check` は対象ファイルでwhitespace errorなし。

## Unity Verification Steps

1. Unityを開き、Consoleにcompile errorがないことを確認する。
2. `Experiment1_OneCurveCurvature.unity`をPlayする。
3. `participantId=P001`で開始し、Consoleに以下が出ることを確認する。

```text
Experiment1 randomization loaded: participant=P001, seed=260601001, trials=48, source=randomization_master.csv
```

4. 最低2 trialsを実施する。
5. 出力CSVで以下を確認する。
   - `trialIndex` = 1, 2
   - `randomSeed` = 260601001
   - trial 1: conditionId=25, method=Strength, W=10, theta=22.5deg / 0.3926991rad, startType=LowStart
   - trial 2: conditionId=40, method=Strength, W=30, theta=90.0deg / 1.570796rad, startType=HighStart
   - CSV列数は27列
   - AUTD診断列は復活していない
   - `endpointType`が空欄ではない

## Remaining Uncertainty

この環境ではUnity Play Modeを実行していないため、実際の2 trials実施とCSV出力確認は未実施。
Unity上でcompile error、固定順提示、P001のtrial 1/2 CSV一致、失敗時fallback禁止を確認する必要がある。
