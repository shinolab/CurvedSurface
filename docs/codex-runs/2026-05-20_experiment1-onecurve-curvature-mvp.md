# Experiment1 OneCurve Curvature MVP

## Purpose
Experiment 1 の 1 凸面知覚曲率評価用 MVP scene を、既存の安定版 `1Curve_NoAwaitCompare` を複製して作成した。対象は 1Curve の Experiment1 のみで、2Curves 実装は編集していない。

## Created / Edited Files
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`
  - `1Curve_NoAwaitCompare.unity` を複製し、Experiment1 用 controller / manager / trial components に差し替えた。
- `Assets/Scenes/Experiment1_OneCurveCurvature/AUTDController1C2D_Experiment1.cs`
  - NoAwaitCompare controller を複製し、Experiment1 manager 参照、trial active / paused 制御、runtime log accessors、MVP default haptic settings を追加した。
- `Assets/Scenes/Experiment1_OneCurveCurvature/FingerController1C2D_Experiment1.cs`
  - NoAwaitCompare finger controller を複製し、Experiment1 controller / manager を参照するようにした。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1Manager1C2D.cs`
  - TrialManager から method / radiusMm / heightMm を適用できる実験用 manager を追加した。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1Condition.cs`
  - method、startType、trial state、condition data を定義した。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ConditionTable.cs`
  - 14 shapes x 2 methods x 2 starts = 56 trials の default condition list と seed shuffle を追加した。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1TrialManager.cs`
  - TrialReady / StimulusActive / ResponseConfirmed / InterTrial / Rest / Finished / Aborted の flow を実装した。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceCurveController.cs`
  - 参照円弧、LogRadius 調整、calibration scale、trajectory 記録を実装した。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1UIController.cs`
  - Play mode で `Experiment1Canvas` を作成し、被験者用 text と debug overlay を表示するようにした。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1Logger.cs`
  - `_outputs/experiment1-onecurve-curvature/` への CSV logging を追加した。
- `Assets/Scenes/Experiment1_OneCurveCurvature/*.meta`
  - 新規 scene / script / folder 用 GUID を追加した。

## Existing Files Not Edited
- `Assets/Scenes/1Curve/NoAwaitCompare/*` は複製元として読んだだけで編集していない。
- `Assets/Scenes/1Curve/Manager1C2D.cs` は編集していない。
- `Assets/Scenes/2Curves/*` は編集していない。
- `Packages/`, `ProjectSettings/`, `UserSettings/` は編集していない。
- `git status` 上、`AGENTS.md` と `Assets/Scenes/1Curve/Manager1C2D.cs` には作業前からの差分が見えるが、このタスクでは触っていない。

## Implementation
- Scene creation method: `1Curve_NoAwaitCompare.unity` を複製し、複製先 scene YAML の script GUID だけを Experiment1 用に差し替えた。
- 既存 `Manager1C2D` component は legacy visual script 参照を壊さないため複製 scene 内に disabled のまま残し、新規 `Experiment1Manager1C2D` component を追加した。
- Experiment1 controller は `thetaMode = SampleIndex`, `pointSpacingMode = SpatialUniform`, `resendStaticEveryLoop = false` を維持した。
- `Static(255)` は毎点再送せず、trial active 中に必要なときだけ static を有効化し、trial 後または Esc 中断時に `Static(0)` を送る。
- Position は `FlagLM = 0`、Strength は `FlagLM = 1` として適用する。

## Trial Flow
1. Start で participantId / sessionId / randomSeed を確定し、56 trials を shuffle する。
2. TrialReady で condition と start radius を適用する。
3. Space で StimulusActive に入り、AUTD 出力と参照円弧を有効化する。
4. Up / Down で `R_ref` を log step で変更する。
5. Enter で回答を CSV に保存し、AUTD 出力を inactive にする。
6. `restEveryNTrials` ごとに Rest に入り、Space で再開する。
7. Esc で中断し、AUTD を off にして aborted row を保存する。

## UI
- 被験者用 UI は Play mode で runtime Canvas `Experiment1Canvas` と TextMeshProUGUI を生成する。
- TrialReady, Response, InterTrial, Rest, Finished, Aborted の最低限の文言を表示する。
- 参照円弧は `OnGUI` で画面中央に描画する。
- debug overlay は `showDebugOverlay` で切替可能。

## CSV Columns
CSV header は指示された列を含む:
participant / session / randomSeed / trialIndex / totalTrials / condition / method / radius / height / startType / timing / response radius and curvature / display calibration / key counts / referenceTrajectory / haptic settings / runtime rates / finger and focus positions / intensity / status / notes.

## Inspector Adjustable Values
- `Experiment1TrialManager`: participantId, sessionId, randomSeed, generateSeedOnStart, restEveryNTrials, interTrialDelaySec, showDebugOverlay
- `Experiment1ReferenceCurveController`: R min/max, LowStart/HighStart initial R, arcHalfWidth, adjustmentMode, adjustmentStepRatio, displayScalePxPerVirtualMm, calibrationBarPx, calibrationBarMeasuredMm, drawing settings
- `AUTDController1C2D_Experiment1`: sendMode, Frequency, PointsPerCycle, LMRadius, thetaMode, pointSpacingMode, resendStaticEveryLoop, fixed finger input settings
- `Experiment1Logger`: outputFolder

## Send-Call-Rate Estimate
- MVP default is `Frequency = 4` and `PointsPerCycle = 16`, so nominal focus send point rate is about `64 sends/sec` while stimulus is active and amplitude is nonzero.
- `actualLoopRate` and `effectiveLmFrequencyHz = actualLoopRate / PointsPerCycle` are exposed and written to CSV.
- Default scene sendMode is `AwaitOrSyncBaseline`; Inspector can switch to no-await mode for comparison.

## Manual Verification In Unity
1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`.
2. Confirm there are no compile errors.
3. Select `Manager` and set participantId / sessionId on `Experiment1TrialManager`.
4. Enter Play Mode and confirm debug overlay shows `trialIndex: 1 / 56`.
5. Press Space and confirm the reference arc appears and AUTD state becomes active.
6. Press Up / Down and confirm `R_ref` changes by log step.
7. Press Enter and confirm `_outputs/experiment1-onecurve-curvature/` contains a CSV row.
8. Confirm LowStart begins around 60 mm and HighStart around 6 mm.
9. Confirm Position / Strength conditions switch `FlagLM` behavior and radius / height change per condition.
10. Confirm trial 14 enters Rest and Space resumes.
11. Press Esc during a trial and confirm AUTD pauses and an aborted row is saved.
12. Toggle `showDebugOverlay` and confirm overlay visibility changes.
13. Reopen existing 1Curve / 2Curves scenes and confirm they are unchanged.

## Remaining Uncertainty
- Unity Editor compile and Play Mode were not run from Codex, so final verification must be done in Unity 2022.3.62f2.
- AUTD hardware / TwinCAT runtime behavior was not exercised here.
- The reference arc is an MVP `OnGUI` rendering path; visual polish and exact laboratory screen calibration still need Unity-side checking.
- Legacy 1Curve visual components remain in the copied scene for safety, with the original `Manager1C2D` disabled and Experiment1 manager used for haptics.

## Next Adjustments
- Confirm actual physical display calibration and update `calibrationBarMeasuredMm`.
- Decide whether the reference arc should be moved from `OnGUI` to a dedicated Canvas mesh graphic for final production.
- Run a short hardware dry run and compare logged `actualLoopRate` / `effectiveLmFrequencyHz` against expected values.
