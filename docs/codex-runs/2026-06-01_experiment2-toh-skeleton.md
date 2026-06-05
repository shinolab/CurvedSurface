# 2026-06-01 Experiment2_ToH Skeleton

## Summary

Phase 0 investigation (`docs/codex-runs/2026-06-01_experiment2-investigation.md`) に基づき、`2Curves/WTheta` scene をベースにした新しい ToH 向け Experiment2 の骨格を作成した。

この Phase では、staircase、stage 同期、端点打ち切り、CSV 本実装、Practice Mode 詳細は未実装。目的は、新 scene が安全に開けて、Play 時に trial 骨格と UI 骨格が動く状態を作ること。

## Edited Files

| File | Reason |
| --- | --- |
| `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity` | `Assets/Scenes/2Curves/WTheta/2Curves_WTheta.unity` を複製し、Manager/AUTD/Curve/Plane/Finger の component を新 Experiment2_ToH 用 script に差し替えた。12 個の AUTD3 child、TwinCAT link を使う AUTD 構成、Focus visualizer、CameraVirtual、CameraReal、基本 GameObject 構成は保持した。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity.meta` | 新 scene 用 meta。 |
| `Assets/Scenes/Experiment2_ToH.meta` | 新規 scene フォルダ用 meta。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHCondition.cs` | ToH Experiment2 用の最小 condition/trial state 型を追加した。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHCondition.cs.meta` | 新 script 用 meta。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHManager2C2D.cs` | W/theta geometry の最小 manager を追加した。default は `W=10 mm`, `theta_max=pi/8`, `Distance=48 mm`, `method=Position`。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHManager2C2D.cs.meta` | 新 script 用 meta。 |
| `Assets/Scenes/Experiment2_ToH/AUTDController2C2D_Experiment2ToH.cs` | ToH skeleton 用 AUTD controller を追加した。`Frequency=5 Hz`, `PointsPerCycle=100`, `LMRadius=0.003 m`, `thetaMode=SampleIndex`, `pointSpacingMode=SpatialUniform`, `sendMode=NoAwaitFireAndForget`, `resendStaticEveryLoop=false`, `showRuntimeInfo=false` を default にし、将来の trial gating 用 `SetStimulusActive(bool active)` を追加した。 |
| `Assets/Scenes/Experiment2_ToH/AUTDController2C2D_Experiment2ToH.cs.meta` | 新 script 用 meta。 |
| `Assets/Scenes/Experiment2_ToH/CurveController2C2D_Experiment2ToH.cs` | 新 manager を参照する 2 凸面 mesh controller の骨格を追加した。 |
| `Assets/Scenes/Experiment2_ToH/CurveController2C2D_Experiment2ToH.cs.meta` | 新 script 用 meta。 |
| `Assets/Scenes/Experiment2_ToH/PlaneController2C2D_Experiment2ToH.cs` | 新 manager を参照する plane mesh controller の骨格を追加した。 |
| `Assets/Scenes/Experiment2_ToH/PlaneController2C2D_Experiment2ToH.cs.meta` | 新 script 用 meta。 |
| `Assets/Scenes/Experiment2_ToH/FingerController2C2D_Experiment2ToH.cs` | 新 AUTD controller/current geometry を参照する finger visual controller の骨格を追加した。 |
| `Assets/Scenes/Experiment2_ToH/FingerController2C2D_Experiment2ToH.cs.meta` | 新 script 用 meta。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs` | participantId/sessionId/randomSeed/startTrialIndex の保持、Space による smoke-test stimulus toggle、Esc stop の最小 trial flow を追加した。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs.meta` | 新 script 用 meta。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs` | 被験者用/実験者用 view mode の runtime UI 骨格を追加した。`T` キーで view mode を切り替える。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs.meta` | 新 script 用 meta。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHLogger.cs` | CSV 本実装前の logger stub を追加した。現 Phase では出力 path の準備のみで、CSV file は作成しない。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHLogger.cs.meta` | 新 script 用 meta。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHSceneLayoutController.cs` | CameraVirtual/CameraReal と legacy Canvas を制御する scene layout 骨格を追加した。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHSceneLayoutController.cs.meta` | 新 script 用 meta。 |
| `docs/codex-runs/2026-06-01_experiment2-toh-skeleton.md` | 本作業レポート。 |

## Scene Defaults

`Experiment2_ToH.unity` の serialized default として以下を設定した。

| Item | Value |
| --- | --- |
| `method` | `Position` |
| `stimulusWidthMm` | `10` |
| `thetaMaxRad` | `0.3926991` (`pi/8`) |
| `curveDistanceMm` | `48` |
| `Frequency` | `5` |
| `PointsPerCycle` | `100` |
| `LMRadius` | `0.003` |
| `thetaMode` | `SampleIndex` |
| `pointSpacingMode` | `SpatialUniform` |
| `sendMode` | `NoAwaitFireAndForget` |
| `resendStaticEveryLoop` | `false` |
| `showRuntimeInfo` | `false` |
| `openAutdOnStart` | `false` |

`openAutdOnStart=false` は skeleton safety のため。Play 直後に hardware/TwinCAT open を試みず、scene/UI/geometry の smoke test を優先する。

## Static Verification

- `Experiment2_ToH.unity` 内に `m_Script: {fileID: 0}` は見つからなかった。
- 新 scene 内に差し替え前の WTheta component script GUID は残っていないことを確認した。
- `Manager` には以下の component を設定済み。
  - `Experiment2ToHManager2C2D`
  - `Experiment2ToHTrialManager`
  - `Experiment2ToHUIController`
  - `Experiment2ToHLogger`
  - `Experiment2ToHSceneLayoutController`
- `AUTD3Controller` は `AUTDController2C2D_Experiment2ToH` に差し替え済み。
- `CurveController`, `PlaneController`, `FingerController` はそれぞれ新 Experiment2_ToH 用 script に差し替え済み。
- `value: AUTD3...` の scene name override は 12 個残っていることを確認した。
- `AUTDController2C2D_Experiment2ToH` に `SetStimulusActive(bool active)` が存在することを確認した。
- `AUTDController2C2D_Experiment2ToH` は `Controller<AUTD3Sharp.Link.TwinCAT>` と `new AUTD3Sharp.Link.TwinCAT()` を保持している。

## Manual Verification Steps In Unity

1. Unity で `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity` を開く。
2. Console を clear して Play する。
3. Play 直後に compile/runtime error が出ないことを確認する。
4. 初期表示が participant view で白背景と instruction text になることを確認する。
5. `T` キーで experimenter view に切り替わり、左側に virtual/real camera preview、右側に status/debug panel が出ることを確認する。
6. `Space` または `Keypad0` で `StimulusActive` が toggle され、Focus visualizer が current focus 位置に追従することを確認する。
7. `Esc` で stimulus が off になり、state が `Aborted` になることを確認する。
8. `AUTD3Controller` の `openAutdOnStart` は初期値 `false` のまま確認する。hardware/TwinCAT 送信検証は後続 Phase で明示的に行う。

## Send-Call-Rate Estimate

この Phase の skeleton では、`openAutdOnStart=false` かつ STM 本送信は未実装なので、Play 直後の AUTD send-call-rate は実質 `0 Hz`。

設定値ベースの要求点列 rate は `Frequency * PointsPerCycle = 5 * 100 = 500 points/s`。後続 Phase で NoAwait STM 送信を実装する場合、この 500 Hz 相当を目標に enqueue/send rate を再確認する必要がある。

## Remaining Uncertainty

- Unity Editor はこの作業では起動していないため、実際の import/compile/play verification は未実施。
- `dotnet build` による C# compile check は、この環境に .NET SDK が無いため実行できなかった。
- `openAutdOnStart=false` のため、TwinCAT hardware open と実送信は未検証。
- CSV logger は stub のみ。trial row schema、file creation、flush policy は後続 Phase で設計・実装が必要。
- staircase、stage 同期、端点打ち切り、Practice Mode 詳細は未実装。
- runtime UI は骨格であり、Experiment1 と同等の登録画面/Practice flow/本番 trial flow は後続 Phase で作る必要がある。

