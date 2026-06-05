# Unify NoAwait500Hz Scenes

## Summary
各対象 scene の AUTD 触覚方式を、今後の標準である NoAwait500Hz にそろえた。

- `1Curve_NoAwaitCompare` は scene serialized 値と script default を NoAwait500Hz に統一した。
- `Experiment1_OneCurveCurvature` は既存 NoAwait 実装を使い、scene serialized 値と script default を NoAwait500Hz に統一した。
- `1Curve_Revised` は baseline / legacy であることが分かるように `LegacySyncBaseline` へリネームした。
- `1Curve_WTheta` は W / theta_max parameterization を維持し、focus send の時間制御だけ NoAwait500Hz に変更した。

## NoAwait500Hz definition
- `sendMode = NoAwaitFireAndForget`
- `Frequency = 5`
- `PointsPerCycle = 100`
- `requestedPointRate = 500 Hz`
- `LMRadius = 0.003`
- `thetaMode = SampleIndex`
- `pointSpacingMode = SpatialUniform`
- `resendStaticEveryLoop = false`

## Edited files
| File | Reason |
|---|---|
| `Assets/Scenes/1Curve/NoAwaitCompare/1Curve_NoAwaitCompare.unity` | Serialized `sendMode` を NoAwait、`PointsPerCycle` を 99 から 100 に変更し、Inspector 上も NoAwait500Hz に統一した。 |
| `Assets/Scenes/1Curve/NoAwaitCompare/AUTDController1C2D_NoAwaitCompare.cs` | New component default が NoAwait500Hz になるよう `preset` / `sendMode` / `PointsPerCycle` の初期値を更新した。 |
| `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity` | Serialized `preset` / `applyPresetOnStart` / `sendMode` / `Frequency` / `PointsPerCycle` を NoAwait500Hz に更新した。 |
| `Assets/Scenes/Experiment1_OneCurveCurvature/AUTDController1C2D_Experiment1.cs` | Existing NoAwait implementation の script default を NoAwait500Hz に合わせた。trial flow / condition / response logging は変更していない。 |
| `Assets/Scenes/1Curve/WTheta/1Curve_WTheta.unity` | Serialized `sendMode` を追加し、`Frequency=5` / `PointsPerCycle=100` に更新した。 |
| `Assets/Scenes/1Curve/WTheta/AUTDController1C2D_WTheta.cs` | `sendMode` を追加し、focus send を `Task.Run(() => _autd.Send(new Focus(...)))` fallback で no-await 化した。W / theta_max geometry は変更していない。 |
| `Assets/Scenes/1Curve/LegacySyncBaseline/1Curve_LegacySyncBaseline.unity` | `1Curve_Revised.unity` からリネームした baseline scene。 |
| `Assets/Scenes/1Curve/LegacySyncBaseline/AUTDController1C2D_LegacySyncBaseline.cs` | `AUTDController1C2D_Revised.cs` からリネームし、class / enum / runtime label を LegacySyncBaseline に変更した。同期 Send baseline の挙動は維持した。 |
| `Assets/Scenes/1Curve/LegacySyncBaseline/FingerController1C2D_LegacySyncBaseline.cs` | `FingerController1C2D_Revised.cs` からリネームし、controller 型参照を新 class 名に変更した。 |
| `Assets/Scenes/1Curve/LegacySyncBaseline/*.meta` and `Assets/Scenes/1Curve/LegacySyncBaseline.meta` | 旧 `.meta` を移動・リネームして GUID を維持した。 |

## Scene diagnosis table
| Scene path | Controller script | sendMode | Frequency | PointsPerCycle | requestedPointRate | LMRadius | thetaMode | pointSpacingMode | resendStaticEveryLoop | NoAwait500Hz adopted? | Notes |
|---|---|---:|---:|---:|---:|---:|---|---|---|---|---|
| `Assets/Scenes/1Curve/NoAwaitCompare/1Curve_NoAwaitCompare.unity` | `AUTDController1C2D_NoAwaitCompare.cs` | `NoAwaitFireAndForget` | 5 | 100 | 500 Hz | 0.003 | `SampleIndex` | `SpatialUniform` | false | yes | `preset=NoAwait500Hz`, `applyPresetOnStart=true`. |
| `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity` | `AUTDController1C2D_Experiment1.cs` | `NoAwaitFireAndForget` | 5 | 100 | 500 Hz | 0.003 | `SampleIndex` | `SpatialUniform` | false | yes | Experiment1 trial/condition/logger scripts were not edited. |
| `Assets/Scenes/1Curve/LegacySyncBaseline/1Curve_LegacySyncBaseline.unity` | `AUTDController1C2D_LegacySyncBaseline.cs` | sync Send baseline | 4 | 16 | 64 Hz | 0.003 | `SampleIndex` | `SpatialUniform` | false | no | Legacy baseline intentionally remains non-NoAwait. |
| `Assets/Scenes/1Curve/WTheta/1Curve_WTheta.unity` | `AUTDController1C2D_WTheta.cs` | `NoAwaitFireAndForget` | 5 | 100 | 500 Hz | 0.003 | `SampleIndex` | `SpatialUniform` | false | yes | W / theta_max geometry path unchanged. |
| `Assets/Scenes/Experiment2/Experiment2_TwoConvexSpatialResolution.unity` | `AUTDController2C2D_Experiment2.cs` | `NoAwaitFireAndForget` | 5 | 100 | 500 Hz | 0.003 | `SampleIndex` | `SpatialUniform` | false | yes | Reference scene found under `Assets/Scenes/Experiment2/`. |
| `Assets/Scenes/2Curves/NoAwaitCompare/2Curves_NoAwaitCompare.unity` | `AUTDController2C2D_NoAwaitCompare.cs` | `NoAwaitFireAndForget` | 5 | 100 | 500 Hz | 0.003 | `SampleIndex` | `SpatialUniform` | false | yes | Existing reference scene already matched NoAwait500Hz. |

