# Experiment2 W30 Clamp Fix

Date: 2026-06-11

## Edited files

- `CurvedSurface/Assets/Scenes/Experiment2_ToH/Experiment2ToHManager2C2D.cs`
- `CurvedSurface/Assets/Scenes/Experiment2_ToH_4Theta_2Width_DoubleStaircase/Experiment2_ToH_4Theta_2Width_DoubleStaircase.unity`
- `CurvedSurface/Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2ToHDoubleStaircaseLogger.cs`
- `CurvedSurface/Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2ToHDoubleStaircaseTrialManager.cs`
- `CurvedSurface/docs/codex-runs/2026-06-11_experiment2-w30-clamp-fix.md`

## Reason for each change

- Raised `Experiment2ToHManager2C2D.widthMaxMm` from 15 mm to 80 mm so W=30 conditions are not silently clamped.
- Updated the 8-condition scene's serialized `widthMaxMm` from 15 to 80. This is required because existing Unity scenes keep serialized component values rather than automatically using changed script defaults.
- Added explicit warnings when width or distance values are clamped inside `Experiment2ToHManager2C2D`.
- Added `appliedHapticWarning` to the double-staircase debug text so a clamp or similar geometry correction is visible during a run.
- Added `appliedStimulusWidthMm` to the double-staircase CSV so analysis can compare the requested condition width with the width actually applied by the haptic manager.

## Verification performed

- Confirmed the 8-condition scene now has `widthMaxMm: 80`.
- Confirmed no `widthMaxMm: 15` or `widthMaxMm = 15.0f` remains in the 8-condition scene or target manager script.
- Confirmed the CSV header contains `stimulusWidthMm,appliedStimulusWidthMm`.
- Confirmed Trial, Undo, and Resume rows populate `AppliedStimulusWidthMm` from `manager.StimulusWidthMm` when the manager is available.
- Recomputed expected W=30 active finger travel width with `fingerRadiusM = 0.0078`:
  - theta 25 deg: 36.593 mm
  - theta 45 deg: 41.031 mm
  - theta 65 deg: 44.138 mm
  - theta 85 deg: 45.541 mm

## Manual verification steps in Unity

1. Open `Assets/Scenes/Experiment2_ToH_4Theta_2Width_DoubleStaircase/Experiment2_ToH_4Theta_2Width_DoubleStaircase.unity`.
2. Run a participant whose first condition is W=30, for example P002 starts with `W30_T45`.
3. Confirm the debug text shows both:
   - condition line: `W=30.0 theta=45.0`
   - applied line: `appliedHaptic: method=Position W=30.0 theta=45.0 ...`
4. Confirm no `appliedHapticWarning: W clamped ...` appears.
5. Confirm the AUTD debug text reports `W=30.0mm` and `actualFingerTravelWidth` near 41.031 mm for W=30, theta=45 deg.
6. Run one trial and confirm the CSV row has:
   - `stimulusWidthMm = 30`
   - `appliedStimulusWidthMm = 30`
7. Compare against `2Curves/WTheta` with the same W, theta, and distance; the active finger travel width should now match.

## Send-call-rate estimate

The send-call-rate logic was not changed. Expected requested/enqueued point sequence remains about 500 points/s while stimulus is active.

## Remaining uncertainty

- Unity was not launched during this run, so compile-time and Play Mode confirmation still need to be performed.
- Existing pilot CSVs produced before this fix may contain `stimulusWidthMm = 30` while the actual applied width was 15 mm. Those W=30 trials should be treated as invalid unless separately verified.
