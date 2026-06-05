# 2026-06-01 Experiment2_ToH WTheta Haptic

## Summary

`Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity` を対象に、2凸面 W/theta の手動提示実装を完全版 Task 2 の指示に合わせて調整した。

この Phase では、staircase、stage同期、端点打ち切り、本番CSV、Practice Mode詳細、Randomization loader、旧Experiment2削除は未実装。

## 作成・変更したファイル

| File | 内容 |
| --- | --- |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHCondition.cs` | `Experiment2ToHThetaPreset` と derived geometry 表示用プロパティを追加。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHManager2C2D.cs` | `W=10 mm`, `r_f=7.5 mm`, `theta_max` 4水準、`method`, `distance=0-48 mm` の手動切替と geometry 計算を実装。 |
| `Assets/Scenes/Experiment2_ToH/AUTDController2C2D_Experiment2ToH.cs` | 2凸面 WTheta の Position/Strength focus 計算、NoAwait500Hz enqueue loop、stimulus gating、明示 AUTD open API、Focus visualizer 用値、debug値を実装。 |
| `Assets/Scenes/Experiment2_ToH/CurveController2C2D_Experiment2ToH.cs` | 既存実装を確認。`distance < W` では左右凸面を中央で分割して重複を抑える構成を保持。 |
| `Assets/Scenes/Experiment2_ToH/PlaneController2C2D_Experiment2ToH.cs` | 既存実装を確認。`distance <= W` では中央planeを出さず、左右外側planeだけを生成する構成を保持。 |
| `Assets/Scenes/Experiment2_ToH/FingerController2C2D_Experiment2ToH.cs` | WTheta base と同等の renderer center alignment を保持。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs` | experimenter debug 表示に指定項目を追加し、Space smoke test gating を保持。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs` | participant 表示文言を skeleton から stimulus 用に更新。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity` | serialized default を更新。`openAutdOnStart=false`, `allowKeyboardAutdOpen=true`, `openAutdKey=O`, `W=10 mm`, `thetaPreset=pi/8`, `distanceMax=48 mm`。 |
| `docs/codex-runs/2026-06-01_experiment2-toh-wtheta-haptic.md` | 本レポート。 |

## 実装した Geometry

`W=10 mm` なので `a=5 mm`。`r_f=7.5 mm`。

```csharp
a = W / 2
r_c = a / Mathf.Sin(thetaMax)
h = a * Mathf.Tan(thetaMax / 2)
kappa = 1 / r_c
alpha = a / (a + r_f * Mathf.Sin(thetaMax))
```

2凸面中心は距離 `d` で左右対称。

```csharp
leftCenterX = -d / 2
rightCenterX = +d / 2
curveCenterX = fingerX < 0 ? leftCenterX : rightCenterX
localFingerX = fingerX - curveCenterX
localSurfaceX = alpha * localFingerX
```

初期値と手動範囲:

| Parameter | Value |
| --- | --- |
| `W` | `10 mm` 固定 |
| `theta_max` | `pi/8`, `pi/4`, `3pi/8`, `pi/2` |
| `method` | `Position`, `Strength` |
| `distanceMm` | `0-48 mm` |

## Position / Strength Method

Position Method:

```csharp
x_p_local = localSurfaceX
x_p = curveCenterX + x_p_local
dx = localFingerX - x_p_local
y_p = r_f - sqrt(max(0, r_f * r_f - dx * dx))
amp = 1
```

Strength Method:

```csharp
x_focus = fingerX
y_focus = 0
phi = asin(clamp(localSurfaceX / r_c, -1, 1))
P = clamp01(1 - abs(phi) / thetaMax)
amp = sqrt(P)
```

## Manual Controls

| Input | Action |
| --- | --- |
| `Space` / `Keypad0` | stimulus active/inactive toggle |
| `M` | Position / Strength toggle |
| `1`, `2`, `3`, `4` | `theta_max = pi/8`, `pi/4`, `3pi/8`, `pi/2` |
| `A` / `D` | distance `-1 mm` / `+1 mm` |
| `Shift+A` / `Shift+D` | distance `-5 mm` / `+5 mm` |
| `T` | participant / experimenter view toggle |
| `O` | hardware/TwinCAT 準備後に明示的に AUTD open |
| `Esc` | stimulus off and state `Aborted` |

`distanceMm` は Inspector からも直接編集可能。

## NoAwait500Hz 設定

| Setting | Value |
| --- | --- |
| `Frequency` | `5 Hz` |
| `PointsPerCycle` | `100` |
| `requestedPointRate` | `500 points/s` |
| `LMRadius` | `0.003 m` |
| `thetaMode` | `SampleIndex` |
| `pointSpacingMode` | `SpatialUniform` |
| `sendMode` | `NoAwaitFireAndForget` |
| `resendStaticEveryLoop` | `false` |
| `showRuntimeInfo` | `false` |

ここでの `500 points/s` は C# 側 enqueue target であり、500 Hz 物理更新の保証ではない。

## Stimulus Gating

- `SetStimulusActive(false)` で `_stimulusActive=false` にし、可能なら `Static(0)` を送る。
- inactive 中は focus send を enqueue しない。
- NoAwait の古い queued focus は `sendGeneration` と `dropFocusSendsWhenInactive` で送信前に drop する。
- `Ready`, `Aborted` 相当の状態では TrialManager から `SetStimulusActive(false)` を呼ぶ。
- `openAutdOnStart=false` を維持し、通常 Play では AUTD/TwinCAT を自動 open しない。
- 実機検証時は `O` キーまたは `OpenAutd()` で明示的に AUTD open できる。

## Experimenter Debug 表示

Experimenter view の debug panel に以下を表示するようにした。

- `method`
- `W`
- `thetaMaxDeg`
- `thetaMaxRad`
- `derivedRadiusMm`
- `derivedHeightMm`
- `derivedCurvature`
- `distanceMm`
- `leftCenterX`
- `rightCenterX`
- `selectedBumpSide`
- `fingerX`
- `localFingerX`
- `localSurfaceX`
- `virtualContactX`
- `alpha`
- `phi`
- `pressureNorm`
- `amp`
- `focusX`
- `focusY`
- `focusZ`
- `stimulusActive`
- `actualLoopRate`
- `actualEnqueueRate`
- `effectiveLmFrequencyHz`

## Unity上の確認結果

- Unity 2022.3.62f2 batchmode で project compile を実行し、終了コード 0。
- `_outputs/unity-experiment2-toh-task2.log` に `error CS`, `Compilation failed`, `Scripts have compiler errors`, `NullReferenceException`, `Missing Script` は見つからなかった。
- `Experiment2_ToH.unity` YAML 上で `m_Script: {fileID: 0}` は見つからなかった。
- `Experiment2_ToH.unity` YAML 上で旧 `2Curves/WTheta` component GUID は残っていない。
- `AUTD3` child name override は 12 個保持されている。
- `-openFile Experiment2_ToH.unity` による batchmode scene open は Unity の command-line parse 中に crash handler が走ったため、scene open の自動確認としては採用していない。
- GUIでの scene open、Hierarchy Missing Script確認、Play中 NullReferenceException確認、visual破綻確認は未実施。

## 触覚実機確認

未実施。`openAutdOnStart=false` のため、通常 Play では AUTD/TwinCAT を開かない。実機検証時は `O` キーで明示 open し、debug panel の `AUTDReady`, `actualLoopRate`, `actualEnqueueRate`, `faultedFocusSends` を確認する。

## 残課題

- Unity GUIで `Experiment2_ToH.unity` を開き、Playして visual と input を確認する。
- 実機で `O` キーによる AUTD open と tactile output を確認する。
- distance `0, 8, 16, 24, 32, 40, 48 mm` で Curve/Plane/Finger visual が破綻しないことを目視確認する。
- NoAwait enqueue target が実機環境で概ね `500 points/s` になるか確認する。
- Strength Method の体感強度が期待どおりか確認する。

## 次Phaseでやるべきこと

- 8条件の track 生成。
- LowStart / HighStart。
- 1-up 1-down staircase。
- reversal stage同期。
- 端点打ち切り。
- 5分割 progress bar。
- 本番 CSV schema。
- Practice Mode 詳細。
- Randomization loader。

