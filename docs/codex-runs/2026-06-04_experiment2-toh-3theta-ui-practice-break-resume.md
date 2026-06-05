# Experiment2_ToH_3Theta UI / Practice / Break / Resume

## Summary

Experiment2_ToH_3Theta 向けに、Progress participant UI の 1 行化、Practice 条件の W/theta 更新、Practice 4 instruction の簡略化、BreakInstruction の headphones 文言更新、Resume snapshot 復元時の新規 resume CSV 出力と error handling を実装した。

AUTD focus calculation、LatestOnlySingleSender、focus geometry、staircase update rule、Progress calculation formula、Break timing、Position HighStart=28 mm、Strength HighStart=56 mm、randomization CSV の意味と順序は変更していない。

## Changed files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs`
  - Progress participant UI から `About` を削除。
  - Progress font default を 72 から 60 に縮小。
  - participant ResumeConfirmation を簡略表示へ変更。
  - BreakInstruction の headphones 文言を更新。
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - 3Theta Practice 4 trial すべてを `W=10 mm`, `theta=60 deg` に変更。
  - Practice 4 instruction から回答説明を削除。
  - Resume restore 成功時に新規 resume CSV を作成し、先頭に Resume marker row を保存。
  - Resume row 後と Esc abort 時に resume snapshot を更新。
  - Resume error messages を `Resume failed: ...` 形式に統一し、Console にも出す。
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHLogger.cs`
  - 通常 logging を壊さない optional `runTag` を追加し、resume CSV 名に `_resume_` を入れられるようにした。

## Progress UI change

Participant progress は以下の形式に変更した。

```text
Progress: [#-------------------] 4%
Progress: [--------------------] 0%
```

`About` は表示しない。Progress の計算式自体は変更していない。Experimenter 側の detailed progress 表示も維持した。

## Practice parameter updates

3Theta profile の Practice 4 trial は維持し、全 trial を以下に統一した。

```text
W = 10 mm
theta = 60 deg
thetaRad = pi / 3
```

Practice 条件:

```text
Practice 1: Position, distance=20, expected=Two
Practice 2: Position, distance=0, expected=One
Practice 3: Position, distance=12, expected=ambiguous / depends on perception
Practice 4: Strength, distance=56, expected=Two
```

Legacy profile の Practice は従来値のまま。

## Practice 4 instruction change

Practice 4 の instruction 画面から以下を削除した。

```text
If it feels like one, press [1].
If it feels like two, press [2].
Press [Enter] to confirm.
```

Practice 4 stimulus active 画面では、従来通り `[1]`, `[2]`, `[Enter]` による回答操作ができる。

## BreakInstruction text change

BreakInstruction 画面は以下の文言に変更した。

```text
Short break

You may relax your hand for a moment.
You may take off the headphones during the break.

Ask the experimenter if you need a longer break.

Before resuming, please put the headphones back on.
Press [S] when you are ready to continue.
```

Break 中の挙動は変更していない。AUTD stimulus OFF、participant response disabled、Enter disabled、`S` で再開、Esc で中断。

## Resume snapshot save

Resume snapshot は従来通り以下へ保存する。

```text
_outputs/experiment2_toh_3theta/{csvBaseName}.resume.json
```

保存タイミング:

- confirmed trial 後
- Undo 後
- Break row 保存後
- Resume row 保存後
- Esc abort row 保存後、実験開始済みの場合

Snapshot には participant/session/randomSeed/profile/currentStage/globalTrialIndex/selectedTrackId/completedBreakStages/randomization identifier/selected randomization entry/approx progress/all track states を保持する。

## Resume restore flow

`enableResumeFromSnapshot=true` かつ `resumeSnapshotPath` 指定時、Registration 後に snapshot を読み込む。照合項目:

- participantId
- sessionId
- staircaseProfile
- randomizationCsvPath
- randomization identifier

成功時は `currentStage`, `globalTrialIndex`, `selectedTrackId`, `completedBreakStages`, all track states, stage selection state, trial phase を復元し、`ResumeConfirmation` state に入る。

Participant 画面:

```text
Resume detected

Please wait for the experimenter.

Press [S] to resume.
```

Experimenter 側には participant/session/current stage/global trial index/approx progress/snapshot path/previous CSV path を表示する。`S` で次の `TrialReady` へ進む。Resume 直後の Undo は unavailable のままで、新しく confirmed trial が入った後にその trial が Undo 対象になる。

## Resume CSV behavior

Resume 後は中断前 CSV に append せず、新しい runtime CSV を作成する。ファイル名には `_resume_` が入る。

例:

```text
experiment2_toh_P001_S001_resume_2026-06-04_12-30-00.csv
```

新しい CSV の最初に Resume marker row を保存する。

```text
rowType = Resume
trialPhase = Resume
response = empty
globalTrialIndex = snapshot globalTrialIndex
currentStage = snapshot currentStage
undoReason = resumedFromCsvPath=...;resumedFromSnapshotPath=...
```

Resume marker row は trial として扱わず、global trial index を進めない。

## Error handling

Resume failure 時は trial を開始せず、stimulus を出さず、Registration に留める。Error は UI registration error と Console に出す。

Error examples:

```text
Resume failed: participantId mismatch. snapshot=P001, registration=P002.
Resume failed: randomization CSV identifier mismatch.
Resume failed: snapshot file not found. path=...
Resume failed: JSON parse error. ...
```

## What was not changed

- AUTD focus calculation
- LatestOnlySingleSender implementation
- W / theta_max parameterization except Practice values
- Position / Strength method focus calculation
- left / right convex geometry
- staircase update rule
- condition generation
- randomization CSV meaning and ordering
- One / Two response keys
- Enter confirmation behavior outside Break/Resume
- HeadphoneInstruction behavior
- MainExperimentInstruction behavior
- Stage 0 and Stage 2 Break timing
- Progress calculation formula
- Position HighStart = 28 mm
- Strength HighStart = 56 mm

## Manual verification steps

1. Unity で scripts が compile することを確認する。
2. `Experiment2_ToH_3Theta` scene を開き、Progress が `Progress: [#-------------------] 4%` のように 1 行で表示され、`About` が出ないことを確認する。
3. Progress font が以前より小さく、participant 画面で折り返されないことを確認する。
4. Practice が 4 trial で、すべて `W=10 mm`, `theta=60 deg` になっていることを experimenter debug で確認する。
5. Practice 4 instruction 画面に回答説明がなく、stimulus active 画面では通常通り `[1]`, `[2]`, `[Enter]` が使えることを確認する。
6. BreakInstruction 画面に `Please keep the headphones on.` が出ず、take off / put back on 文言が出ることを確認する。
7. Stage 0 完了後と Stage 2 完了後のみ Break が出ることを確認する。
8. confirmed trial / Undo / Break 後に `.resume.json` が更新されることを確認する。
9. `enableResumeFromSnapshot=true` と valid `resumeSnapshotPath` で開始し、ResumeConfirmation が出ることを確認する。
10. Resume 後に `_resume_` 入りの新しい CSV が作られ、先頭に `rowType=Resume` が保存されることを確認する。
11. participant mismatch / randomization mismatch / missing snapshot file で Resume されず、stimulus が出ないことを確認する。

## Remaining uncertainty

Unity Editor はこの作業では起動していないため、compile、actual UI layout、runtime CSV / JSON 書き出し、Resume restore の実機挙動は Unity 上で確認が必要。

Static checks:

- Modified C# files have balanced braces and parentheses.
- Progress UI no longer contains `About`.
- BreakInstruction no longer contains `Please keep the headphones on.`
- 3Theta Practice conditions use `10.0f` and `Mathf.PI / 3.0f`.
- Randomization CSV remains 1200 rows with 600 Position rows at 28 mm and 600 Strength rows at 56 mm.
