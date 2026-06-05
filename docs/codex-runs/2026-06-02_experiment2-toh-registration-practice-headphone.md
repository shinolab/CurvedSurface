# Experiment2_ToH Registration Practice Headphone

## Summary

Implemented the Experiment2_ToH registration, three-trial practice flow, practice-only participant two-view UI, headphone instruction, main experiment instruction, progress/finished text polish, and CSV metadata additions.

The main staircase starts only after the main instruction. Practice trials use separate WTheta conditions and do not advance the 16 main tracks.

## Edited files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHCondition.cs`
  - Added trial states for registration, practice instruction/stimulus/finished, headphone instruction, and main experiment instruction.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - Reworked startup flow into Registration -> Practice -> HeadphoneInstruction -> MainExperimentInstruction -> TrialReady.
  - Added three practice conditions and practice CSV logging.
  - Delayed main 16-track staircase initialization until main start.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs`
  - Added runtime TMP registration inputs for participant number, sessionId, and randomSeed.
  - Added practice instruction text, practice selected response text, headphone/main instruction text, top-aligned main progress, and finished text.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHSceneLayoutController.cs`
  - Added registration camera-off layout and practice participant left-side virtual-camera layout.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHLogger.cs`
  - Added CSV metadata fields: participantId, sessionId, randomSeed, practiceMode, trialPhase, practiceIndex, practiceExpectedResponse.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHManager2C2D.cs`
  - W max remains widened to 15 mm so practice W=15 mm is representable.
- `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity`
  - Serialized `widthMaxMm: 15` is retained.

## Experiment1 references checked

- `Experiment1TrialManager.cs`
  - Registration starts at Play and advances with Space only.
  - Practice is separated from main trial generation.
  - HeadphoneInstruction and MainExperimentReady are explicit states.
- `Experiment1UIController.cs`
  - Runtime TMP_InputField registration UI.
  - `P001` formatting from participant number.
  - Registration error text and instruction/main text display pattern.
- `Experiment1SceneLayoutController.cs`
  - Registration camera-off layout.
  - Practice participant layout with preview visible only in practice participant mode.
- `Experiment1Logger.cs`
  - participantId/sessionId/randomSeed-style metadata pattern.

## Registration flow

- Play starts at `ParticipantRegistration`.
- Registration UI fields:
  - Participant number, default `1`.
  - Session ID, default `S001`.
  - Random Seed, blank by default.
- Participant number formatting:
  - `1 -> P001`
  - `2 -> P002`
  - `12 -> P012`
  - `101 -> P101`
- Blank randomSeed uses participant number.
- Invalid or empty participant number blocks start and shows:
  - `Please enter a valid participant number.`

## Practice two-view participant UI

- Practice participant view only:
  - Left side: `CameraVirtual` with virtual bump and linked finger preview.
  - Right side: instruction, response instructions, and selected response.
- Main participant view keeps the virtual/real camera hidden via culling mask and shows text only.
- Experimenter view keeps the existing debug/visual layout and includes practice index, condition, expected response, state, selection, and AUTD/debug values.

## Practice flow

- `PracticeInstruction` has no stimulus.
- `[S] / Space / Keypad0` starts `PracticeStimulus`.
- Practice stimulus uses:
  - `1 / Keypad6 = One`
  - `2 / Keypad9 = Two`
  - `Enter / KeypadEnter = Confirm`
- Practice confirm logs a practice row and advances to the next practice instruction.
- Practice does not call `Experiment2ToHTrack.ApplyResponse` and does not advance main staircase tracks.
- After Practice 3, the UI shows:
  - `Practice finished.`
  - `Press [S] to continue.`

## Practice conditions

- Practice 1:
  - Method = Position
  - W = 15 mm
  - theta = pi/4
  - distance = 24 mm
  - expected = Two
- Practice 2:
  - Method = Position
  - W = 15 mm
  - theta = pi/4
  - distance = 0 mm
  - expected = One
- Practice 3:
  - Method = Position
  - W = 15 mm
  - theta = pi/4
  - distance = 12 mm
  - expected = ambiguous / depends on perception

## Practice instruction text

- Practice 1:
  - `Practice 1 / 3`
  - `In this experiment, one or two bumps will appear.`
  - `This is a practice trial.`
  - `Press [S] to start.`
- Practice 2:
  - `Practice 2 / 3`
  - `The distance between the bumps will change.`
  - `Sometimes the bumps overlap like this.`
  - `Press [S] to start.`
