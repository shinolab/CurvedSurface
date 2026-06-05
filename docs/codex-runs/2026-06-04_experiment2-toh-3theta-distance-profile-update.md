# Experiment2_ToH_3Theta Distance Profile Update

## Summary

- Updated the Experiment2_ToH_3Theta staircase distance profile only.
- Position now starts at 4 mm for LowStart and 28 mm for HighStart.
- Strength now starts at 8 mm for LowStart and 48 mm for HighStart.
- The shared distance range is now d_min = 0 mm and d_max = 64 mm for ThreeThetaMethodSpecific.
- Send-call-rate estimate: not relevant; AUTD send timing, LatestOnlySingleSender, and focus calculation were not changed.

## Changed files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHCondition.cs`
  - Added method-specific LowStart values for ThreeThetaMethodSpecific.
  - Added a ThreeTheta-specific d_max value of 64 mm while keeping legacy d_max at 56 mm.
  - Updated Strength HighStart to 48 mm for ThreeThetaMethodSpecific.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHRandomizationLoader.cs`
  - Updated ThreeTheta randomization validation to expect profile-specific d_max.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - Added resume snapshot schema/profile fields and ThreeTheta distance-profile compatibility checks.
  - Added LowStart metadata to track snapshots.
- `Assets/StreamingAssets/Experiment2_ToH_3Theta/randomization_master.csv`
  - Updated existing metadata columns without changing row count or row order.
- `docs/codex-runs/2026-06-04_experiment2-toh-3theta-distance-profile-update.md`
  - Added this report.

## Updated distance profile

- Position LowStart: 4 mm.
- Position HighStart: 28 mm.
- Position step schedule: 4 -> 2 -> 1 mm.
- Strength LowStart: 8 mm.
- Strength HighStart: 48 mm.
- Strength step schedule: 8 -> 4 -> 2 mm.
- Common d_min: 0 mm.
- Common d_max: 64 mm.

## Condition generation changes

- ThreeThetaMethodSpecific tracks now resolve LowStart from method:
  - Position: 4 mm.
  - Strength: 8 mm.
- ThreeThetaMethodSpecific tracks now resolve HighStart from method:
  - Position: 28 mm.
  - Strength: 48 mm.
- ThreeThetaMethodSpecific track generation now passes d_max = 64 mm.
- Legacy4Theta still uses d_min = 0 mm and d_max = 56 mm.

## Randomization CSV metadata changes

- `randomization_master.csv` still has 1200 data rows.
- Participant-stage buckets remain 100.
- Each participant-stage bucket still has `stageOrderIndex` 1..12 exactly once.
- Each participant-stage bucket still has `trackOrderId` 1..12 exactly once.
- All rows now have `dMinMm = 0`.
- All rows now have `dMaxMm = 64`.
- Position rows now have `highStartMm = 28` and `stepScheduleType = Position_4_2_1`.
- Strength rows now have `highStartMm = 48` and `stepScheduleType = Strength_8_4_2`.
- No `lowStartMm` or `startDistanceMm` columns existed in the current schema, so LowStart distance is handled by condition generation.

## CensoredHigh / CensoredLow update

- CensoredHigh continues to use the existing high-endpoint check.
- Because ThreeThetaMethodSpecific d_max is now 64 mm, CensoredHigh is now evaluated at d = 64 mm.
- CensoredLow remains evaluated at d = 0 mm.
- Boundary confirmation logic was not changed.

## Resume compatibility handling

- New resume snapshots write `SchemaVersion = 2`.
- New ThreeTheta resume snapshots write `DistanceProfile = D0_64_MethodSpecificStarts_4_28_8_48`.
- Resume now rejects mismatched ThreeTheta distance profiles with:
  - `Resume failed: distance profile mismatch.`
- If an older snapshot lacks `DistanceProfile`, resume checks track metadata:
  - `DMinMm`
  - `DMaxMm`
  - `HighStartMm`
  - `StepScheduleType`
  - unstarted track `CurrentDistanceMm` against the expected LowStart or HighStart.

## What was not changed

- AUTD focus calculation.
- LatestOnlySingleSender implementation.
- Position / Strength method focus calculation.
- Left / right convex geometry.
- Staircase update rule.
- Theta conditions: 30, 60, 90 degrees.
- ConditionId and trackOrderId mapping.
- Randomization order.
- Progress formula.
- Break insertion timing.
- Break / Resume key operation.
- Practice conditions.
- One / Two response keys.
- Enter confirmation behavior.
- HeadphoneInstruction behavior.
- MainExperimentInstruction behavior.
- Resume CSV behavior.

## Manual verification steps

1. Open Unity with the project.
2. Open `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_3Theta.unity`.
3. Confirm the Trial Manager uses `ThreeThetaMethodSpecific`.
4. Start participant `P001` and inspect the first main trials in the runtime CSV.
5. Confirm Position LowStart rows start with `distanceBeforeResponseMm = 4`.
6. Confirm Position HighStart rows start with `distanceBeforeResponseMm = 28`.
7. Confirm Strength LowStart rows start with `distanceBeforeResponseMm = 8`.
8. Confirm Strength HighStart rows start with `distanceBeforeResponseMm = 48`.
9. Confirm logged `dMinMm = 0`, `dMaxMm = 64`, and the method-specific `stepScheduleType`.
10. For CensoredHigh, drive a high endpoint track upward until it reaches 64 mm and confirm d is clamped at 64 mm and CensoredHigh is recorded after the existing confirmation behavior.
11. For CensoredLow, drive a low endpoint track downward until it reaches 0 mm and confirm d is clamped at 0 mm and CensoredLow is recorded after the existing confirmation behavior.
12. Try resuming from an old snapshot from the 0..56 profile and confirm the UI reports `Resume failed: distance profile mismatch.`

## Remaining uncertainty

- Unity Editor was not launched in this run to avoid touching `Library`, `Temp`, `Logs`, or `UserSettings`.
- Static CSV validation passed: 1200 rows, 100 participant-stage buckets, all d_min/d_max and method metadata updated.
- A targeted C# compile of `Assets/Scenes/Experiment2_ToH/*.cs` plus `AUTD3Device.cs` passed with Unity 2022.3.62f2 references.
- A full Assembly-CSharp direct compile could not be used as the final signal because it is currently blocked by an unrelated existing error in `Assets/Scenes/FixedLM/FixedLM.cs(36,27): CS1009`.
