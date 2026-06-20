# Restore Current CurvedSurface To 260421_v29

Date: 2026-06-20

## Summary

Committed the current recoverable Unity project contents in the inner `CurvedSurface` repository to the existing `260421_v29` branch so another PC can restore the same working state from GitHub.

## Edited Files

- `Assets/Scenes/1Curve/WTheta/` files: preserved current WTheta tuning scene and manager updates.
- `Assets/Scenes/2Curves/WTheta/` files: preserved current WTheta scene updates.
- `Assets/Scenes/Experiment1_OneCurveCurvature/` files: preserved current reference-curve and layout behavior.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/` files: preserved current staircase, position-guide, tuning, W-matched arc, and supporting UI/controller changes.
- `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/` files: added the curvature double-staircase experiment scene and scripts.
- `Assets/Scenes/Experiment2_ToH/` files: preserved current ToH condition, logging, randomization, trial, layout, and UI behavior.
- `Assets/Scenes/Experiment2_ToH_3Theta/` and `Assets/Scenes/Experiment2_ToH_4Theta*` files: added the position-only and double-staircase experiment scenes and scripts.
- `Assets/Scenes/AcousticFieldMeasurement_StaticFocus/` and `Assets/Scripts/AcousticFieldMeasurement/` files: added the static-focus acoustic-field measurement scene and controller.
- `Assets/StreamingAssets/` experiment CSV and validation files: preserved generated randomization inputs needed by the experiment scenes.
- `scripts/` randomization generation scripts: added/updated helpers for regenerating experiment randomization files.
- `docs/codex-runs/` reports: preserved Codex run notes needed to understand the staged experiment state.

## Reason For Each Change

- Unity scenes and scripts were committed so the current local experiment implementations can be opened and run after cloning on another PC.
- StreamingAssets CSV/report files were committed because the experiment scenes load these runtime inputs directly.
- Randomization scripts were committed so future randomization tables can be regenerated consistently.
- Codex reports were committed to preserve implementation history and operational context.
- `ProjectSettings` was intentionally not staged because the visible diff was only local line-ending noise and repository policy says not to modify ProjectSettings unless explicitly requested.

## Manual Verification Steps In Unity

1. On another PC, clone `https://github.com/shinolab/CurvedSurface.git` and checkout `260421_v29`.
2. Open the project with the Unity version listed in `ProjectSettings/ProjectVersion.txt`.
3. Let Unity regenerate `Library/` and compile scripts.
4. Confirm the Console has no compile errors.
5. Open representative scenes:
   - `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase.unity`
   - `Assets/Scenes/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase/Experiment1_OneCurveCurvature_CurvatureDoubleStaircase.unity`
   - `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2_ToH_4Theta_DoubleStaircase.unity`
   - `Assets/Scenes/Experiment2_ToH_4Theta_2Width_DoubleStaircase/Experiment2_ToH_4Theta_2Width_DoubleStaircase.unity`
   - `Assets/Scenes/AcousticFieldMeasurement_StaticFocus/AcousticFieldMeasurement_StaticFocus.unity`
6. Enter Play Mode for each target scene and confirm expected UI, CSV loading, and output-log behavior.
7. For AUTD hardware scenes, verify device connection and stimulus output with the intended lab setup before collecting data.

## Send-Call-Rate Estimate

No new runtime send loop was edited in this commit. Existing scene-specific rates should be rechecked in Unity Profiler or the scene debug UI when hardware is connected.

## Remaining Uncertainty

- Unity was not launched during this Git archival task, so compile and scene-load verification remain manual.
- `ProjectSettings` had local line-ending-only modifications left unstaged; if a future Unity import reveals a required setting change, commit that separately with an explicit reason.
