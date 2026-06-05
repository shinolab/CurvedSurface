# Experiment2_ToH Distance Max 56

## Summary

Changed the Experiment2_ToH main staircase distance range from `0..48 mm` to `0..56 mm`.

HighStart tracks now initialize at `56 mm`, CensoredHigh is evaluated at each track's `DMaxMm` (`56 mm` for the main experiment), and Practice 1 now uses `56 mm` as the clear two-bump example.

## Reason for change

Pilot testing suggested `48 mm` may be too strict for some conditions. The main experiment's upper distance bound is therefore expanded to `56 mm` while keeping the existing step schedule unchanged.

## Edited files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHCondition.cs`
  - Updated `Experiment2ToHStaircaseDefaults.DistanceMaxMm` from `48.0f` to `56.0f`.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHManager2C2D.cs`
  - Updated manager default `curveDistanceMm` and `distanceMaxMm` to `56.0f`.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - Updated Practice 1 distance to `56.0f`.
  - Added `dMinMm`, `dMaxMm`, and `startType` to the top of the Experimenter Staircase debug block.
  - Populates `dMinMm` / `dMaxMm` in main and Undo CSV rows.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHLogger.cs`
  - Added CSV columns `dMinMm` and `dMaxMm`.
- `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity`
  - Updated serialized `curveDistanceMm` and `distanceMaxMm` to `56`.
- `docs/codex-runs/2026-06-02_experiment2-toh-distance-max-56.md`
  - This report.

## Distance range changes

Main experiment range is now:

```text
d_min = 0 mm
d_max = 56 mm
```

The track factory still passes `DistanceMinMm` and `DistanceMaxMm` into every generated track. Distance updates continue to clamp through each track's `DMinMm` / `DMaxMm` rather than a hard-coded literal.

## HighStart changes

`Experiment2ToHTrack` already initializes by start type:

```csharp
CurrentDistanceMm = startType == Experiment2ToHStartType.LowStart ? DMinMm : DMaxMm;
```

Because `DistanceMaxMm` is now `56.0f`, HighStart tracks now initialize at:

```text
currentDistanceMm = 56
dMinMm = 0
dMaxMm = 56
```

## CensoredHigh changes

CensoredHigh was already based on `DMaxMm`:

```csharp
Mathf.Abs(CurrentDistanceMm - DMaxMm) <= 0.0001f
```

No censoring rule logic was changed. With `DMaxMm = 56`, CensoredHigh is now triggered at `56 mm` after the existing two-confirm endpoint rule.

## Practice condition changes

Practice 1 changed from:

```text
distance = 48 mm
```

to:

```text
distance = 56 mm
```

Practice 2 remains `0 mm`, and Practice 3 remains `12 mm`.

## CSV/debug implications

CSV rows now include `dMinMm` and `dMaxMm`.

For a main HighStart trial, expected values are:

```text
startType = HighStart
distanceBeforeResponseMm = 56
dMinMm = 0
dMaxMm = 56
```

Experimenter debug now shows:

```text
currentDistanceMm
currentStepMm
dMinMm
dMaxMm
startType
finishReason
boundaryWarningCount
```

## What was not changed

- NoAwait lockless send implementation
- SendStaticSafely lockless behavior
- `openAutdOnStart`
- WTheta haptic geometry equation
- Position / Strength method geometry
- Curve / Plane / Finger visual scripts
- `randomization_master.csv`
- randomization generation script
- randomization loader
- stage-local track priority order
- 1-up 1-down update rule
- reversal definition
- endpoint censoring 2-confirm rule itself
- stage-synchronized interleaving
- Finished transition condition
- Undo snapshot logic
- CSV Undo row behavior, except that Undo rows now also include `dMinMm` / `dMaxMm`
- Registration UI
- Headphone instruction
- Main instruction
- response key mapping
- stimulus key mapping
- manual method/theta/distance controls
- manual AUTD open gating

## Verification

- Unity batchmode compile completed with exit code 0.
- Log checked: `error CS`, `Compilation failed`, `Scripts have compiler errors`, `NullReferenceException`, `Missing Script`, and `Exception` were all 0.
- Scene YAML check found no `m_Script: {fileID: 0}` Missing Script marker.
- Confirmed `Experiment2ToHStaircaseDefaults.DistanceMaxMm = 56.0f`.
- Confirmed Manager serialized/default `distanceMaxMm = 56`.
- Confirmed scene serialized `curveDistanceMm = 56` and `distanceMaxMm = 56`.
- Confirmed Practice 1 uses `distance = 56.0f`.
- Confirmed CensoredHigh uses `DMaxMm`, not a hard-coded `48`.
- Confirmed target Experiment2_ToH code/scene files no longer contain `48` as a main experiment distance bound.
- Confirmed `Assets/StreamingAssets/Experiment2_ToH/randomization_master.csv` and `scripts/generate_experiment2_toh_randomization.py` were not edited.
- CSV header now has 71 columns and includes `dMinMm` / `dMaxMm`.

## Manual check procedure

1. Open `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity`.
2. Enter Play Mode.
3. Proceed through Registration, Practice, Headphone, and Main instruction.
4. Confirm Practice 1 appears with `distance = 56 mm`.
5. In Experimenter view, wait for a HighStart track and confirm `currentDistanceMm = 56`, `dMinMm = 0`, `dMaxMm = 56`, and `startType = HighStart`.
6. Confirm LowStart tracks still start at `0 mm`.
7. For a HighStart track at `56 mm`, answer `One` twice when the same track appears and confirm `CensoredHigh`.
8. Confirm CSV rows show `startType=HighStart`, `distanceBeforeResponseMm=56`, and `dMaxMm=56`.

## Remaining uncertainty

- GUI Play Mode behavior was not manually exercised by Codex.
- AUTD hardware behavior was not tested.
- CensoredHigh at `56 mm` should be manually confirmed in Unity.

## Next phase

- Run a short manual pilot pass and confirm whether `56 mm` gives enough HighStart separation across conditions.
