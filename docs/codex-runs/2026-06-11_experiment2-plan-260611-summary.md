# Experiment2 Plan 260611 Summary Document

## Edited files

- `G:/マイドライブ/Research/conference/ToH2026/Plan/Expt2/Expt2-Plan-260611.md`

## Reason for each change

- Created a new full Experiment 2 plan in the same numbered style as `Expt2-Plan-260606.md`.
- Incorporated the main design changes from `Expt2-PlanBeforeImplement-260610.md`: Position-only, 4 theta conditions, condition-by-condition progression, double staircase within each condition, 6 reversals, and `2 -> 1 -> 0.5 mm` step schedule.
- Reflected later implementation decisions: fixed tempo guide without scale bar, 30 mm movement range, 40 mm/s speed, updated Practice/UI wording, numeric selected-response display, Undo row identifiers, and Resume-safe row ID continuation.

## Verification performed

- Confirmed the new file exists.
- Confirmed the document has the same broad 28-section structure as the 260606 plan.
- Confirmed key terms are present: `Position-only`, `25°`, `45°`, `65°`, `85°`, fixed tempo guide, `undoTargetTrialRowId`, `nextTrialRowId`, `Selected: 1`, and `Selected: 2`.

## Manual verification steps

1. Open `G:/マイドライブ/Research/conference/ToH2026/Plan/Expt2/Expt2-Plan-260611.md`.
2. Compare section flow with `Expt2-Plan-260606.md`.
3. Confirm that outdated 3 theta / 2 method assumptions are replaced by Position-only 4 theta assumptions.
4. Confirm that tempo guide, Undo, Resume, Practice, and CSV sections match the latest implementation decisions.

## Send-call-rate estimate

- No Unity runtime code or AUTD send logic was changed in this task.
- The plan documents the existing estimate: `Frequency=5`, `PointsPerCycle=100`, approximately `500` requested/enqueued points per second while stimulus is active.

## Remaining uncertainty

- This was a document consolidation task. The generated plan should still be reviewed by the experimenter for wording preference and any study-design nuance that is not represented in the implementation files.
