# 2Curves NoAwait Compare

## Summary
`Assets/Scenes/1Curve/NoAwaitCompare/1Curve_NoAwaitCompare.unity` を source of truth にして、AUTD v29 / TwinCAT / NoAwait500Hz default を保ったまま、2 curves 幾何を追加した比較用 scene を新設した。既存の `1Curve_NoAwaitCompare` scene / script は変更していない。

## Base implementation
主なベース:
- `Assets/Scenes/1Curve/NoAwaitCompare/1Curve_NoAwaitCompare.unity`
- `Assets/Scenes/1Curve/NoAwaitCompare/AUTDController1C2D_NoAwaitCompare.cs`
- `Assets/Scenes/1Curve/NoAwaitCompare/FingerController1C2D_NoAwaitCompare.cs`
- `Assets/Scenes/1Curve/Manager1C2D.cs`
- `Assets/Scenes/1Curve/CurveController1C2D.cs`
- `Assets/Scenes/1Curve/PlaneController1C2D.cs`

旧 2Curves 参照として read-only で使ったもの:
- `docs/codex-runs/_references/ref-2curves2d/2Curves2D.unity`
- `docs/codex-runs/_references/ref-2curves2d/AUTDController2C2D.cs`
- `docs/codex-runs/_references/ref-2curves2d/Manager2C2D.cs`
- `docs/codex-runs/_references/ref-2curves2d/FingerController2C2D.cs`
- `docs/codex-runs/_references/ref-2curves2d/CurveController2C2D.cs`
- `docs/codex-runs/_references/ref-2curves2d/PlaneController2C2D.cs`

## Created files
- `Assets/Scenes/2Curves/NoAwaitCompare/2Curves_NoAwaitCompare.unity`
- `Assets/Scenes/2Curves/NoAwaitCompare/2Curves_NoAwaitCompare.unity.meta`
- `Assets/Scenes/2Curves/NoAwaitCompare/AUTDController2C2D_NoAwaitCompare.cs`
- `Assets/Scenes/2Curves/NoAwaitCompare/AUTDController2C2D_NoAwaitCompare.cs.meta`
- `Assets/Scenes/2Curves/NoAwaitCompare/Manager2C2D_NoAwaitCompare.cs`
- `Assets/Scenes/2Curves/NoAwaitCompare/Manager2C2D_NoAwaitCompare.cs.meta`
- `Assets/Scenes/2Curves/NoAwaitCompare/FingerController2C2D_NoAwaitCompare.cs`
- `Assets/Scenes/2Curves/NoAwaitCompare/FingerController2C2D_NoAwaitCompare.cs.meta`
- `Assets/Scenes/2Curves/NoAwaitCompare/CurveController2C2D_NoAwaitCompare.cs`
- `Assets/Scenes/2Curves/NoAwaitCompare/CurveController2C2D_NoAwaitCompare.cs.meta`
- `Assets/Scenes/2Curves/NoAwaitCompare/PlaneController2C2D_NoAwaitCompare.cs`
- `Assets/Scenes/2Curves/NoAwaitCompare/PlaneController2C2D_NoAwaitCompare.cs.meta`
- `Assets/Scenes/2Curves.meta`
- `Assets/Scenes/2Curves/NoAwaitCompare.meta`

## Edited files
- `Assets/Scenes/2Curves/NoAwaitCompare/2Curves_NoAwaitCompare.unity`
  - `1Curve_NoAwaitCompare.unity` を実ファイル複製し、2-curves 用 script 参照へ差し替えた。
  - default preset を `NoAwait500Hz` に合わせて serialized 値を修正した。
  - `TextDistance` の TextMeshPro object を追加し、manager の `textDistance` へ割り当てた。

## Files intentionally not edited
- `Assets/Scenes/1Curve/NoAwaitCompare/1Curve_NoAwaitCompare.unity`
- `Assets/Scenes/1Curve/NoAwaitCompare/AUTDController1C2D_NoAwaitCompare.cs`
- `Assets/Scenes/1Curve/NoAwaitCompare/FingerController1C2D_NoAwaitCompare.cs`
- `Assets/Scenes/1Curve/Manager1C2D.cs`
- `Assets/Scenes/1Curve/CurveController1C2D.cs`
- `Assets/Scenes/1Curve/PlaneController1C2D.cs`
- `Packages/`
- `ProjectSettings/`

## How old Ref-2Curves2D was used
- old `Ref-2Curves2D` scene / scripts は geometry と mode/keyboard behavior の参照にだけ使った。
- old AUTD initialization, SOEM link, `Focus.WithAmp`, old send loop は一切移植していない。
- AUTD 初期化、`Task.Run(() => _autd.Send(...))` の no-await 送信、`Static(255)` lifecycle、overlay、CSV は current `1Curve_NoAwaitCompare` を source of truth とした。

## How LM/send behavior was preserved
- `preset` default は `NoAwait500Hz`
- `applyPresetOnStart = true`
- `Frequency = 5`
- `PointsPerCycle = 100`
- `LMRadius = 0.003`
- `thetaMode = SampleIndex`
- `pointSpacingMode = SpatialUniform`
- `resendStaticEveryLoop = false`
- `NoAwaitFireAndForget` は `Task.Run(() => _autd.Send(new Focus(...)))` のまま
- `Static(255)` は init / inactive -> active resume 時だけで、毎点再送しない
- active 領域では 1 LM sample あたり 1 Focus send のまま