## Renaming result
`Assets/Scenes/1Curve/Revised/` を `Assets/Scenes/1Curve/LegacySyncBaseline/` に変更した。旧 `Revised` folder / file は残していない。

Renamed files:
- `1Curve_Revised.unity` -> `1Curve_LegacySyncBaseline.unity`
- `AUTDController1C2D_Revised.cs` -> `AUTDController1C2D_LegacySyncBaseline.cs`
- `FingerController1C2D_Revised.cs` -> `FingerController1C2D_LegacySyncBaseline.cs`

Unity script reference は `.meta` GUID を維持して保った。
- AUTD controller GUID: `7b6c5d4e3f2149b8a7c6d5e4f3a2b1c0`
- Finger controller GUID: `6e5d4c3b2a1948f7b6c5d4e3f2a1b0c9`
- Scene GUID: `8fcb1e6b9d3c4f55a7b2c1d0e9f8a765`
- Folder GUID: `c5a3d9a1f28b44df9c6e42d13f7a90b1`

## Experiment1 changes
`AUTDController1C2D_Experiment1` には既に `sendMode`, `NoAwaitFireAndForget`, `PointsPerCycle`, `RequestedPointRate`, no-await focus send fallback が存在していた。

変更は以下に限定した。
- script default: `preset=NoAwait500Hz`, `applyPresetOnStart=true`, `sendMode=NoAwaitFireAndForget`, `Frequency=5`, `PointsPerCycle=100`
- scene serialized: 同じ NoAwait500Hz 値に更新

`r`, `R_ref`, `controlU`, trial condition, response logging, CSV schema, trial flow は変更していない。

## WTheta changes
`AUTDController1C2D_WTheta` に `SendMode1C2DWTheta` と serialized `sendMode` を追加した。

変更は以下に限定した。
- focus send: `NoAwaitFireAndForget` のとき `Task.Run(() => _autd.Send(new Focus(finalPos, option)))`
- script / scene default: `sendMode=NoAwaitFireAndForget`, `Frequency=5`, `PointsPerCycle=100`
- overlay debug text に `sendMode` と `requestedPointRate` を表示

`HalfStimulusWidth`, `thetaMax`, curvature / shape calculation, W / theta_max parameterization は変更していない。

## Send-call-rate estimate
- NoAwait500Hz scenes: active focus output 中は `5 Hz * 100 points = 500` focus send calls/s を enqueue する想定。`resendStaticEveryLoop=false` なので Static send は基本的に active/static 状態変化時のみ。
- `LegacySyncBaseline`: `4 Hz * 16 points = 64` sync focus send calls/s 相当。NoAwait500Hz ではない。

## Manual verification steps
1. Unity を開く。
2. Console に compile error がないことを確認する。
3. `Assets/Scenes/1Curve/NoAwaitCompare/1Curve_NoAwaitCompare.unity` を開き、Inspector 上で NoAwait500Hz になっていることを確認する。
4. `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity` を開き、NoAwait500Hz になっていることを確認する。
5. `Assets/Scenes/1Curve/LegacySyncBaseline/1Curve_LegacySyncBaseline.unity` を開き、baseline であることが分かる名前・設定になっていることを確認する。
6. `Assets/Scenes/1Curve/WTheta/1Curve_WTheta.unity` を開き、NoAwait500Hz になっていることを確認する。
7. 各 scene で Play し、overlay / CSV の以下を見る。

```text
sendMode = NoAwaitFireAndForget
Frequency = 5
PointsPerCycle = 100
requestedPointRate = 500
effectiveLmFrequencyHz ~= 5
thetaMode = SampleIndex
pointSpacingMode = SpatialUniform
resendStaticEveryLoop = false
```

`LegacySyncBaseline` だけは NoAwait500Hz でなくてよい。名前から baseline / legacy だと分かること、`Frequency=4`, `PointsPerCycle=16`, `requestedPointRate=64` 相当であることを確認する。

## Remaining uncertainty
- Unity Editor 上での compile / scene open / Play はこの環境から未実行。
- AUTD 実機送信とマイク計測による 5 Hz 成分確認は未実施。
- `Task.Run` fire-and-forget は要求どおり in-flight task を厳密管理していないため、実機環境で queue/backlog が見える場合は runtime overlay の `actualLoopRate`, `actualEnqueueRate`, `effectiveLmFrequencyHz` を確認する。
