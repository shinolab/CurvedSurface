# Experiment1 Static Byte Compile Fix

## Purpose
Fix Unity compile error CS1503 in `AUTDController1C2D_Experiment1.cs`:
`cannot convert from int to byte`.

## Edited Files
- `Assets/Scenes/Experiment1_OneCurveCurvature/AUTDController1C2D_Experiment1.cs`
  - Clamped the `int intensity` value to 0..255 and converted it to `byte` before passing it to `new Static(...)`.
- `docs/codex-runs/2026-05-21_experiment1-static-byte-compile-fix.md`
  - This short fix report.

## Reason
`Static(...)` expects a `byte` argument. Passing an `int` variable caused the compile error. The fix preserves the existing meaning of `Static(0)` and `Static(255)` while making the conversion explicit and range-safe.

## Verification Done
- Rechecked `new Static(...)` and `new EmitIntensity(...)` usages in `AUTDController1C2D_Experiment1.cs`.
- Confirmed `EmitIntensity` already receives a `byte`.
- Did not edit production 1Curve scripts/scenes, 2Curves, `Packages/`, `ProjectSettings/`, or `UserSettings/`.

## Unity Manual Verification
1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`.
2. Confirm the CS1503 int-to-byte error is gone.
3. Confirm the Play button can be pressed.
4. Confirm existing 1Curve and 2Curves assets were not changed by this fix.

## Remaining Uncertainty
- Unity Editor compile was not run from Codex, so final confirmation should be done in the Unity Console.
