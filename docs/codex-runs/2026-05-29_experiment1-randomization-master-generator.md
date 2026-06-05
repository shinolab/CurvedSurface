# Experiment1 Randomization Master Generator

## Summary

- Date: 2026-05-29
- Task: Create a Unity Editor utility that generates and validates fixed trial orders for Experiment1 P001-P020.
- Unity menu: `Tools/Experiment1/Generate Randomization Master`
- Script path: `Assets/Experiment1/Randomization/GenerateExperiment1Randomization.cs`
- CSV output: `Assets/StreamingAssets/Experiment1/randomization_master.csv`
- Validation report output: `Assets/StreamingAssets/Experiment1/randomization_validation_report.md`
- Base seed: `260601000`
- Participant seeds: `260601001` through `260601020`
- Candidate count per participant: `20000`
- Local generation elapsed time: approximately `36.23` seconds

## Edited Files

- `Assets/Experiment1/Randomization/GenerateExperiment1Randomization.cs`
  - Adds the Editor utility and `MenuItem` entry.
  - Generates P001-P020 randomization rows with fixed condition IDs, tactile condition IDs, pair order labels, and theta radians.
  - Validates hard constraints before writing CSV output.
  - Writes a markdown validation report with participant-level and across-participant summaries.
- `Assets/Experiment1.meta`
  - Unity metadata for the new Experiment1 asset folder.
- `Assets/Experiment1/Randomization.meta`
  - Unity metadata for the new randomization folder.
- `Assets/Experiment1/Randomization/GenerateExperiment1Randomization.cs.meta`
  - Unity metadata for the new generator script.
- `Assets/StreamingAssets.meta`
  - Unity metadata for the generated StreamingAssets folder.
- `Assets/StreamingAssets/Experiment1.meta`
  - Unity metadata for the generated Experiment1 StreamingAssets folder.
- `Assets/StreamingAssets/Experiment1/randomization_master.csv`
  - Generated fixed trial-order CSV.
- `Assets/StreamingAssets/Experiment1/randomization_master.csv.meta`
  - Unity metadata for the generated CSV.
- `Assets/StreamingAssets/Experiment1/randomization_validation_report.md`
  - Generated validation report.
- `Assets/StreamingAssets/Experiment1/randomization_validation_report.md.meta`
  - Unity metadata for the generated validation report.

## Reason For Changes

- Added only a standalone randomization generator and its generated outputs.
- Did not change Experiment1 trial flow, CSV logger, AUTD control, UI, scenes, ProjectSettings, packages, or TwinCAT link type.
- The script was placed under `Assets/Experiment1/Randomization/` because the existing `Assets/Scenes/Experiment1_OneCurveCurvature/` folder rejected new file creation in this sandbox, and `Assets/Experiment1/Randomization/` was one of the allowed locations in the task.

## Validation Performed

- Compiled the generator with the Unity 2022.3.62f2 bundled Mono C# compiler using minimal UnityEditor/UnityEngine stubs.
- Ran the same public menu entry method through the local harness.
- Generated `960` CSV data rows: `P001-P020 x 48 trials`.
- Confirmed the CSV has `961` lines including the header.
- Confirmed each participant has `48` trials.
- Confirmed each participant has all `48` condition IDs exactly once.
- Confirmed each participant has all `24` tactile condition IDs exactly twice.
- Confirmed each tactile condition has one `LowStart` and one `HighStart` per participant.
- Confirmed minimum Low/High distance is `8` trials.
- Confirmed each tactile condition has `LowFirst = 10` and `HighFirst = 10` across 20 participants.
- Confirmed each condition ID has `firstHalf = 10` and `secondHalf = 10` across 20 participants.
- Confirmed first-trial method counts are `Position = 10`, `Strength = 10`.
- Confirmed validation report warnings are `None`.

## Manual Verification Steps In Unity

1. Open the Unity project.
2. Run `Tools/Experiment1/Generate Randomization Master`.
3. Confirm these files are refreshed or created:
   - `Assets/StreamingAssets/Experiment1/randomization_master.csv`
   - `Assets/StreamingAssets/Experiment1/randomization_validation_report.md`
4. Open the validation report and confirm all hard constraint checks are `Pass`.
5. Confirm the report summary shows `Total rows: 960`.
6. Confirm the tactile pair-order table shows `LowFirst count = 10` and `HighFirst count = 10` for all tactile condition IDs.
7. Confirm the participant table shows `minLowHighDistance >= 8` for all participants.

## Send-Call-Rate Estimate

- Not relevant. This change does not touch AUTD control, runtime trial flow, or any send loop.

## Remaining Uncertainty

- The Unity Editor menu item was compiled and invoked through a local compiler harness, but it was not clicked inside the full Unity Editor UI in this run.
- The generated orders are fixed by `BaseSeed = 260601000`; changing `CandidateCountPerParticipant` or scoring weights will intentionally produce different selected orders.
