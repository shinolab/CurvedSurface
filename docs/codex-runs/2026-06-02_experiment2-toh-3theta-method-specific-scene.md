# Experiment2_ToH 3Theta Method-Specific Scene

## Summary

Created a dedicated Experiment2_ToH 3-theta staircase scene at `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_3Theta.unity`.

The new scene uses a profile-gated version of the existing Experiment2_ToH runtime:

- Legacy `Experiment2_ToH` remains the default 4-theta / 16-track profile.
- New `Experiment2_ToH_3Theta` uses 30, 60, and 90 degrees, 12 tracks, method-specific HighStart, and method-specific step schedules.
- A new `randomization_master.csv` was generated under `Assets/StreamingAssets/Experiment2_ToH_3Theta/`.

## Reason for new scene

The original `Experiment2_ToH` scene is a validated 4-theta / 16-track version. The new specification changes the condition count, track count, CSV schema, randomization path, HighStart values, and step schedules. A copied scene avoids overwriting the validated scene asset while preserving existing AUTD, WTheta geometry, registration, practice, UI, logging, undo, and finish-transition behavior.

## Edited files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHCondition.cs`
  - Added `Experiment2ToHStaircaseProfile`.
  - Added method-specific `HighStartMm` and `StepScheduleType` to tracks.
  - Added 3-theta track generation and method-specific step schedules.

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHRandomizationLoader.cs`
  - Added profile-specific CSV path/schema support.
  - Legacy profile still reads `Assets/StreamingAssets/Experiment2_ToH/randomization_master.csv`.
  - 3theta profile reads `Assets/StreamingAssets/Experiment2_ToH_3Theta/randomization_master.csv`.
  - Added validation for 12-track mapping, method-specific values, and no consecutive `conditionId` within each stage order.

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - Added serialized `staircaseProfile`.
  - New scene sets this to `ThreeThetaMethodSpecific`.
  - Undo snapshots now preserve profile, HighStart, and step schedule.
  - Experimenter debug now shows `highStartMm` and `stepScheduleType`.

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHLogger.cs`
  - Added optional method-specific CSV columns for the 3theta scene.
  - New logs can include `highStartMm` and `stepScheduleType`.
  - Legacy scene keeps the original logger schema by default.

- `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_3Theta.unity`
  - New copied scene.
  - Serialized `staircaseProfile: 1`.
  - Logger output folder set to `_outputs/experiment2_toh_3theta`.

- `Assets/StreamingAssets/Experiment2_ToH_3Theta/randomization_master.csv`
  - New 1200-row randomization file for P001-P020.

## New scene

`Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_3Theta.unity`

The existing stable scene remains at:

`Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity`

## Condition changes

New theta values:

- 30 degrees, `0.5235987756` rad
- 60 degrees, `1.0471975512` rad
- 90 degrees, `1.5707963268` rad

Methods:

- Position
- Strength

Total tracks:

`3 theta x 2 methods x 2 starts = 12 tracks`

## Track mapping

- conditionId 1: Position, 30 degrees
- conditionId 2: Position, 60 degrees
- conditionId 3: Position, 90 degrees
- conditionId 4: Strength, 30 degrees
- conditionId 5: Strength, 60 degrees
- conditionId 6: Strength, 90 degrees

Track order:

- 1: Position 30 LowStart
- 2: Position 30 HighStart
- 3: Position 60 LowStart
- 4: Position 60 HighStart
- 5: Position 90 LowStart
- 6: Position 90 HighStart
- 7: Strength 30 LowStart
- 8: Strength 30 HighStart
- 9: Strength 60 LowStart
- 10: Strength 60 HighStart
- 11: Strength 90 LowStart
- 12: Strength 90 HighStart

## Method-specific HighStart

- Position: LowStart = 0 mm, HighStart = 20 mm, d_min = 0 mm, d_max = 56 mm
- Strength: LowStart = 0 mm, HighStart = 56 mm, d_min = 0 mm, d_max = 56 mm

CensoredHigh remains judged at `d = 56 mm` for both methods.

## Method-specific step schedule

- Position: 4 mm -> 2 mm -> 1 mm
- Strength: 8 mm -> 4 mm -> 2 mm

Target reversals remain 5. Normal threshold remains mean of reversals 3, 4, and 5.

## Randomization CSV

Path:

`Assets/StreamingAssets/Experiment2_ToH_3Theta/randomization_master.csv`

Schema:

`participantId,randomSeed,stageIndex,stageOrderIndex,trackOrderId,conditionId,method,thetaMaxDeg,thetaMaxRad,startType,stimulusWidthMm,highStartMm,dMinMm,dMaxMm,stepScheduleType`

Generated rows:

- 20 participants: P001-P020
- 5 stages per participant
- 12 rows per participant/stage
- Total rows: 1200

Validation performed:

- Every participant/stage has exactly 12 rows.
- `stageOrderIndex` is 1-12 once per participant/stage.
- `trackOrderId` is 1-12 once per participant/stage.
- Each track maps to the requested condition/method/theta/startType.
- Position rows use HighStart 20 and `Position_4_2_1`.
- Strength rows use HighStart 56 and `Strength_8_4_2`.
- `dMinMm` is 0 and `dMaxMm` is 56 for all rows.
- No consecutive `conditionId` in each stage order.