default の requested send-call-rate 見積もり:
- `NoAwait500Hz`: `5 * 100 = 500 send/s`
- `AwaitLike90Hz`: `5 * 18 = 90 send/s`

## Geometry formula summary
active curve の選択:

```csharp
float curveCenterX = fX <= 0.0f ? -curveDistance * 0.5f : curveDistance * 0.5f;
float localFingerX = fX - curveCenterX;
```

active 判定:

```csharp
Mathf.Abs(localFingerX * delay) <= halfCurveLength
```

Position focus center:

```csharp
float localFocusX = delay * localFingerX;
float focusX = curveCenterX + localFocusX;
float fingerToFocusX = fX - focusX;
float focusY = fingerRadius - Mathf.Sqrt(
    Mathf.Max(0.0f, fingerRadius * fingerRadius - fingerToFocusX * fingerToFocusX)
);
Vector3 centerPos = new Vector3(focusX, focusY, 0.0f) + planeYZ;
```

Strength / Mixed:
- `1Curve_NoAwaitCompare` の `CalculateStrength` をそのまま使い、`focusX` には global ではなく local curve 座標 `localFocusX` を渡した。
- これにより左右カーブで強度が対称になる。
- `CurveDistance = 0` のときは `curveCenterX = 0` になり、現行 1Curve と同じ式へ戻る。

## Keyboard controls
- `Alpha0` / `Keypad0`: 6 mode cycle
  - `0 Position Convex`
  - `1 Strength Convex`
  - `2 Position + Strength Convex`
  - `3 Position Concave`
  - `4 Strength Concave`
  - `5 Position + Strength Concave`
- `Alpha1` / `Keypad1`: visual convex / concave toggle
- `LeftArrow` / `RightArrow`: `CurveRadius` decrease / increase by `1.0 mm`
- `DownArrow` / `UpArrow`: `CurveHeightDepth` decrease / increase by `1.0 mm`
- `A` / `D`: `CurveDistance` decrease / increase by `0.5 mm`

## Runtime overlay / CSV
overlay には少なくとも以下を出す:
- scene label
- preset
- send mode
- frequency / points / LM radius
- requested / actualLoopRate / actualEnqueueRate / effectiveLmFrequencyHz
- curve radius / height-depth / curve distance
- current finger x
- selected curve center x
- local finger x
- centerPos / finalPos / amp
- method label
- csv path

CSV 出力先:
- `_outputs/2curves-noawait-compare/`

CSV 追加列:
- `curveRadius`
- `curveHeightDepth`
- `curveDistance`
- `selectedCurveCenterX`
- `localFingerX`
- `flagLM`
- `methodLabel`
- `flagVideoConvex`

## Manual verification steps
1. Unity project を開く。
2. `Assets/Scenes/2Curves/NoAwaitCompare/2Curves_NoAwaitCompare.unity` を開く。
3. Console に compile error がないことを確認する。
4. `Manager`, `AUTDController`, `FingerController`, `CurveController`, `PlaneController` がそれぞれ new `*_2C2D_NoAwaitCompare` script を使っていることを確認する。
5. copied scene に 12 AUTD device object がそのまま残っていることを確認する。
6. hardware なしで開けるなら先に scene を確認し、必要なら AUTD server / TwinCAT 準備後に Play する。
7. runtime overlay が `Scene: 2Curves_NoAwaitCompare` を表示することを確認する。
8. default preset が `NoAwait500Hz` で、`PointsPerCycle = 100`、`SendMode = NoAwaitFireAndForget` になっていることを確認する。
9. マウス x を中央より左へ動かしたとき `selectedCurveCenterX = -Distance/2`、右へ動かしたとき `selectedCurveCenterX = +Distance/2` になることを確認する。
10. `Alpha0` を繰り返し押して 6 mode が循環することを確認する。
11. `Alpha1` を押して visual convex / concave が切り替わることを確認する。
12. `LeftArrow / RightArrow` で Radius が変わることを確認する。
13. `UpArrow / DownArrow` で Height/Depth が変わることを確認する。
14. `A / D` で Distance が変わることを確認する。
15. focus visualizer が `finalPos` を追うことを確認する。
16. Play 停止時に `_outputs/2curves-noawait-compare/` へ CSV が出ることを確認する。
17. 元の `Assets/Scenes/1Curve/NoAwaitCompare/1Curve_NoAwaitCompare.unity` を開いて、変更されていないことを確認する。

## Unity-side assignments to check
- `TextDistance` は YAML で追加して manager の `textDistance` に割り当て済みだが、Unity で一度 scene を開いて参照解決が正常か確認してほしい。
- TMP font/material は既存 `TextDepth` と同じ asset を使っている。
- copied scene の object 名は既存の `Manager`, `AUTDController`, `FingerController`, `CurveController`, `PlaneController` のままで、script だけ新 2-curves 版へ差し替えている。

## Remaining uncertainty
- この環境では Unity compile / Play / 実機送信までは未確認。
- `CurveController2C2D_NoAwaitCompare` と `PlaneController2C2D_NoAwaitCompare` は current 1Curve の mesh update style で組み直しているため、old Ref-2Curves と完全に同一の polygon 分割ではない。
- `NoAwaitFireAndForget` の `actualEnqueueRate` は C# 側で送信要求を投げた rate であり、AUTD 実機の全点反映完了 rate を直接保証するものではない。
