# Experiment2_ToH_3Theta Progress / Break / Practice / Resume

## Summary

Experiment2_ToH_3Theta の操作性改善として、Position HighStart を 28 mm に更新し、3Theta のみで approximate progress、Stage 0 / Stage 2 後の BreakInstruction、4 trial Practice、resume snapshot の保存/復元 scaffold を追加した。

AUTD focus calculation、LatestOnlySingleSender、W/theta parameterization、Position/Strength focus calculation、left/right convex geometry、staircase update rule は変更していない。送信処理にも変更がないため、send-call-rate estimate は前回設定から変化なし。

## Changed files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHCondition.cs`
  - 3Theta Position HighStart を 28 mm に変更。
  - Progress partial 計算用に `TrialsSinceLastReversal` を track 状態へ追加。
  - `BreakInstruction` / `ResumeConfirmation` state を追加。
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - 3Theta 限定の approximate progress、BreakInstruction、Practice 4 trial、resume snapshot save/load、Break/Resume marker row logging を追加。
  - Legacy profile は従来 Practice 3 trial と stage progress overload を使うよう分岐。
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs`
  - 3Theta 用 approximate progress bar と Break/Resume participant text、experimenter progress summary を追加。
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHRandomizationLoader.cs`
  - resume JSON に selected randomization entry を保存できるよう `Experiment2ToHRandomizationEntry` を serializable 化。
- `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_3Theta.unity`
  - resume snapshot Inspector fields を 3Theta scene に明示。既定は OFF。
- `Assets/StreamingAssets/Experiment2_ToH_3Theta/randomization_master.csv`
  - Position rows の `highStartMm` を 28 に更新。行数と ordering は維持。

## Position HighStart update

3Theta profile の Position Method は `HighStartForMethod(Position, ThreeThetaMethodSpecific) = 28.0f` になった。Strength Method は従来通り 56 mm。

Randomization CSV は Position の LowStart / HighStart metadata rows すべてで `highStartMm=28` に更新した。LowStart の初期距離は引き続き 0 mm で、`dMaxMm=56` と `stepScheduleType=Position_4_2_1` は維持。Strength は `highStartMm=56`, `stepScheduleType=Strength_8_4_2` のまま。

## Progress calculation

3Theta では 12 tracks x 5 target reversals = 60 progress units を分母にする。

各 track:

```text
trackProgress = completedReversalCount + partialProgressWithinCurrentReversal
if reversalCount == 0: expectedTrials = 6
else: expectedTrials = 3
partialProgress = min(0.8, trialsSinceLastReversal / expectedTrials)
Finished or Censored track = 5 units
```

Participant 画面は `Progress: [##########----------] About 52%` のような近似表示だけを出す。Experimenter/debug 側には percent、completed/total units、currentStage、selected track の `trialsSinceLastReversal` と `reversalCount` を出す。

## BreakInstruction behavior

Break は 3Theta profile のみで、Stage 0 完了後と Stage 2 完了後に入る。同一 stage で重複しないよう `completedBreakStages` を snapshot と runtime state に保持する。

Break 中は AUTD stimulus OFF、participant response disabled、Enter confirmation disabled。再開は `S` のみ。Esc は従来通り中断。

表示文:

```text
Short break

You may relax your hand for a moment.
Please keep the headphones on.

Ask the experimenter if you need a longer break.

Press [S] when you are ready to continue.
```

## Practice trial updates

3Theta profile の Practice は 4 trial:

```text
1. Position, W=15, theta=pi/4, distance=20, expected=Two
2. Position, W=15, theta=pi/4, distance=0, expected=One
3. Position, W=15, theta=pi/4, distance=12, expected=ambiguous / depends on perception
4. Strength, W=15, theta=pi/4, distance=56, expected=Two
```

Practice 4 には指定文言を追加した。Practice 後は従来通り `PracticeFinished` から `HeadphoneInstruction` へ進む。本番 staircase は Practice では進めない。

## CSV rows added

