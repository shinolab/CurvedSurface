# Strength vs Mixed Fix for NoAwaitCompare

## Summary
`2Curves_NoAwaitCompare` と `1Curve_NoAwaitCompare` の Strength Method が Mixed Method と同じ `centerPos` を使っていた不具合を修正した。今回の修正は NoAwaitCompare variant だけに限定し、production root の `1Curve` 本体や scene default、AUTD v29 / TwinCAT / LM / send mode は変更していない。

## Files edited
- `Assets/Scenes/2Curves/NoAwaitCompare/AUTDController2C2D_NoAwaitCompare.cs`
- `Assets/Scenes/1Curve/NoAwaitCompare/AUTDController1C2D_NoAwaitCompare.cs`
- `docs/codex-runs/2026-05-15_strength-vs-mixed-fix.md`

## Files intentionally not edited
- `Assets/Scenes/2Curves/NoAwaitCompare/2Curves_NoAwaitCompare.unity`
- `Assets/Scenes/1Curve/NoAwaitCompare/1Curve_NoAwaitCompare.unity`
- `Assets/Scenes/1Curve/AUTDController1C2D.cs`
- `Assets/Scenes/1Curve/Manager1C2D.cs`
- `Assets/Scenes/1Curve/1Curve.unity`
- `Packages/`
- `ProjectSettings/`
- `docs/codex-runs/_references/ref-2curves2d/*`

## Exact bug explanation
修正前の NoAwaitCompare controller は、active region でまず Position Method の focus position を計算し、

- `focusX = delay * ...`
- `focusY = ...`
- `centerPos = new Vector3(focusX, focusY, 0) + planeYZ`

を作ったあと、Strength / Mixed では `amp` だけを `CalculateStrength(...)` で変えていた。

そのため:
- Strength Convex と Pos+Str Convex が同じ `centerPos` と同じ `amp`
- Strength Concave と Pos+Str Concave が同じ `centerPos` と同じ `amp`

になっていて、Strength が実質 Mixed と同じ挙動になっていた。

## Correct method definitions
- Position Method
  - `centerPos` は曲面幾何に従って動く
  - `amp = 1.0`
- Strength Method
  - `centerPos` は fingerpad center に固定する
  - active 時の focus center は `new Vector3(fX, 0.0f, 0.0f) + planeYZ`
  - `amp` は supposed curved-surface position から求める
- Mixed Method
  - `centerPos` は曲面幾何に従って動く
  - `amp` も supposed curved-surface position から求める

## What changed in 2Curves
`AUTDController2C2D_NoAwaitCompare.cs` で、active region 内の候補位置を明示的に 2 つに分けた。

- Position / Mixed 用:
  - `localPositionFocusX = delay * localFingerX`
  - `positionFocusX = curveCenterX + localPositionFocusX`
  - `positionFocusY = ...`
  - `positionCenterPos = new Vector3(positionFocusX, positionFocusY, 0.0f) + planeYZ`
- Strength 用:
  - `strengthCenterPos = new Vector3(fX, 0.0f, 0.0f) + planeYZ`

そのうえで mode ごとに:
- mode `0`, `3`: `centerPos = positionCenterPos`, `amp = 1.0`
- mode `1`, `4`: `centerPos = strengthCenterPos`, `amp = strengthVal`
- mode `2`, `5`: `centerPos = positionCenterPos`, `amp = strengthVal`

へ切り替えるようにした。

Strength 計算は `CalculateStrengthForCurve(bool isConvex, float localSurfaceFocusX, float curveRadius, float halfCurveLength)` に整理し、left/right curve 対称性を保つため global `focusX` ではなく `localPositionFocusX` を渡すようにした。

デバッグしやすいように、overlay / CSV に以下を追加した:
- `usesPositionComponent`
- `usesStrengthComponent`
- `localPositionFocusX`
- `positionCenterPos`
- `strengthCenterPos`

## What changed in 1Curve_NoAwaitCompare
`AUTDController1C2D_NoAwaitCompare.cs` にも同じ概念修正を適用した。

- Strength-only mode は active 時に `centerPos = new Vector3(fX, 0.0f, 0.0f) + planeYZ`
- Mixed mode は active 時に `centerPos = positionCenterPos`
- Strength と Mixed は同じ `amp` を共有するが、`centerPos` は共有しない

1Curve の strength 計算も `CalculateStrengthForCurve(...)` に整理し、`localSurfaceFocusX = delay * fX` を使う形にした。

## LM/send invariants preserved
- AUTD initialization は既存の AUTD v29 / TwinCAT のまま
- `NoAwaitFireAndForget` は引き続き `Task.Run(() => _autd?.Send(focus))`
- `SendAsync` は導入していない
- `Focus(finalPos, option)` と `FocusOption.Intensity = new EmitIntensity(intensityByte)` のまま
- `Static(255)` lifecycle は未変更
- `Static(255)` の毎点再送は再導入していない
- `NoAwait500Hz` default は scene / preset で未変更
- `thetaMode`, `pointSpacingMode`, `LMRadius`, `Frequency`, `PointsPerCycle`, `sendMode` は今回変更していない

send-call-rate 見積もりは従来どおりで、active 領域かつ `resendStaticEveryLoop=false` なら `requestedPointRate` とおおむね一致する。

## Manual verification steps
1. Unity project を開く。
2. `Assets/Scenes/2Curves/NoAwaitCompare/2Curves_NoAwaitCompare.unity` を開く。
3. Console に compile error がないことを確認する。
4. Missing Script がないことを確認する。
5. `AUTDController2C2D_NoAwaitCompare` で `useFixedFingerX` を必要に応じて有効にする。
6. default のまま確認する:
   - `CurveRadius = 5 mm`
   - `Height/Depth = 5 mm`
   - `CurveDistance = 12 mm`
   - `NoAwait500Hz`
7. Mode 1 Strength Convex を確認する。
   - `centerPos.x == currentFingerX`
   - `centerPos.y == planeYZ.y`
   - `amp` が finger x に応じて変わる
8. 同じ finger x で Mode 2 Pos + Str Convex を確認する。
   - `amp` が Mode 1 と一致する
   - `centerPos` は finger center ではなく Position Method の contact point に移る
9. Mode 1 と Mode 2 が no longer identical であることを確認する。
10. Mode 4 Strength Concave と Mode 5 Pos + Str Concave でも同じ区別が成り立つことを確認する。
11. Mode 0 Position Convex が従来どおりであることを確認する。
12. `Static(255)` が毎 LM point で再送されていないことを確認する。
13. CSV が引き続き `_outputs/2curves-noawait-compare/` に出ることを確認する。
14. 必要なら `Assets/Scenes/1Curve/NoAwaitCompare/1Curve_NoAwaitCompare.unity` も開いて同じ distinction を確認する。
15. root production の `Assets/Scenes/1Curve/AUTDController1C2D.cs` と `Assets/Scenes/1Curve/1Curve.unity` が未変更であることを確認する。

## Remaining uncertainty
- この環境では Unity compile / Play / 実機送信までは未確認。
- 追加した debug CSV/overlay 項目は compile 依存の typo を避けるよう確認したが、Unity 上で一度 scene を開いて runtime 表示を確認してほしい。
- 送信系のロジック自体は触っていないため、もし触覚差分が出ない場合は実装バグではなく、実機側や観測条件の可能性も残る。
