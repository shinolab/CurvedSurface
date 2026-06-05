# Experiment2_ToH_3Theta Practice Distance Correction

## Summary

- Corrected only the ThreeThetaMethodSpecific Practice 2 and Practice 3 distances.
- Practice 2 is now Position, W = 10 mm, theta = 3*pi/8, distance = 0 mm.
- Practice 3 is now Position, W = 10 mm, theta = 3*pi/8, distance = 9 mm.
- Send-call-rate estimate: not relevant; AUTD send timing and haptic send paths were not changed.

## Changed files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - Changed ThreeTheta Practice 2 distance from 9 mm to 0 mm.
  - Changed ThreeTheta Practice 3 distance from 12 mm to 9 mm.
- `docs/codex-runs/2026-06-04_experiment2-toh-3theta-practice-distance-correction.md`
  - Added this report.

## Practice distance changes

- Practice 1:
  - Method = Position.
  - W = 10 mm.
  - theta = 3*pi/8.
  - distance remains 28 mm.
  - expected = Two.
- Practice 2:
  - Method = Position.
  - W = 10 mm.
  - theta = 3*pi/8.
  - distance: 9 mm -> 0 mm.
  - expected = One.
- Practice 3:
  - Method = Position.
  - W = 10 mm.
  - theta = 3*pi/8.
  - distance: 12 mm -> 9 mm.
  - expected = ambiguous / depends on perception.
- Practice 4:
  - Method = Strength.
  - W = 10 mm.
  - theta = 3*pi/8.
  - distance remains 56 mm.
  - expected = Two.

## What was not changed

- Main experiment distance profile:
  - Position LowStart = 4 mm.
  - Position HighStart = 28 mm.
  - Strength LowStart = 8 mm.
  - Strength HighStart = 48 mm.
  - d_min = 0 mm.
  - d_max = 64 mm.
- Staircase update rule.
- CensoredHigh / CensoredLow.
- Randomization CSV ordering.
- Randomization CSV metadata.
- AUTD focus calculation.
- LatestOnlySingleSender.
- Position / Strength method focus calculation.
- Left / right convex geometry.
- Progress calculation formula.
- Break insertion timing.
- Break / Resume key operation.
- Resume snapshot behavior.
- Practice W.
- Practice theta.
- Practice trial count.
- Practice 4 instruction text.

## Manual verification steps

1. Open Unity with the project.
2. Open `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_3Theta.unity`.
3. Start the experiment and enter Practice Mode.
4. Confirm Practice 1 shows/logs distanceBeforeResponseMm = 28.
5. Confirm Practice 2 shows/logs:
   - method = Position.
   - stimulusWidthMm = 10.
   - thetaMaxDeg = 67.5.
   - distanceBeforeResponseMm = 0.
6. Confirm Practice 3 shows/logs:
   - method = Position.
   - stimulusWidthMm = 10.
   - thetaMaxDeg = 67.5.
   - distanceBeforeResponseMm = 9.
7. Confirm Practice 4 shows/logs:
   - method = Strength.
   - stimulusWidthMm = 10.
   - thetaMaxDeg = 67.5.
   - distanceBeforeResponseMm = 56.
8. Confirm Practice trials do not advance the main staircase.

## Remaining uncertainty

- Unity Editor was not launched in this run to avoid modifying Unity-generated workspace state.
- Static checks confirmed the Practice values in `Experiment2ToHTrialManager.cs`.
- A targeted C# compile of `Assets/Scenes/Experiment2_ToH/*.cs` plus `AUTD3Device.cs` passed with Unity 2022.3.62f2 references.
