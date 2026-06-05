# WTheta NoAwait Lock Removal and Backlog Diagnostics

## Summary
`AUTDController1C2D_WTheta.cs` の `NoAwaitFireAndForget` focus send から `_autdSendLock` を外し、`1Curve_NoAwaitCompare` と同じ fire-and-forget 送信思想にそろえた。

あわせて WTheta overlay / debug text に、500 Hz enqueue と task backlog を見るための診断値を追加した。

## Problem hypothesis
WTheta の `NoAwaitFireAndForget` に lock があり、500 Hz enqueue 時に送信 task が直列化され、古い focus が lock 待ちで溜まって遅れて出ていた可能性がある。

その場合、体感上の焦点ずれや本来ないはずのノイズは、W / theta_max geometry ではなく stale focus / backlog に由来する可能性がある。

## Edited files
| File | Reason |
|---|---|
| `Assets/Scenes/1Curve/WTheta/AUTDController1C2D_WTheta.cs` | NoAwait focus send から `_autdSendLock` を外し、backlog 診断カウンタと overlay 表示を追加した。 |
| `docs/codex-runs/2026-05-28_wtheta-noawait-lock-removal-and-backlog-diagnostics.md` | この作業の report。 |

`Assets/Scenes/1Curve/WTheta/1Curve_WTheta.unity` は確認のみ。serialized 値は `sendMode=1`, `Frequency=5`, `PointsPerCycle=100`, `LMRadius=0.003`, `thetaMode=1`, `pointSpacingMode=1`, `resendStaticEveryLoop=0` のまま変更していない。

## Send implementation change
Before:

```text
Task.Run -> lock(_autdSendLock) -> _autd.Send(focus)
```

After:

```text
Task.Run -> _autd.Send(focus)
```

`NoAwaitFireAndForget` の focus send は `1Curve_NoAwaitCompare` と同じく、送信完了を待たず、かつ focus send ごとの lock で直列化しない実装にした。

`AwaitOrSyncBaseline` 側の sync focus send と Static send / shutdown 側の既存 lock は維持した。

## Added diagnostics
| Diagnostic | Meaning | Overlay |
|---|---|---|
| `actualEnqueueRate` | C# 側で focus send を投入した rate。NoAwait 時は task enqueue rate の目安。 | yes |
| `inFlightCount` | enqueue 済みで completion / fault / finally がまだ返っていない task 数。 | yes |
| `maxObservedInFlight` | 実行中に観測した `inFlightCount` の最大値。 | yes |
| `enqueuedCount` | `NoAwaitFireAndForget` で投げた focus task 総数。 | yes |
| `completedCount` | `Task.Run` 内の `_autd.Send(focus)` が正常終了した総数。 | yes |
| `faultedCount` | `Task.Run` 内で例外が発生した総数。 | yes |
| `latestEnqueuedSeq` | 最後に投げた task の sequence number。 | yes |
| `latestCompletedSeq` | 最後に正常終了した task の sequence number。 | yes |
| `lastEnqueueElapsedSec` | haptic loop 開始から最後の enqueue までの経過秒。 | yes |
| `lastCompleteElapsedSec` | haptic loop 開始から最後の正常完了までの経過秒。 | yes |
| `approxBacklogAgeMs` | latest enqueue と latest complete の時刻差の目安。 | yes |
| `fingerX` | 入力指位置。 | yes |
| `surfaceX` | `alpha * fingerX` による曲面上 focus X。 | yes |
| `fingerMinusSurfaceX` | 幾何上の指位置と曲面上 focus X の差。 | yes |
| `centerPos` | LM offset 前の焦点中心位置。 | yes |
| `finalPos` | LM offset 後の実送信焦点位置。 | yes |
| `W`, `thetaMaxDeg`, `computedRadius`, `computedHeight`, `alpha` | WTheta geometry の現在値。 | yes |

WTheta には既存 CSV logger がなかったため、今回は CSV 新規作成はしていない。overlay / debug text に最低限の診断値を追加した。

## Geometry unchanged
以下は変更していない。

- W / theta_max parameterization
- `stimulusWidthM` / `HalfStimulusWidth`
- `thetaMaxDeg`
- `fingerRadiusM`
- `surfaceX = alpha * fingerX`
- `focusY` 計算
- position / strength の幾何計算
- `centerPos` / `finalPos` の計算式
- 上下矢印・左右矢印による曲面サイズ / 曲率変更ロジック
- Static 毎点再送の方針
- `Frequency = 5`
- `PointsPerCycle = 100`
- `LMRadius = 0.003`
- `thetaMode = SampleIndex`
- `pointSpacingMode = SpatialUniform`
- `resendStaticEveryLoop = false`

## Send-call-rate estimate
NoAwait500Hz の active focus output 中は、`5 Hz * 100 points = 500` focus task/s を enqueue する想定。

overlay の `actualEnqueueRate` が約 500 Hz に近く、`inFlightCount` が増え続けず、`faultedCount` が増えなければ、lock による backlog は主因でない可能性が高くなる。

## Manual verification steps
1. Unity を開く。
2. Console に compile error がないことを確認する。
3. `Assets/Scenes/1Curve/WTheta/1Curve_WTheta.unity` を開く。
4. Inspector / overlay で以下を確認する。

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

5. Play して、以下を見る。

```text
actualEnqueueRate ~= 500
inFlightCount が増え続けないか
maxObservedInFlight が極端に大きくないか
faultedCount が増えないか
fingerX と surfaceX の差が想定範囲か
fingerMinusSurfaceX が体感上のずれ説明に足りるか
finalPos が想定位置か
```

6. 実際に触って、以下を確認する。

```text
焦点位置の異常な遅れ / ずれが減ったか
本来ないはずのノイズが減ったか
NoAwaitCompare に近い触感になったか
```

## Remaining uncertainty
- Unity Editor 上での compile / scene open / Play はこの環境から未実行。
- `dotnet build Assembly-CSharp.csproj --no-restore` は .NET SDK 不在のため実行不可。
- AUTD 実機送信、触感、音圧 / マイクでの 5 Hz 成分は未確認。
- lock 除去後も改善しない場合は、次に WTheta geometry、active 判定、指位置入力、表示座標と AUTD 座標の対応を疑う必要がある。
