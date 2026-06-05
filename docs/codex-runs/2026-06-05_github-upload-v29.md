# GitHub upload for BumpySurface-v29

Date: 2026-06-05
Repository: https://github.com/shinolab/CurvedSurface
Branch: 260421_v29
Unity version: 2022.3.62f2

## Edited files

- `.gitignore`
  - Added `.codex/` so local Codex runtime configuration is not uploaded.
- `docs/codex-runs/2026-06-05_github-upload-v29.md`
  - Added this upload/recovery report.
- Existing modified project files included in the upload:
  - `AGENTS.md`
  - `Assets/Scenes/1Curve/Manager1C2D.cs`
  - `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset`
- New project content included in the upload:
  - `Assets/Experiment1/`
  - `Assets/Scenes/1Curve/Diagnostic/`
  - `Assets/Scenes/1Curve/LegacySyncBaseline/`
  - `Assets/Scenes/1Curve/NoAwaitCompare/`
  - `Assets/Scenes/1Curve/WTheta/`
  - `Assets/Scenes/2Curves/`
  - `Assets/Scenes/Experiment1_OneCurveCurvature/`
  - `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/`
  - `Assets/Scenes/Experiment2/`
  - `Assets/Scenes/Experiment2_ToH/`
  - `Assets/Scenes/Experiment2_ToH_3Theta/`
  - `Assets/Scenes/Experiment2_ToH_Retest/`
  - `Assets/StreamingAssets/`
  - `docs/codex-runs/`
  - `scripts/`

## Reason for each change

- `.gitignore`: keeps machine-local Codex settings out of Git while preserving Unity source assets, scenes, scripts, and `.meta` files.
- Project content upload: stores the current BumpySurface-v29 assets and experiment scenes on the existing `260421_v29` branch so the project can be cloned on another PC.
- Codex report: records what was uploaded and how to verify the restored project.

## Verification performed without Unity

- Confirmed local branch is `260421_v29` and tracks `origin/260421_v29`.
- Confirmed remote is `https://github.com/shinolab/CurvedSurface.git`.
- Ran `git fetch origin 260421_v29` before staging to confirm the remote branch was reachable.
- Confirmed `.codex/`, `_outputs/`, `Library/`, `Logs/`, `UserSettings/`, `obj/`, generated solution/project files, and zip archives are ignored.
- Checked for oversized files outside ignored folders; no files near GitHub's 100 MB file limit were found.
- Ran `git diff --check` before staging the existing modified tracked files; only line-ending warnings were reported.
- Ran `git diff --cached --check` after staging all Unity assets; it reports many trailing-whitespace warnings in Unity-generated `.unity` and `.meta` YAML fields such as empty `m_Name`, `userData`, and `assetBundleName`. These were left unchanged to avoid rewriting serialized Unity assets during an upload-only task.

## Manual verification steps in Unity

1. On another PC, clone the repository and check out `260421_v29`.
2. Open the cloned folder with Unity `2022.3.62f2` or the closest installed 2022.3 LTS version.
3. Let Unity regenerate `Library/` and project files.
4. Open representative scenes:
   - `Assets/Scenes/1Curve/1Curve.unity`
   - `Assets/Scenes/1Curve/WTheta/1Curve_WTheta.unity`
   - `Assets/Scenes/2Curves/WTheta/2Curves_WTheta.unity`
   - `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`
   - `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase.unity`
   - `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_3Theta.unity`
5. Check the Unity Console for missing script, missing prefab/material, or compile errors.
6. Confirm required randomization CSV files load from `Assets/StreamingAssets/`.
7. If hardware is attached, run a short no-participant smoke test for the AUTD send path before real experiments.

## Send-call-rate estimate

Not directly measured in this upload task. Existing scene reports in `docs/codex-runs/` contain prior send-rate and no-await timing notes where relevant.

## Remaining uncertainty

- Unity was not opened during this task, so scene loading and C# compilation should still be verified manually in Unity.
- GitHub CLI `gh` is not installed on this PC; direct `git push` was used/planned instead of opening a pull request.
- Local ignored runtime outputs under `_outputs/` and Unity-generated folders are intentionally not recoverable from GitHub.
