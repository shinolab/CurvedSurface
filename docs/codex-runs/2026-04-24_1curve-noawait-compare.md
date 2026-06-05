# 1Curve NoAwait Compare

## Summary
`1Curve_Revised` をベースに、await あり相当 / await なし相当の比較用 scene を追加した。既存の `Revised` scene / script は変更せず、複製ベースで `NoAwaitCompare` を新設した。

## Base implementation
ベースにしたファイル:
- `Assets/Scenes/1Curve/Revised/1Curve_Revised.unity`
- `Assets/Scenes/1Curve/Revised/AUTDController1C2D_Revised.cs`
- `Assets/Scenes/1Curve/Revised/FingerController1C2D_Revised.cs`

## Important inherited behavior
- `Static(255)` の毎点再送はしない
- `thetaMode` の default は `SampleIndex`
- `pointSpacingMode` の default は `SpatialUniform`
- background task の `HapticLoop` で駆動する
- finger X -> centerPos -> finalPos の幾何と Focus 強度計算は `Revised` を踏襲する

## Edited files
- `Assets/Scenes/1Curve/NoAwaitCompare/1Curve_NoAwaitCompare.unity`
  - `1Curve_Revised.unity` の実ファイル複製。script 参照と serialized default を比較実験向けに差し替えた。
- `Assets/Scenes/1Curve/NoAwaitCompare/1Curve_NoAwaitCompare.unity.meta`
  - 新規 scene 用 meta。
- `Assets/Scenes/1Curve/NoAwaitCompare/AUTDController1C2D_NoAwaitCompare.cs`
  - await-like baseline / no-await compare 用 controller を追加した。
- `Assets/Scenes/1Curve/NoAwaitCompare/AUTDController1C2D_NoAwaitCompare.cs.meta`
  - 新規 controller 用 meta。
- `Assets/Scenes/1Curve/NoAwaitCompare/FingerController1C2D_NoAwaitCompare.cs`
  - revised finger controller の複製。新 controller 型へ参照先を切り替えた。
- `Assets/Scenes/1Curve/NoAwaitCompare/FingerController1C2D_NoAwaitCompare.cs.meta`
  - 新規 finger controller 用 meta。
- `Assets/Scenes/1Curve/NoAwaitCompare.meta`
  - 新規 folder 用 meta。

## Send modes
- `AwaitOrSyncBaseline`
  - `1Curve_Revised` に近い基準モード。`_autd.Send(new Focus(...))` を同期で呼ぶ。
- `NoAwaitFireAndForget`
  - `await` せずに送信要求を投げる比較モード。

AUTD3Sharp v29 package 実体は `Library/PackageCache/com.shinolab.autd3@.../Scripts/Controller/Controller.cs` と `Sender.cs` を確認した。今回確認した範囲では `SendAsync` は見つからず、公開されている送信 API は同期 `Send(...)` のみだった。そのため `NoAwaitFireAndForget` は `Task.Run(() => _autd.Send(new Focus(...)))` の fallback 実装にしている。

## Presets
- `AwaitLike90Hz`
  - `Frequency=5`
  - `PointsPerCycle=18`
  - `requestedPointRate=90Hz`
  - `LMRadius=0.003`
  - `SendMode=AwaitOrSyncBaseline`
- `NoAwait500Hz`
  - `Frequency=5`
  - `PointsPerCycle=100`
  - `requestedPointRate=500Hz`
  - `LMRadius=0.003`
  - `SendMode=NoAwaitFireAndForget`
- `Manual`
  - inspector から `Frequency`, `PointsPerCycle`, `LMRadius`, `SendMode`, `thetaMode`, `pointSpacingMode`, `resendStaticEveryLoop`, `useFixedFingerX`, `fixedFingerX` を変更可能

共通 default:
- `thetaMode=SampleIndex`
- `pointSpacingMode=SpatialUniform`
- `resendStaticEveryLoop=false`

## Runtime metrics
画面表示と CSV に以下を出す:
- `Preset`
- `SendMode`
- `Frequency`
- `PointsPerCycle`
- `LMRadius`
- `requestedPointRate`
- `actualLoopRate`
- `actualEnqueueRate`
- `effectiveLmFrequencyHz`
- `thetaMode`
- `pointSpacingMode`
- `resendStaticEveryLoop`
- `useFixedFingerX`
- `fixedFingerX`
- `currentFingerX`
- `centerPos`
- `finalPos`
- `amp`

定義:
- `requestedPointRate = Frequency * PointsPerCycle`
- `actualLoopRate = HapticLoop` が実際に回った rate
- `actualEnqueueRate = C# 側で Focus 送信要求を投げた rate`
- `effectiveLmFrequencyHz = actualLoopRate / PointsPerCycle`

今回の既定条件では `resendStaticEveryLoop=false` なので、active 領域の send-call-rate 見積もりはおおむね `requestedPointRate` と一致する。
- `AwaitLike90Hz`: 約 `90 send/s`
- `NoAwait500Hz`: 約 `500 send/s`

## Manual verification steps
1. `Assets/Scenes/1Curve/NoAwaitCompare/1Curve_NoAwaitCompare.unity` を開く。
2. `AUTDController1C2D_NoAwaitCompare` が scene に差し替わっていることを確認する。
3. `Preset=AwaitLike90Hz`, `SendMode=AwaitOrSyncBaseline` のまま Play し、overlay で `requestedPointRate=90Hz`、`actualLoopRate`、`effectiveLmFrequencyHz` を確認する。
4. 触覚と focus visualizer を見て、粗さや線感を確認する。
5. `Preset=NoAwait500Hz`, `SendMode=NoAwaitFireAndForget` に切り替えて Play し、`requestedPointRate=500Hz`、`actualLoopRate`、`actualEnqueueRate`、`effectiveLmFrequencyHz` を比較する。
6. `Manual` にして `Frequency / PointsPerCycle / LMRadius` を変え、触覚と rate を追加比較する。
7. Play 停止後、`_outputs/1curve-noawait-compare/` に CSV が出ることを確認する。

## Microphone verification idea
1. `AwaitLike90Hz` と `NoAwait500Hz` を同じ `Frequency=5Hz` で順に再生する。
2. マイクで音圧波形を取り、少なくとも `5Hz` 付近の周期成分が見えるか比較する。
3. 触覚側では、`AwaitLike90Hz` に対して `NoAwait500Hz` の方が滑らかか、線感が増すか、粗さが減るかを確認する。
4. 音圧波形と触感が両方改善するかを比較メモに残す。

## Interpretation notes
`NoAwaitFireAndForget` の `actualEnqueueRate` は C# 側で送信要求を投げた rate であり、AUTD 実機で全点が完全に反映された rate を直接証明するものではない。ただし、今回の目的は、触覚として十分機能するか、またマイクで LM 周波数が維持されているかを確認する比較実験である。

## Remaining uncertainty
- この環境では Unity 上の compile / Play / 実機送信までは未確認。
- `NoAwaitFireAndForget` は native `SendAsync` ではなく `Task.Run` fallback なので、スレッドスケジューリングの影響は残る。
- `actualEnqueueRate` は enqueue rate であり、TwinCAT 側や AUTD 実機での最終反映完了率を直接表すものではない。
