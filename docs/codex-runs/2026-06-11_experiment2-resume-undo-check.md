# Experiment2 Resume and Undo Log Check

## Edited files

- `docs/codex-runs/2026-06-11_experiment2-resume-undo-check.md`

## Reason for each change

- Recorded the Resume/Undo verification requested for the supplied Experiment 2 W10/W30 output files.

## Verification performed

- Checked the pre-resume CSV:
  - `8` Trial rows
  - `1` Undo row
- Checked the resume CSV:
  - `1` Resume row
  - `3` Trial rows
- Confirmed the Undo row targets:
  - `undoTargetGlobalTrialIndex = 7`
  - `undoTargetConditionId = W10_T25`
  - `undoTargetTrackStartType = HighStart`
  - `undoTargetTrialRowId = 7`
  - `undoTargetCsvRowIndex = 7`
- Confirmed the retried Trial reused `globalTrialIndex = 7` but received a new `trialRowId = 8`.
- Confirmed the original resume snapshot stored `nextTrialRowId = 9` and `nextCsvRowIndex = 10`.
- Confirmed the resume CSV starts with `rowType = Resume`, `csvRowIndex = 10`, and then Trial rows with `trialRowId = 9, 10, 11`.
- Confirmed the post-resume snapshot updated to `nextTrialRowId = 12` and `nextCsvRowIndex = 14`.
- Confirmed no duplicated `trialRowId` values across the supplied pre-resume and resume CSV Trial rows.
- Extracted participant IDs whose first condition is W=30 mm from the 8-condition randomization CSV.

## Manual verification steps in Unity

1. Start P001 in the 8-condition scene.
2. Confirm several trials, use Undo, and confirm the UI returns to the previous trial state.
3. Stop and resume from the snapshot.
4. Confirm the new resume CSV starts with a Resume row and subsequent Trial rows continue `trialRowId`.
5. Confirm analysis exclusion should use `undoTargetTrialRowId`, not `globalTrialIndex`.

## Send-call-rate estimate

- No runtime code or AUTD logic was changed in this check.
- The existing requested/enqueued point sequence estimate remains approximately `500` points/s while stimulus is active.

## Remaining uncertainty

- This check is based on the supplied CSV/JSON files. It does not replace a fresh Unity Play Mode test after any future code changes.
