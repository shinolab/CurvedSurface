# Experiment1 Practice Phase / Intro

## Summary

`Experiment1_OneCurveCurvature` に、本実験前の導入部と2つのpractice trial、Headphone instructionを追加した。
Practiceは本実験trial listに混ぜず、本解析CSVにも保存しない。

CSV loggerの列、randomization master loader、AUTD送信方式、ReferenceCurveの操作式、キー入力仕様は変更していない。

## Changed Files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1Condition.cs`
  - practice / intro用のtrial stateを追加。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1TrialManager.cs`
  - ParticipantRegistration、Practice 1/2、HeadphoneInstruction、本実験開始への遷移を追加。
  - Practice用conditionを本実験 `_trials` とは別に保持。
  - Practice確定時はCSV保存せず、AUTDをOFFにして次phaseへ進む。
  - 本実験CSVはHeadphoneInstruction後にmain experimentへ入る時点で開く。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1UIController.cs`
  - intro / practice / headphone向けの表示文言を追加。

## Added States

```text
ParticipantRegistration
Practice1Ready
Practice1Active
Practice1Completed
Practice2Ready
Practice2Active
Practice2Completed
HeadphoneInstruction
MainExperimentReady
```

既存の `TrialReady`, `StimulusActive`, `Rest`, `Finished`, `Aborted` は本実験用として維持。

## Practice Conditions

Practice 1:

```text
method = Position
W = 40 mm
theta_max = pi/4
thetaMaxDeg = 45.0
startType = LowStart
initialControlU = 1.0
```

Practice 2:

```text
method = Position
W = 20 mm
theta_max = pi/2
thetaMaxDeg = 90.0
startType = HighStart
initialControlU = 0.0
```

Practiceも `Experiment1Condition` を使うため、派生幾何は本実験と同じ `Experiment1WThetaGeometry.Calculate(...)` で計算される。

## Practice Flow

```text
ParticipantRegistration
  [S] / Space / Keypad0 -> Practice1Ready

Practice1Ready
  [S] / Space / Keypad0 -> Practice1Active

Practice1Active
  Up/Down -> reference adjustment
  Enter / KeypadEnter -> Practice1Completed -> Practice2Ready

Practice2Ready
  [S] / Space / Keypad0 -> Practice2Active

Practice2Active
  Up/Down -> reference adjustment
  Enter / KeypadEnter -> Practice2Completed -> HeadphoneInstruction

HeadphoneInstruction
  [S] / Space / Keypad0 -> MainExperimentReady -> TrialReady
```

Practice active中は既存の `SetStimulusActive(true)` を使い、Practice完了時とHeadphoneInstruction中は `SetStimulusActive(false)` にしてAUTD出力をOFFにする。

## CSV Separation

Practiceでは `logger.AppendTrial(...)` を呼ばない。
`AppendTrial` は本実験の `ConfirmResponse` と、本実験開始後の `AbortExperiment` だけで呼ばれる。

本実験CSVは `StartMainExperiment()` で `logger.Open(participantId, sessionId)` してから開始する。
そのため、Practice 1 / 2 はCSVに保存されず、本実験trial 1がCSV data row 1、`trialIndex=1` になる。

## Headphone Instruction

表示:

```text
Please put on the headphones.

When ready, press [S] to start the main experiment.
```

HeadphoneInstruction中はreference curveを非表示にし、AUTDをOFFにする。

## Randomization Loader

既存のmaster CSV loaderを維持している。

```text
Assets/StreamingAssets/Experiment1/randomization_master.csv
```

静的確認:

```text
P001 rows=48
P001 seed=260601001
trial1=25,Strength,10,22.5,LowStart
trial2=40,Strength,30,90.0,HighStart
```

Practice後も本実験trial 1/2はこの順序を使う。

## CSV Header

CSVは27列のまま維持。

```text
CSV header count=27
CSV last=endpointType
actualLoopRate in_header=False
actualEnqueueRate in_header=False
effectiveLmFrequencyHz in_header=False
droppedFocusSends in_header=False
failedFocusSends in_header=False
```

## Static Checks

- `git diff --check` は対象ファイルでwhitespace errorなし。
- `logger.AppendTrial(...)` はPractice完了経路では呼ばれない。
- Practice完了時、HeadphoneInstruction突入時に `SetStimulusActive(false)` が呼ばれる。

## Unity Verification Steps

1. Unityを開き、Consoleにcompile errorがないことを確認する。
2. PlayするとParticipant Registrationが表示されることを確認する。
3. `[S]` / Space / Keypad0でPractice 1へ進む。
4. Practice 1を開始し、LowStartから参照円弧が始まり、Up/Down操作ができることを確認する。
5. EnterでPractice 2へ進み、Practice 1がCSV保存されないことを確認する。
6. Practice 2を開始し、HighStartから参照円弧が始まり、Up/Down操作ができることを確認する。
7. EnterでHeadphoneInstructionへ進み、AUTDがOFFであることを確認する。
8. `[S]` / Space / Keypad0で本実験trial 1へ進む。
9. P001で本実験trial 1/2がmaster CSVと一致することを確認する。
10. Practice 2 trials + 本実験2 trials後、CSV data rowsが2だけであることを確認する。

## Remaining Uncertainty

この環境ではUnity Play Modeを実行していないため、実画面での2分割practice layout、AUTD OFF、CSV data rows数の確認は未実施。
Unity上で、Practice 1 / 2がCSVに保存されないこと、本実験trial 1が`trialIndex=1`になること、HeadphoneInstruction中にAUTDがOFFであることを確認する必要がある。
