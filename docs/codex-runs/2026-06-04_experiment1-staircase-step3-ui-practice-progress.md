# Experiment1 Staircase Step3 UI / Practice / Progress

## Summary

Implemented the Step3 participant-facing flow for `Experiment1_OneCurveCurvature_Staircase`: participant registration, three practice trials, headphone instruction, main experiment instruction, short breaks after Stage 0 and Stage 2, participant/experimenter view polish, and approximate reversal-unit progress.

Unity batchmode script compilation completed successfully with no new compile errors:

```text
_outputs/unity-compile-experiment1-staircase-step3-ui-practice-progress.log
```

The remaining warnings in the compile log are existing warnings from unrelated files (`TrackingAM`, `Simple12AUTDs`, `SimpleSTM`, `FixedLM`).

## What was kept

- NoAwait500Hz
- LatestOnlySingleSender
- AUTD send backend
- W x theta tactile geometry
- Position / Strength tactile generation
- Staircase x update logic
- Step schedule 0.32 -> 0.08 -> 0.02
- targetReversals = 5
- PSE calculation
- Stage-synchronized progression
- randomization_master.csv loader / validator
- C/F response mapping
- Undo / Abort logic
- CSV schema

## What was changed

- Added the requested trial states: ParticipantRegistration, PracticeInstruction, PracticeStimulus, PracticeFinished, HeadphoneInstruction, MainExperimentInstruction, BreakInstruction, TrialReady, StimulusActive, ResponseConfirmed, InterTrial, Finished, Aborted.
- Added participant-number registration for P001-P020 with `sessionId = S001`; Space is the only registration confirmation key.
- Added three practice trials before the main experiment.
- Added headphone and main experiment instruction pages.
- Added short breaks after completing Stage 0 and Stage 2; AUTD stimulus is stopped during breaks and Space resumes.
- Added approximate progress display based on reversal units, shown during main trials, breaks, and finished state.
- Split participant and experimenter views with `T` toggle. Participant view hides debug, condition, stage, track, reversal, PSE, randomization, AUTD, Undo/Esc, and recommended key information. Experimenter view shows detailed progress/debug state.

## Practice Specifications

Practice 1:

```text
Haptics: method = Position, W = 40 mm, theta = pi/2
Visual reference: x = 0, R_display = 25 mm
Practice virtual/contact visualization: theta = pi/4
```

Practice 2:

```text
Haptics: method = Position, W = 20 mm, theta = pi/2
Visual reference: x = 1, R_display = 1000 mm
Practice virtual/contact visualization: theta = pi/4
```

Practice 3:

```text
Haptics: method = Strength, W = 20 mm, theta = pi/2
Visual reference: R_display = 70 mm
x = log(70 / 25) / log(1000 / 25)
Practice virtual/contact visualization: theta = pi/4
```

Practice responses use the same C/F selection and Enter confirmation as the main experiment. Practice does not write main Trial rows, does not update staircase tracks, and does not show correctness feedback.

## Instruction Text

Headphone Instruction:

```text
Please put on the headphones.
Ask the experimenter to adjust the volume.

The contact visualization shown during practice
will not appear in the main experiment.

In the main experiment, please rely on what you feel
and compare it with the screen curve.

Press [S] when you are ready.
```

Main Experiment Instruction:

```text
In the main experiment, there are no correct or incorrect answers.

Please compare the curve you feel with the curve shown on the screen.

The width of the tactile bump may change from trial to trial.
Please do not match the width itself.
Focus only on how strongly curved it feels.

Please do not spend too long deciding.
If you are unsure, choose the answer that feels closer.

Press [S] when you are ready.
```

## Progress Calculation

```text
trackCount = 36
targetReversals = 5
totalProgressUnits = 36 * 5 = 180
Finished track = 5 units
Active track = reversalCount + partialProgress

if reversalCount == 0:
  expectedTrials = FirstReversalExpectedTrials = 5.0
else:
  expectedTrials = LaterReversalExpectedTrials = 3.0

partialProgress = min(MaxPartialReversalProgress, trialsSinceLastReversal / expectedTrials)
MaxPartialReversalProgress = 0.8
filledSegments = round(progressPercent * 20)
```

## Edited Files

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseCondition.cs`
  - Added Step3 states and `TrialsSinceLastReversal` for approximate progress.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseTrialManager.cs`
  - Added registration, practice, instruction, break, progress, and experimenter debug flow while leaving main staircase update/randomization behavior intact.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseUIController.cs`
  - Added registration UI, participant/experimenter layouts, instruction text, short break text, and progress bar display.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase.unity`
  - Serialized Step3 flow/progress defaults in the scene.
- `docs/codex-runs/2026-06-04_experiment1-staircase-step3-ui-practice-progress.md`
  - This run report.

## Send-Call-Rate Estimate

No AUTD send logic was changed. The scene still serializes:

```text
preset: 1
sendMode: 1
noAwaitBackend: 1
Frequency: 5
PointsPerCycle: 100
dropFocusSendsWhenInactive: 1
resendStaticEveryLoop: 0
showRuntimeInfo: 0
enableSendDiagnostics: 0
```

Expected requested point/send cadence remains 5 Hz x 100 points = 500 points/s, using the existing NoAwait500Hz / LatestOnlySingleSender path.

## Manual Verification Steps

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase.unity`.
2. Press Play.
3. Confirm registration appears, enter participant number `1`, and press Space.
4. Verify Practice 1, 2, and 3 instructions and stimuli.
5. During practice, confirm the virtual/contact visualization stays at theta = pi/4 while haptic theta uses pi/2.
6. Verify practice C/F selection shows `Selected: C` or `Selected: F`, Enter advances, and no correctness feedback appears.
7. Verify Headphone Instruction and Main Experiment Instruction text.
8. Start the main experiment with S.
9. Verify participant TrialReady shows only `Press [S] to begin.` and progress.
10. Verify participant StimulusActive shows the short C/F wording and no debug/condition/stage/track/reversal/PSE/randomization/AUTD/recommended-key details.
11. Verify C / Keypad7 logs IncreaseX and F / Keypad4 logs DecreaseX.
12. Verify short breaks appear after Stage 0 and Stage 2, AUTD stimulus is stopped, and Space resumes.
13. Press T and verify experimenter view shows participant/session/seed/state/global trial/stage/stage order/track order/active track/condition/current x/R/curvature/selection/recommended key/step/reversal/track state/finish/progress/CSV path/AUTD/noAwaitBackend.
14. Verify CSV contains main Trial rows only for the main experiment and practice is not mixed into Trial rows.

## Remaining Uncertainty

- I verified script compilation in Unity batchmode, but did not run an interactive Play Mode session with hardware connected.
- The practice preview theta = pi/4 relies on the existing `Experiment1SceneLayoutController` practice participant layout override that is already used by `Experiment1_OneCurveCurvature`.
- Existing unrelated compile warnings remain in other scenes/scripts and were not changed.
