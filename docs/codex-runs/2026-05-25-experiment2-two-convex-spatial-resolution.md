# Experiment 2 Two-Convex-Surface Spatial Resolution

## Edited files
- `Assets/Scenes/Experiment2/Experiment2_TwoConvexSpatialResolution.unity` and `.meta`
- `Assets/Scenes/Experiment2/Experiment2Condition.cs` and `.meta`
- `Assets/Scenes/Experiment2/Experiment2Manager2C2D.cs` and `.meta`
- `Assets/Scenes/Experiment2/AUTDController2C2D_Experiment2.cs` and `.meta`
- `Assets/Scenes/Experiment2/PlaneController2C2D_Experiment2.cs` and `.meta`
- `Assets/Scenes/Experiment2/CurveController2C2D_Experiment2.cs` and `.meta`
- `Assets/Scenes/Experiment2/FingerController2C2D_Experiment2.cs` and `.meta`
- `Assets/Scenes/Experiment2/Experiment2TrialManager.cs` and `.meta`
- `Assets/Scenes/Experiment2/Experiment2UIController.cs` and `.meta`
- `Assets/Scenes/Experiment2/Experiment2Logger.cs` and `.meta`
- `Assets/Scenes/Experiment2.meta`
- `docs/codex-runs/2026-05-25-experiment2-two-convex-spatial-resolution.md`

## Reason for each change
- Added a dedicated Experiment2 folder and duplicated the base `2Curves_NoAwaitCompare` scene so production scenes/scripts remain untouched.
- Added Experiment2-local geometry, plane, curve, finger, and AUTD controllers so participant response keys do not collide with the original 2Curves debug controls.
- Preserved the base two-curve tactile rendering path with `SampleIndex`, `SpatialUniform`, `NoAwaitFireAndForget`, and no repeated `Static(255)` sends during each loop by default.
- Added a trial manager that runs Position and Strength methods only, logs legacy labels `CPC` and `CSC`, and implements `AscendingUntilTwo` and `OneUpOneDownStaircase`.
- Added a runtime UI with participant mode masking scene visuals and hiding method, distance, and debug values, plus an experimenter mode with method, radius, height, current distance, protocol, reversals, recent responses, threshold estimate, AUTD output state, and finger/focus values.
- Added per-trial and per-condition summary CSV logging under `_outputs/experiment2-two-convex-spatial-resolution`.
- Disabled the duplicated scene's legacy canvas and old AUTD runtime overlay so the participant view starts blind to condition/debug information.

## Manual verification steps in Unity
1. Open `Assets/Scenes/Experiment2/Experiment2_TwoConvexSpatialResolution.unity`.
2. Enter Play Mode and confirm no production scene/script assets are modified by Unity import.
3. In participant view, confirm only trial instructions appear over the mask: Space to start, `1` for One surface, `2` for Two surfaces, Enter to confirm.
4. Press Tab to switch to experimenter view and confirm method, `r`, `h`, distance, protocol, reversal count, recent responses, threshold estimate, AUTD state, finger/focus values, and log paths are visible.
5. For `AscendingUntilTwo`, answer One at 0 mm and confirm the next trial distance increases by 2 mm; answer Two and confirm the condition summary threshold equals that first Two distance.
6. For `OneUpOneDownStaircase`, confirm One increases distance, Two decreases distance, reversals are marked when response direction changes, and the final threshold is the mean of reversals excluding the first after 7 reversals.
7. Confirm per-trial and summary CSV files appear in `_outputs/experiment2-two-convex-spatial-resolution`.

## Send-call-rate estimate
- Default LM settings are `Frequency = 5 Hz` and `PointsPerCycle = 100`, so active in-range trials request about `5 * 100 = 500` focus enqueue attempts per second.
- `NoAwaitFireAndForget` is the default send mode.
- `Static(255)` is sent only when transitioning into active in-range output unless `resendStaticEveryLoop` is explicitly enabled in the inspector.
- `Static(0)` is sent when a trial ends, output goes inactive, or the focus goes out of range.

## Verification performed
- Checked Experiment2 scene script GUIDs point to the new Experiment2-local scripts.
- Checked old 2Curves NoAwaitCompare script GUIDs are not referenced by the duplicated Experiment2 scene.
- Confirmed the duplicated scene has `showRuntimeInfo: 0` for the AUTD controller and the legacy canvas is inactive.
- Attempted `dotnet build BumpySurface-v29.sln`, but this environment has no .NET SDK installed.

## Remaining uncertainty
- Unity import/play-mode compilation was not run because doing so would modify `Library`/`Logs`, which are excluded by the project instructions.
- AUTD hardware behavior and TwinCAT runtime connectivity still need physical verification in Unity with the actual device stack.
