# 2026-06-01 Experiment2_ToH WTheta Stimulus

## Summary

`Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity` を対象に、2凸面 W/theta の触覚提示を Experiment2_ToH 用 script へ実装した。

この Phase では、staircase、stage 同期、端点打ち切り、本番 CSV、Practice Mode 詳細は未実装。手動パラメータで `W=10 mm` の 2 凸面刺激を提示できることを目的にした。

## Edited Files

| File | Reason |
| --- | --- |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHCondition.cs` | `theta_max` preset enum と W/theta derived values (`r_c`, `h`, `kappa`) を追加した。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHManager2C2D.cs` | `W=10 mm` 固定、`theta_max=pi/8, pi/4, 3pi/8, pi/2`、`method=Position/Strength`、`distance=0-48 mm` を扱う手動 control と W/theta geometry 計算を追加した。 |
| `Assets/Scenes/Experiment2_ToH/AUTDController2C2D_Experiment2ToH.cs` | `2Curves/WTheta` の Focus 送信 loop を ToH 用に移植し、`SetStimulusActive(bool)` gate で ON/OFF する実送信を追加した。NoAwait fire-and-forget、SampleIndex、SpatialUniform、Focus visualizer 更新も保持した。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs` | 手動 WTheta mode の debug 表示を更新し、現在の manager 条件を毎 frame UI に反映するようにした。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs` | participant 表示文言を skeleton から stimulus 用に更新した。 |
| `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity` | serialized default を更新した。`openAutdOnStart=true`, `dropFocusSendsWhenInactive=true`, `W=10 mm`, `thetaPreset=pi/8`, `distance=48 mm`, `distanceMax=48 mm`。 |
| `docs/codex-runs/2026-06-01_experiment2-toh-wtheta-stimulus.md` | 本作業レポート。 |

## Implemented Behavior

- `Space` / `Keypad0`: stimulus gate ON/OFF.
- `M`: `Position` / `Strength` 切替。
- `1`, `2`, `3`, `4`: `theta_max = pi/8`, `pi/4`, `3pi/8`, `pi/2`。
- `A` / `D`: distance を `-1 mm` / `+1 mm`。
- `Shift+A` / `Shift+D`: distance を `-5 mm` / `+5 mm`。
- `T`: participant / experimenter view 切替。
- `Esc`: stimulus OFF, state `Aborted`。

W/theta geometry は以下で計算する。

```csharp
a = W / 2
r_c = a / Mathf.Sin(thetaMax)
h = a * Mathf.Tan(thetaMax / 2)
kappa = 1 / r_c
```

## Static Verification

- `Experiment2_ToH.unity` 内に `m_Script: {fileID: 0}` は見つからなかった。
- 新 scene 内に差し替え前の `2Curves/WTheta` component GUID は残っていない。
- `AUTD3` child name override は 12 個保持されている。
- `AUTDController2C2D_Experiment2ToH` に `SetStimulusActive(bool active)`、`HapticLoop`、`Focus` 送信、`Static(0/255)` 送信が存在する。
- `Controller<AUTD3Sharp.Link.TwinCAT>` と `new AUTD3Sharp.Link.TwinCAT()` を保持している。
- `dotnet --list-sdks` は空で、`csc` も見つからなかったため、外部 C# compile check は未実施。

## Manual Verification Steps In Unity

1. Unity で `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity` を開く。
2. Console を clear して Play する。
3. AUTD/TwinCAT が接続されている場合、`AUTDReady=True` になることを experimenter debug panel で確認する。
4. `T` で experimenter view に切り替える。
5. `Space` または `Keypad0` で stimulus を ON にし、`StimulusActive=True` と `FocusOutputActive=True` になることを確認する。
6. mouse X 位置を変え、Focus visualizer が左右どちらかの凸面に沿って更新されることを確認する。
7. `M` で `Position` / `Strength` を切り替え、Position では焦点位置移動、Strength では `amp` が角度に応じて変化することを確認する。
8. `1` / `2` / `3` / `4` で `thetaMaxDeg` が `22.5`, `45`, `67.5`, `90` に切り替わり、`r_c`, `h`, `kappa` が更新されることを確認する。
9. `A` / `D` と `Shift+A` / `Shift+D` で `distanceMm` が `0-48 mm` に clamp されることを確認する。
10. `Space` で stimulus OFF、または `Esc` で停止し、Static が OFF になることを確認する。

## Send-Call-Rate Estimate

初期設定は `Frequency=5 Hz`, `PointsPerCycle=100` なので、要求 focus point rate は `5 * 100 = 500 sends/s`。

`sendMode=NoAwaitFireAndForget`, `thetaMode=SampleIndex`, `pointSpacingMode=SpatialUniform`, `resendStaticEveryLoop=false`。stimulus gate OFF または指位置が提示範囲外のとき focus send は `0 sends/s`。gate ON かつ提示範囲内では、理想値として約 `500 focus sends/s`、effective LM frequency は `actualLoopRate / 100` で約 `5 Hz` を目標にする。

`Static(255)` は通常、刺激開始後に一度だけ送信し、`Static(0)` は OFF/範囲外/終了時に送信する。`resendStaticEveryLoop=false` のため、毎 loop の static 再送はしない。

## Remaining Uncertainty

- Unity Editor での import/compile/play verification は未実施。
- AUTD/TwinCAT 実機接続での `AUTDReady`, actual enqueue rate, tactile output は未検証。
- NoAwait の実測 500 Hz 達成可否は環境依存なので、Unity 上の debug panel で `actualLoopRate`, `actualEnqueueRate`, `queuedFocusSends`, `faultedFocusSends` を確認する必要がある。
- `openAutdOnStart=true` にしたが、接続失敗時は warning として扱い、scene が落ちないようにしている。
- staircase、stage 同期、端点打ち切り、本番 CSV、Practice Mode 詳細は後続 Phase で実装が必要。

