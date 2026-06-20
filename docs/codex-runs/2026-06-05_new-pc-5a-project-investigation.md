# New PC 5-A Project Investigation

Date: 2026-06-05
Target project root: `D:\somei\unity\AUTDv29-CurveSurfaces\CurvedSurface`
Repository: `https://github.com/shinolab/CurvedSurface.git`
Branch: `260421_v29`
Head: `265a235 Update GitHub upload report`

## Edited files

- `docs/codex-runs/2026-06-05_new-pc-5a-project-investigation.md`
  - Added this investigation report only.

No package versions, ProjectSettings, scenes, scripts, or TwinCAT link code were modified.

## Repository and clone notes

- The clean clone is the nested folder: `D:\somei\unity\AUTDv29-CurveSurfaces\CurvedSurface`.
- The outer folder `D:\somei\unity\AUTDv29-CurveSurfaces` also contains a Git repo and now sees `CurvedSurface/` as an untracked nested clone.
- For the next Unity step, open the nested clean project root above, not the outer folder, unless the folder layout is intentionally cleaned up first.
- The nested clone is shallow (`git rev-parse --is-shallow-repository` returned `true`). This is fine for running the Unity project, but full Git history would require `git fetch --unshallow`.

## Unity and packages

- `ProjectSettings/ProjectVersion.txt` requires Unity `2022.3.62f2`.
- Installed editors found under `C:\Program Files\Unity\Hub\Editor`:
  - `2022.3.11f1`
  - `2022.3.62f3`
- `2022.3.62f2` was not found at the standard Unity Hub path. Opening with `2022.3.62f3` may show a version mismatch prompt.
- `Library/` and `Logs/` do not exist yet in the nested clone, so Unity has not imported the project there yet.
- `Packages/manifest.json` pins `com.shinolab.autd3` to `https://github.com/shinolab/AUTD3Sharp.git#upm/v29.0.0`.
- `Packages/packages-lock.json` locks `com.shinolab.autd3` at hash `459b6278d7b483dc6fe05042498f1a094b5c4563`.
- No `.asmdef`, `.dll`, `.csproj`, or `.sln` files are present in the repository; Unity will generate project files on import.

## Scenes and data

- `ProjectSettings/EditorBuildSettings.asset` has an empty scene list, so scenes must be opened directly from the Project window.
- Main experiment scenes to check first:
  - `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`
  - `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase.unity`
  - `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity`
  - `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_3Theta.unity`
  - `Assets/Scenes/Experiment2_ToH_Retest/Experiment2_ToH_Retest.unity`
- Required randomization CSV files are present:
  - `Assets/StreamingAssets/Experiment1/randomization_master.csv`
  - `Assets/StreamingAssets/Experiment1_Staircase/randomization_master.csv`
  - `Assets/StreamingAssets/Experiment2_ToH/randomization_master.csv`
  - `Assets/StreamingAssets/Experiment2_ToH_3Theta/randomization_master.csv`
- Runtime logs are expected under `_outputs/...` folders; those outputs are intentionally ignored by Git.

## AUTD and TwinCAT connection findings

- Active experiment controllers use `Controller.Open(devices, new AUTD3Sharp.Link.TwinCAT())`.
- `AUTD3Device` objects are collected from the scene and ordered by their `ID` field before opening the controller.
- `AUTD3Sharp.Link.Simulator(127.0.0.1:8080)` appears only in the sample simple scene/code, not in the main experiment controllers.
- SOEM references are only in archived reference docs, not active experiment scene code.
- `Experiment1_OneCurveCurvature` and `Experiment1_OneCurveCurvature_Staircase` use `AUTDController1C2D_Experiment1`, which opens TwinCAT in `Awake()`.
- `Experiment2_ToH`, `Experiment2_ToH_3Theta`, and `Experiment2_ToH_Retest` use `AUTDController2C2D_Experiment2ToH` with `openAutdOnStart = true`.
- The ToH controller has manual `O` open support in code, but the scenes currently serialize `enableManualDebugControls = false`, so keyboard manual open is disabled by default.
- Current high-rate settings in the main experiment scenes are generally `sendMode = NoAwaitFireAndForget`, `Frequency = 5`, `PointsPerCycle = 100`, `LMRadius = 0.003`, giving a requested point rate of about 500 Hz.
- The newer Experiment1 and Experiment2_ToH controllers default to `LatestOnlySingleSender`, which avoids accumulating many simultaneous focus-send tasks.

## Expected first-open risks

- Unity Package Manager must be able to fetch the Git package from GitHub. If import fails before C# compile, check Git/network/package-manager logs first.
- Since the exact `2022.3.62f2` editor was not found, opening with `2022.3.62f3` should be treated as a minor version mismatch until Console is checked.
- If Play Mode is entered before AUTD3 Server/TwinCAT/network setup is ready, auto-open controllers may log AUTD/TwinCAT open failures. That would be expected at this stage and should be separated from compile/import errors.
- Because build settings contain no scenes, an empty build scene list is not itself an error.

## Manual verification steps in Unity

1. In Unity Hub, open `D:\somei\unity\AUTDv29-CurveSurfaces\CurvedSurface`.
2. Use Unity `2022.3.62f2` if available; otherwise note the `2022.3.62f3` version mismatch before proceeding.
3. Let Unity finish importing packages and regenerating `Library/`.
4. Check Console before opening any experiment scene.
5. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase.unity` and check for missing scripts or compile errors.
6. Open `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_3Theta.unity` and check for missing scripts or compile errors.
7. Do not use Play Mode for AUTD output until AUTD3 Server, TwinCAT, real-time Ethernet driver, and `AUTD.xml` setup are ready.

## Send-call-rate estimate

- The main no-await experiment defaults are `Frequency = 5` and `PointsPerCycle = 100`.
- Requested point rate is therefore about `5 * 100 = 500 focus points/s` while stimulus is active.
- Actual loop/enqueue/send success rates still require Unity Play Mode and real AUTD/TwinCAT verification.

## Remaining uncertainty

- Unity was not opened during this investigation, so package import, compile, scene deserialization, and Console errors remain unverified.
- AUTD3 Server v29.0.0, TwinCAT 3.1, real-time Ethernet driver, and `AUTD.xml` setup were not checked yet.
- Hardware output and timing were not tested.