Randomization CSV の行追加はなし。既存 1200 rows、100 participant-stage buckets、各 stage 12 tracks を維持した。

Runtime CSV には schema を増やさず、既存 columns で marker rows を追加する:

- Break: `rowType=Break`, `trialPhase=MainBreak`, `currentStage=completed stage`, response empty, global trial index is not incremented。
- Resume: `rowType=Resume`, `trialPhase=Resume`, `undoReason=resumedFromCsvPath=...;resumedFromSnapshotPath=...`, global trial index is not incremented。

## Resume snapshot design

3Theta では confirmed trial 後、Undo 後、Break row 後に以下へ snapshot を保存する:

```text
_outputs/experiment2_toh_3theta/{csvBaseName}.resume.json
```

保存内容:

- participantId / sessionId / randomSeed / startTrialIndex
- staircaseProfile / currentTrialState / trialPhase
- currentStage / globalTrialIndex / selectedTrackId
- completedBreakStages
- randomizationCsvPath と `length:lastWriteUtcTicks` identifier
- selected randomization entry
- all track states: currentDistance, step, direction, reversals, reversal distances, boundary warnings, finish state, threshold, trialsSinceLastReversal, trial counts
- approximate progress units

Resume は Inspector の `enableResumeFromSnapshot` と `resumeSnapshotPath` で有効化する。Registration の participant/session/randomSeed/profile と randomization CSV identifier を照合し、一致した場合は `ResumeConfirmation` を表示し、`S` で次 trial から継続する。

## What was not changed

- AUTD focus calculation
- LatestOnlySingleSender implementation
- W / theta_max parameterization
- Position / Strength method focus calculation
- left / right convex geometry
- staircase update rule
- condition generation except Position HighStart value
- randomization CSV meaning and ordering
- One / Two response keys
- Enter confirmation behavior outside Break/Resume
- HeadphoneInstruction behavior
- MainExperimentInstruction behavior
- Package versions, ProjectSettings, TwinCAT link type

## Manual verification steps

1. Unity で `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_3Theta.unity` を開く。
2. Participant ID 1 で開始し、Practice が 4 trial で表示されることを確認する。
3. Practice 1 が Position / W=15 / theta=pi/4 / distance=20、Practice 4 が Strength / W=15 / theta=pi/4 / distance=56 であることを experimenter debug で確認する。
4. 本番開始後、Position HighStart track の初回 `distanceBeforeResponseMm` と debug `highStartMm` が 28 mm、Strength HighStart が 56 mm のままであることを確認する。
5. Progress が `0/5` の粗い表示ではなく、trial ごとに少しずつ動く `About xx%` 表示であることを確認する。
6. Stage 0 完了後と Stage 2 完了後だけ BreakInstruction が表示され、Break 中に AUTD が OFF、Enter が反応せず、`S` で再開することを確認する。
7. Runtime CSV に `rowType=Break` が保存され、Break row が trial として index を進めていないことを確認する。
8. Confirmed trial 後、Undo 後、Break 後に `_outputs/experiment2_toh_3theta/*.resume.json` が更新されることを確認する。
9. Inspector で `enableResumeFromSnapshot` を ON、`resumeSnapshotPath` に snapshot path を指定し、同じ participant で Registration 後に ResumeConfirmation が出ることを確認する。
10. Resume 後、新しい runtime CSV に `rowType=Resume` と resumedFrom paths が残り、次 trial から継続できることを確認する。

## Remaining uncertainty

Unity Editor は起動していないため、runtime UI layout、JsonUtility の実機読み書き、AUTD OFF 状態、CSV marker row の実ファイル出力は Unity 上での手動確認が必要。

Static checks:

- CSV: 1200 rows, 100 participant-stage buckets, each bucket has trackOrderId/stageOrderIndex 1..12.
- CSV: Position rows 600 all `highStartMm=28`; Strength rows 600 all `highStartMm=56`.
- Brace/parenthesis count matched for modified C# files.
