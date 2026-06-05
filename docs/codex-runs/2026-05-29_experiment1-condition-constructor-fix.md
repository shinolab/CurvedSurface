# Experiment1Condition Constructor Fix

## Cause

`Experiment1Condition.cs` had two public constructors with the same C# signature:

```text
(int, Experiment1Method, float, float, Experiment1StartType)
```

One was the old radius/height constructor and the other was the new W/theta constructor. Parameter names do not affect C# method signatures, so Unity reported CS0111.

## Fixed file

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1Condition.cs`

## Constructor cleanup

Removed the old radius/height constructor. The remaining constructor is the W/theta constructor:

```text
Experiment1Condition(int conditionId, Experiment1Method method, float stimulusWidthMm, float thetaMaxRad, Experiment1StartType startType)
```

It still computes and stores:

- `stimulusWidthMm`
- `thetaMaxRad`
- `thetaMaxDeg`
- `halfStimulusWidthMm`
- `derivedRadiusMm`
- `derivedHeightMm`
- `derivedCurvaturePerMm`

The legacy-compatible `RadiusMm` and `HeightMm` fields are still filled with `DerivedRadiusMm` and `DerivedHeightMm`.

## W/theta condition generation

`Experiment1ConditionTable.cs` still calls the remaining W/theta constructor. Static checks confirmed:

- widths: `10`, `30`, `50` mm
- theta levels: `pi/8`, `pi/4`, `3pi/8`, `pi/2`
- expected trial count: `3 * 4 * 2 * 2 = 48`

## Unity verification steps

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`.
2. Confirm the CS0111 compile error is gone.
3. Enter Play mode.
4. Confirm total trials are `48`.
5. Confirm W = `10`, `30`, `50` mm are present.
6. Confirm theta levels are `pi/8`, `pi/4`, `3pi/8`, `pi/2`.
7. Confirm existing 1Curve / 2Curves scenes were not changed.
