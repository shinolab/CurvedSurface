# Experiment2 ToH Position-only 4 Theta

## Summary

Added a new Experiment2_ToH scene and runtime profile for Position-only 4-theta operation without modifying the existing 3-theta scene.

## Edited files

- `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_4Theta_PositionOnly.unity`
- `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_4Theta_PositionOnly.unity.meta`
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHCondition.cs`
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHRandomizationLoader.cs`
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHLogger.cs`
- `Assets/StreamingAssets/Experiment2_ToH_4Theta_PositionOnly.meta`
- `Assets/StreamingAssets/Experiment2_ToH_4Theta_PositionOnly/randomization_master.csv`
- `Assets/StreamingAssets/Experiment2_ToH_4Theta_PositionOnly/randomization_master.csv.meta`
- `scripts/generate_experiment2_toh_position_only4theta_randomization.py`
- `docs/codex-runs/2026-06-09_experiment2-toh-position-only-4theta.md`

## Reason for each change

- Added `Experiment2_ToH_4Theta_PositionOnly.unity` as a duplicate of the existing 3-theta scene so the old scene remains intact.
- Added `PositionOnly4Theta` profile with theta 25/45/65/85 deg, Position only, LowStart 0 mm, HighStart 24 mm, d_min 0 mm, d_max 48 mm, targetReversals 5, and step 4 -> 2 -> 1 mm.
- Updated the randomization loader to read the new CSV schema with `lowStartMm` and to reuse the participant's 8-row order across the existing reversal stages.
- Added Position-only practice trials so the new scene does not depend on Strength practice.
- Added method-specific log/debug columns for `fingerRadiusMm`, `gapMm`, `planeY`, and `planeZ`.
- Added a reproducible Python generator for the new constrained randomization CSV.
- Added Unity `.meta` files for the new scene and StreamingAssets folder/assets.

## New scene

- `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_4Theta_PositionOnly.unity`

Serialized scene values changed on the copied scene only:

- `staircaseProfile = PositionOnly4Theta`
- `fingerRadiusM = 0.0078`
- `planeYZ = (0, 0.21115, 0)`
- `gapM = -0.006`
- `distanceMaxMm = 48`
- Initial `thetaMaxRad = 0.436332313` and `thetaPreset = Manual`

## New randomization CSV

- Path: `Assets/StreamingAssets/Experiment2_ToH_4Theta_PositionOnly/randomization_master.csv`
- Participants generated: `P001` through `P040`
- Rows: 320 data rows plus header
- Rows per participant: 8
- Method: `Position` only

## Randomization constraints

- Candidate orders are generated from all valid permutations of 8 tracks.
- Rejects adjacent same theta.
- Enforces first 4 tracks Low 2 / High 2 and last 4 tracks Low 2 / High 2.
- Rejects Low/High runs of 3 or more.
- Rejects monotonic 4-theta windows.
- Greedily selects participant orders to minimize theta/start position imbalance.

Observed generator summary:

- Candidate orders: 3216
- P001-P030 theta-position range: 7..8
- P001-P030 start-position range: 15..15
- P001-P030 half-theta range: 30..30
- P001-P040 theta-position range: 10..10
- P001-P040 start-position range: 19..21
- P001-P040 half-theta range: 40..40

## Profile and staircase definition

- Profile name: `PositionOnly4Theta`
- Defined in `Assets/Scenes/Experiment2_ToH/Experiment2ToHCondition.cs`
- Track count: 4 theta x 2 startType = 8
- Step schedule label: `Position_4_2_1_Dmax48`
- Threshold remains mean of reversal 3, 4, and 5.
- Endpoint censoring still requires 2 consecutive endpoint-opposite responses.

## Geometry

The copied scene's `Experiment2ToHManager2C2D` serialized fields now hold the new finger/haptic parameters:

- `fingerRadiusM = 0.0078`
- `planeYZ.y = 0.21115`
- `planeYZ.z = 0`
- `gapM = -0.006`
- `distanceMaxMm = 48`

Runtime geometry still uses:

- `a = W / 2`
- `r_c = a / sin(theta_max)`
- `h = a * tan(theta_max / 2)`
- `alpha = a / (a + r_f * sin(theta_max))`

## Verification

- Ran CSV generator successfully with bundled Python.
- Confirmed the CSV has no `Strength` rows.
- Confirmed the CSV has no old theta rows for 30/60/90/22.5/67.5 deg.
- Ran `dotnet build CurvedSurface.sln --no-restore`: build succeeded with 0 errors.
- Build warnings were pre-existing/reference warnings: `System.Net.Http`, `System.Security.Cryptography.Algorithms`, nullable annotations in `TrackingAM.cs`, and an async warning in `FixedLM.cs`.

## Manual verification steps in Unity

1. Open `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_4Theta_PositionOnly.unity`.
2. Enter participant `P001` and confirm registration.
3. Confirm Practice runs and then advances to the main experiment.
4. Confirm the main experiment initializes 8 tracks.
5. Confirm Debug shows `staircaseProfile: PositionOnly4Theta`.
6. Confirm Debug shows `method: Position` only.
7. Confirm theta values are 25, 45, 65, and 85 deg only.
8. Confirm LowStart 0 mm, HighStart 24 mm, d_min 0 mm, d_max 48 mm, and step schedule 4 -> 2 -> 1.
9. Confirm CSV order for the participant matches the Unity selected `stageOrderIndex` / `trackOrderId` order.
10. Confirm output logs include `fingerRadiusMm = 7.8`, `gapMm = -6`, `planeY = 0.21115`, and `dMaxMm = 48`.
11. Exercise undo/resume once if possible and confirm the same track/trial is restored.

## Send-call-rate estimate

No intentional send-rate change was made. The AUTD loop still uses existing `Frequency` and `PointsPerCycle`; effective send/enqueue rate should remain approximately `Frequency * PointsPerCycle` while the stimulus is active, subject to the existing latest-only sender behavior.

## Remaining uncertainty

- Unity Play Mode was not run interactively in this Codex session, so scene UI flow and AUTD hardware output still need manual Unity confirmation.
- The new CSV has one 8-row order per participant; the existing 5-stage reversal logic reuses that order for each reversal stage.
- Countdown, MovementGuide, HapticFocus, Response phase changes, and PositionGuide migration were intentionally left untouched for the next request.