- Practice 3:
  - `Practice 3 / 3`
  - `Sometimes the bumps may overlap slightly.`
  - `Even if they overlap, if you feel two bumps, choose [2].`
  - `Press [S] to start.`

## Headphone instruction

Participant text:

```text
Please put on the headphones.

Ask the experimenter to adjust the volume.

Press [S] when you are ready.
```

Stimulus is off on entry.

## Main experiment instruction

Participant text:

```text
Main experiment

From now on, the bump and finger visualization will not be shown.

The exact number of trials is not shown.
The progress bar shows the approximate progress.

For each trial, move your finger left and right about 3 strokes.

Please do not spend too long deciding.
If you are unsure, choose the answer that feels closer.

Press [S] to start the main experiment.
```

Main start initializes the 16 tracks, resets currentStage to 0, selects a track, keeps/opens CSV logging as needed, and enters `TrialReady`.

## UI polish

- Main progress text is top-aligned in the participant view.
- Practice shows `Practice 1 / 3` style text instead of the main progress bar.
- Finished text is:

```text
Experiment finished.
Please call the experimenter.
```

## CSV metadata

The CSV header now starts with:

```text
participantId,sessionId,randomSeed,practiceMode,trialPhase,practiceIndex,practiceExpectedResponse
```

Practice rows use:

- `practiceMode = 1`
- `trialPhase = Practice`
- `practiceIndex = 1..3`
- `practiceExpectedResponse = Two / One / ambiguous / depends on perception`

Main rows use:

- `practiceMode = 0`
- `trialPhase = Main`

## What was not changed

- NoAwait lockless focus send implementation.
- `SendStaticSafely` lockless/static behavior.
- `openAutdOnStart=true`.
- WTheta haptic geometry.
- Position/Strength method geometry.
- Curve/Plane/Finger visual scripts.
- 1-up 1-down update rule.
- Reversal definition.
- Endpoint censoring two-confirm rule.
- Stage-synchronized interleaving selection core.
- Finished transition condition.
- Response key mapping.
- Manual method/theta/distance controls disabled.
- O manual AUTD open disabled.

## Verification

- Unity batch compile completed with exit code 0.
- Log checked: no `error CS`, compilation failed, exception, or NullReferenceException matches.
- Scene YAML checked: no `m_Script: {fileID: 0}` Missing Script pattern in `Experiment2_ToH.unity`.
- `openAutdOnStart: 1` remains serialized in `Experiment2_ToH.unity`.
- NoAwait runtime description and `SendLockUsedInNoAwait => false` remain in `AUTDController2C2D_Experiment2ToH.cs`.
- `sendMode: 1` remains serialized for NoAwaitFireAndForget.
- Existing warnings in unrelated scenes remain: nullable/async warnings from TrackingAM, Simple12AUTDs, FixedLM, SimpleSTM.

## Manual check procedure

1. Open `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity`.
2. Press Play and confirm the registration UI appears.
3. Verify S, Keypad0, and Enter do not leave registration; Space does.
4. Enter participant numbers 1, 2, 12, and 101 in separate runs and verify P001/P002/P012/P101 in experimenter debug/CSV.
5. Confirm invalid participant number shows `Please enter a valid participant number.`
6. During Practice 1-3, verify the participant view is split: left virtual bump/finger preview, right instruction text.
7. Confirm Practice conditions are 24 mm, 0 mm, and 12 mm with W=15 mm and theta=pi/4.
8. Confirm 1/Keypad6, 2/Keypad9, and Enter/KeypadEnter work in practice and main.
9. Confirm practice rows have `practiceMode=1` and main track counts do not advance during practice.
10. After practice, verify Headphone instruction appears with stimulus off.
11. Verify Main instruction mentions hidden visualization, approximate progress, about 3 strokes, and quick decisions.
12. Start main and confirm participant view no longer shows bump/finger visualization.
13. Confirm the progress display is at the top and finished text says `Please call the experimenter.`

## Remaining uncertainty

- Unity GUI Play-mode interaction was not executed in this non-interactive run.
- AUTD hardware/TwinCAT output was not verified.
- The CSV logger was compile-verified, but full row output should be checked during GUI Play.
- Send-call-rate estimate remains the configured enqueue target: 5 Hz cycle * 100 points/cycle = 500 points/s. This is a C# enqueue target, not a guaranteed physical update rate.

## Next phase

- Run Unity GUI Play-mode checks with experimenter/participant display switching.
- Confirm CSV rows for three practice trials plus first main trial.
- Verify AUTD inactive gates during registration, instruction, finished, and aborted states on hardware.
- Continue with any remaining production UI refinements only after the flow is manually confirmed.
