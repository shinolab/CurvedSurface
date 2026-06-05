# AGENTS.md

## Project scope
This repository is a Unity project for airborne ultrasound haptics experiments.
Work from the repository root.

## Safety rules
- Never modify package versions or ProjectSettings unless explicitly requested.
- Never delete, rename, or move existing scenes, scripts, prefabs, or meta files unless explicitly requested.
- Do not edit Library, Temp, Logs, obj, or UserSettings.
- Prefer duplicating scenes/scripts for diagnostics or new experiments instead of overwriting working scenes.
- Keep changes minimal and localized.
- Assume Unity is closed while editing serialized assets.

## Scene creation policy
- New diagnostic or experimental scenes should be added under Assets/Scenes/.
- Prefer creating a dedicated subfolder per experiment or investigation.
- Do not overwrite an existing production scene unless explicitly requested.
- When the target folder is not specified, propose the new folder path first in the plan.

## Output paths
- Codex run reports go under: docs/codex-runs/
- Runtime outputs and logs go under: _outputs/

## Task style
- Plan first, then implement.
- No unrelated refactor.
- Do not touch TwinCAT link type unless explicitly requested.

## Reporting
At the end of the task:
1. Print a final report in the Codex reply.
2. Also write a markdown report under docs/codex-runs/

The report must include:
- edited files
- reason for each change
- manual verification steps in Unity
- send-call-rate estimate when relevant
- remaining uncertainty