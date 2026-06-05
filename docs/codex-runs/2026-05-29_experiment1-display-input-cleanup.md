# Experiment1 Display / Input Cleanup

## Summary

`Experiment1_OneCurveCurvature` の本番向け表示と入力だけを整理した。
CSV schema、trial randomization、W/theta condition table、ReferenceCurve 計算、NoAwait500Hz send logic は変更していない。

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1UIController.cs`
  - View mode toggle の default key を `Tab` から `T` に変更。
  - Trial ready / rest の被験者向け文言を `Press [S] to begin` / `Rest. Press [S] to continue` に変更。
  - Participant mode の active 中表示を `Adjust the curve with [Up] / [Down]` と `Press [Enter] to confirm` に整理。
  - Experimenter debug panel の default font size を小さくした。
  - Participant mode の aborted 表示で `Abort` という語が出ないよう `Experiment stopped` にした。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1TrialManager.cs`
  - `Keypad0` を Space と同じ trial begin / rest continue 入力として追加。
  - `Keypad8` を UpArrow と同じ曲率増加入力として追加。
  - `Keypad5` を DownArrow と同じ曲率減少入力として追加。
  - `KeypadEnter` / Return の回答確定は維持。
  - 右下 debug panel 用テキストを指定項目に絞って再構成。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`
  - `AUTDController1C2D_Experiment1.showRuntimeInfo` を `false` にして左上 OnGUI debug overlay を非表示化。
  - `Experiment1UIController.toggleViewModeKey` を `T` (`116`) に変更。
  - debug panel font size を `13` に変更。

## Input mapping

- Begin / continue: `Space`, `Keypad0`
- Increase curvature: `UpArrow`, `Keypad8`
- Decrease curvature: `DownArrow`, `Keypad5`
- Confirm response: `Return`, `KeypadEnter`
- Toggle Experimenter / Participant view: `T`
- `Tab`: no action in the edited Experiment1 input path

`Keypad2` は追加していない。

## Hidden participant debug overlay

- 左上の黒枠 debug overlay は `AUTDController1C2D_Experiment1` の `OnGUI` runtime info だったため、scene serialized value の `showRuntimeInfo` を `false` にした。
- `Experiment1UIController` の debug panel は従来通り Participant mode で inactive になる。
- Experimenter mode でも左上 OnGUI overlay は表示せず、右下 debug panel に統合する。

## Experimenter debug panel

右下 panel には以下の compact sections を表示する。

- `Participant / Session`: participantId, sessionId, trial, conditionId, state
- `Condition`: method, W, thetaMaxDeg, startType, derivedRadiusMm, derivedHeightMm, derivedCurvature
- `Reference`: controlU, R_ref, matchedVisualCurvature, startDefinitionMode
- `AUTD`: AUTDReady, StimulusActive, preset, sendMode, actualLoopRate, actualEnqueueRate, effectiveLmFrequencyHz, droppedFocusSends
- `CSV`: currentCsvPath, lastSaveStatus

## Static checks

- `KeyCode.Tab`, `toggleViewModeKey: 9`, `Press Space`, `Keypad2` が対象入力/UIファイルに残っていないことを `rg` で確認。
- `showRuntimeInfo: 0`, `toggleViewModeKey: 116`, `KeyCode.T`, `KeyCode.Keypad8`, `KeyCode.Keypad5`, `KeyCode.Keypad0` を `rg` で確認。
- `git diff --check` は対象ファイルで whitespace error なし。

## Manual verification steps in Unity

1. Unity を開き、Console に compile error がないことを確認する。
2. `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity` を開く。
3. Play して Participant mode を表示し、左上 debug overlay と右下 debug panel が出ないことを確認する。
4. Participant mode の TrialReady で `Press [S] to begin` が表示されることを確認する。
5. `Space` と `Keypad0` の両方で trial が開始できることを確認する。
6. StimulusActive 中に `UpArrow` / `Keypad8` で曲率が上がり、`DownArrow` / `Keypad5` で曲率が下がることを確認する。
7. `Return` / `KeypadEnter` の両方で回答確定できることを確認する。
8. `Tab` を押しても view mode が切り替わらないことを確認する。
9. `T` を押すと Experimenter / Participant mode が切り替わることを確認する。
10. Experimenter mode で左上 overlay が出ず、右下 debug panel に指定項目が表示されることを確認する。
11. 48 trial flow、NoAwait500Hz、W/theta condition、CSV保存が従来通り動くことを確認する。

## Remaining uncertainty

Unity Play Mode はこの作業環境では実行していないため、テンキー実機の NumLock 状態や UI panel の実画面での収まりは Unity 上で確認が必要。
NoAwait500Hz logic、condition table、CSV schema は今回触っていない。