Note: with 12 tracks containing all four combinations of method and startType equally, strict "no consecutive method" and strict "no consecutive startType" cannot both be satisfied at the same time. The generated file minimizes those adjacencies while preserving the hard 12-track mapping and avoiding consecutive condition repeats.

## CSV logging changes

For the 3theta scene, staircase logs include:

- `highStartMm`
- `stepScheduleType`

Existing logged values still include:

- `conditionId`
- `trackOrderId`
- `method`
- `thetaMaxDeg`
- `thetaMaxRad`
- `startType`
- `dMinMm`
- `dMaxMm`
- `currentStepMm`
- `stageOrderIndex`
- `randomizationCsvPath`

The legacy scene keeps its previous logger schema by default.

## What was not changed

The following were intentionally left unchanged:

- Existing `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity`
- Package versions
- ProjectSettings
- TwinCAT link type
- NoAwait lockless send implementation
- SendStaticSafely lockless behavior
- AUTD open behavior
- WTheta geometry equations
- Position / Strength geometry
- Curve / Plane / Finger visuals
- Registration UI
- Practice flow
- Headphone instruction
- Main experiment instruction
- Response key mapping
- Stimulus key mapping
- Undo snapshot behavior, except storing new profile fields
- Undo CSV row behavior
- Endpoint censoring 2-confirm rule
- Finished transition condition
- Manual method/theta/distance controls disabled
- Manual AUTD open disabled

## Verification

Codex-side verification performed:

- Confirmed new scene file exists.
- Confirmed existing production scene path still exists and was not edited by this task.
- Confirmed new scene has `staircaseProfile: 1`.
- Confirmed new scene logger output folder is `_outputs/experiment2_toh_3theta`.
- Confirmed new scene logger has method-specific columns enabled.
- Confirmed no obvious missing-script markers in the new scene YAML.
- Validated the new randomization CSV has 1200 rows.
- Validated P001-P020 are present.
- Validated every participant/stage has 12 rows.
- Validated trackOrderId 1-12 appears once per participant/stage.
- Validated condition/method/theta/startType mapping.
- Validated Position HighStart = 20.
- Validated Strength HighStart = 56.
- Validated Position step schedule label = `Position_4_2_1`.
- Validated Strength step schedule label = `Strength_8_4_2`.
- Validated CensoredHigh remains tied to `dMaxMm = 56`.

Compile verification:

- `dotnet build` could not be run because no .NET SDK is installed in this environment.
- Unity-bundled compiler probing was attempted, but the compiler could not be launched standalone because of Mono/Roslyn dependency-loading errors.
- Unity Editor compile must be checked manually after opening the project.

Send-call-rate estimate:

- AUTD send behavior was not changed.
- Expected send-call-rate remains the existing NoAwait 500 Hz path while stimulus is active.
- Runtime confirmation should use `actualLoopRate`, `actualEnqueueRate`, and `effectiveLmFrequencyHz` in the experimenter debug view / CSV logs.

## Manual check procedure

1. Open Unity.
2. Open `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_3Theta.unity`.
3. Confirm there are no compile errors.
4. Confirm there are no Missing Script components.
5. Press Play.
6. Complete Registration, Practice, Headphone instruction, and Main instruction.
7. In Experimenter view, confirm main trials only show theta values 30, 60, and 90 degrees.
8. Confirm the active track count is 12.
9. Confirm Position HighStart trials begin at `currentDistanceMm = 20`.
10. Confirm Strength HighStart trials begin at `currentDistanceMm = 56`.
11. Confirm Position step sequence is 4 -> 2 -> 1.
12. Confirm Strength step sequence is 8 -> 4 -> 2.
13. Confirm `dMaxMm = 56` and CensoredHigh is triggered at `d = 56` after two One responses at the high endpoint.
14. Run P001 for several main trials and confirm order follows `Assets/StreamingAssets/Experiment2_ToH_3Theta/randomization_master.csv`.
15. Repeat briefly with P002 and confirm the order differs from P001.
16. Confirm output CSV appears under `_outputs/experiment2_toh_3theta`.
17. Confirm output CSV contains `highStartMm`, `dMaxMm`, `stepScheduleType`, `thetaMaxDeg`, and `trackOrderId`.

## Remaining uncertainty

- Unity compile and play-mode behavior were not executed because this environment cannot run the Unity compile pipeline without opening Unity and modifying generated Library state.
- The strict combination of no consecutive method and no consecutive startType is impossible with the requested 12 rows containing all method/start combinations equally. The generated CSV minimizes those adjacencies and avoids consecutive condition repeats.
- Manual AUTD hardware behavior, headset instruction timing, and actual 500 Hz send rate still need confirmation on the experiment machine.

## Next phase

Open the new scene in Unity, allow scripts to compile, then run the manual checks above before pilot data collection.
