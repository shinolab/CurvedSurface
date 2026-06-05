# Experiment1 Staircase Step4 Key Display / Input Fix

## Summary

Applied the requested minor key-display/input adjustments after Step4 resume validation.

Unity batchmode script compilation completed successfully:

```text
_outputs/unity-compile-experiment1-staircase-step4-key-display-input-fix.log
```

## What Was Kept

- C/F response keys and mapping
- Enter confirmation
- T view toggle
- Space registration confirmation
- Esc cancel/abort behavior
- NoAwait500Hz
- LatestOnlySingleSender
- staircase logic
- resume snapshot schema
- CSV schema/header

## What Was Changed

- ResumeConfirmation now displays `Press [Space] to resume.` and resumes with Space.
- BreakInstruction now displays `Press [Space] when you are ready to continue.` and resumes with Space.
- PracticeInstruction, HeadphoneInstruction, MainExperimentInstruction, and TrialReady now display `[S]` to participants.
- Those non-break/non-resume start/progress screens still use Keypad0 as the actual Unity input.
- Experimenter debug controls text now states the distinction: Keypad0 is the actual start/progression key for participant-labeled `[S]`; Resume/Break use Space.

## Edited Files

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseTrialManager.cs`
  - Split Resume/Break input from general progression input and updated generated instruction/debug text.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseUIController.cs`
  - Updated participant-facing text for `[S]` labels and Space resume/break prompts.
- `docs/codex-runs/2026-06-04_experiment1-staircase-step4-key-display-input-fix.md`
  - This run report.

## Manual Verification Steps

1. Start normally and confirm registration still uses Space.
2. Confirm PracticeInstruction shows `[S]`, but only Keypad0 starts practice by default.
3. Confirm HeadphoneInstruction, MainExperimentInstruction, and TrialReady show `[S]`, but Keypad0 advances/starts.
4. Resume from a snapshot and confirm ResumeConfirmation shows Space and resumes only with Space.
5. Reach BreakInstruction and confirm it shows Space and resumes only with Space.
6. Confirm C/F, Enter, T, Esc, Undo, CSV rows, and resume snapshot behavior remain unchanged.

## Send-Call-Rate Estimate

No AUTD or send-loop code was changed. The scene still serializes NoAwait500Hz / LatestOnlySingleSender settings:

```text
noAwaitBackend: 1
Frequency: 5
PointsPerCycle: 100
```

Expected requested point/send cadence remains 5 Hz x 100 points = 500 points/s.

## Remaining Uncertainty

- I verified script compilation in Unity batchmode, but did not run an interactive Play Mode pass with the taped keypad.
- Existing unrelated compile warnings remain in other scenes/scripts.
