# Experiment2_ToH Staircase Core

## Summary

Implemented the Phase 3 staircase core for `Experiment2_ToH` without changing the WTheta haptic geometry, the NoAwait send path, the old Experiment2 scene, Experiment1, or `2Curves/WTheta`.

The new core creates 8 tactile conditions and 16 staircase tracks:

- W = 10 mm
- theta_max = pi/8, pi/4, 3pi/8, pi/2
- method = Position, Strength
- each condition has LowStart at 0 mm and HighStart at 48 mm

The selected track is applied to `Experiment2ToHManager2C2D` as method, thetaMaxRad, distanceMm, and W = 10 mm so the current visual and haptic condition follows the debug staircase.

## UI text fixes

- Participant view no longer shows `Current View: Participant`.
- Experimenter view keeps a view label: `Current View: Experimenter`.
- Participant instruction text now shows `[S]` instead of `[Space]`.
- Runtime input still accepts `S`, `Space`, and `Keypad0` for the smoke-test stimulus toggle.

## Edited files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHCondition.cs`
  - Added staircase enums, track data model, default track factory, 1-up 1-down update, reversal recording, threshold calculation, and endpoint censoring.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
  - Added 16-track initialization, stage-synchronized interleaving, F1/F2 debug responses, selected-track application to the manager, and experimenter debug text.
- `Assets/Scenes/Experiment2_ToH/Experiment2ToHUIController.cs`
  - Hid the participant view label and changed participant key text from `[Space]` to `[S]`.
- `docs/codex-runs/2026-06-01_experiment2-toh-staircase-core.md`
  - This run report.

## Track data model

Added these enums:

- `Experiment2ToHResponse`
- `Experiment2ToHStartType`
- `Experiment2ToHTrackState`
- `Experiment2ToHFinishReason`
- `Experiment2ToHDirection`

Each `Experiment2ToHTrack` stores:

- trackId, conditionId, method, thetaMaxRad, thetaMaxDeg, startType
- currentDistanceMm, currentStepMm, dMinMm, dMaxMm
- lastResponse, lastDirection, currentDirection
- reversalCount, reversalDistances, trialCountInTrack, trialCountInStage
- boundaryWarningCount, trackState, finishReason
- trackThresholdMm, trackThresholdSourceReversals

## Staircase update rule

Implemented 1-up 1-down:

- response `One` -> `Increase` -> distance increases
- response `Two` -> `Decrease` -> distance decreases
- next distance is clamped to 0-48 mm

Step schedule:

- reversalCount = 0 -> 8 mm
- reversalCount = 1 -> 4 mm
- reversalCount >= 2 -> 2 mm

## Reversal detection

A reversal is recorded when the response direction changes from the previous non-`None` direction.

The reversal distance is the distance presented on that trial, before calculating the next distance. Normal finish occurs at 5 reversals:

- trackState = `NormalFinished`
- finishReason = `NormalReversalsReached`
- trackThresholdMm = mean of reversal distances 3, 4, and 5
- trackThresholdSourceReversals = `r3;r4;r5`

## Endpoint censoring

Endpoint confirmation is implemented with a 2-confirm rule:

- d = 0 mm and response `Two`
  - first time: boundary warning, track remains active, distance stays 0 mm
  - second time: `CensoredLow`, threshold is NaN
- d = 48 mm and response `One`
  - first time: boundary warning, track remains active, distance stays 48 mm
  - second time: `CensoredHigh`, threshold is NaN

If the expected response occurs during a warning state, `boundaryWarningCount` is reset and the normal staircase update resumes. Boundary warning responses do not update `lastDirection`, which avoids creating a false reversal from an unadvanced confirmation trial.

## Stage-synchronized interleaving

Implemented 5 stages:

- currentStage = 0..4
- stageTargetReversal = currentStage + 1
- candidates are active tracks where reversalCount < stageTargetReversal
- when no candidates remain, the manager advances to the next stage and resets per-stage trial counts
- currentStage >= 5 marks the staircase core complete

Track selection:

- prefer candidates with the lowest `trialCountInStage`
- choose randomly among ties using `randomSeed`
- avoid the same condition as the previous selection when possible within the tied group

## Debug controls

Participant view does not show debug response controls.

Experimenter/debug controls:

- `F1`: response `One`
- `F2`: response `Two`
- `S` / `Space` / `Keypad0`: smoke-test stimulus toggle
- `T`: participant/experimenter view toggle
- `M`, `1`-`4`, `A`/`D`, `O`: existing manual controls remain present

Experimenter debug now displays the requested staircase fields, including currentStage, stageTargetReversal, selectedTrackId, selectedConditionId, method, thetaMaxDeg, startType, currentDistanceMm, currentStepMm, lastResponse, lastDirection, reversalCount, reversalDistances, boundaryWarningCount, trackState, finishReason, trackThresholdMm, active/finished/censored counts, and stageCandidateCount.

Existing haptic debug display remains, including sendMode, actualLoopRate, actualEnqueueRate, effectiveLmFrequencyHz, queuedFocusSends, and faultedFocusSends.

## What was not changed

- NoAwait lockless send implementation was not changed.
- WTheta haptic geometry and visual logic were not changed.
- `Assets/Scenes/2Curves/WTheta` was not changed.
- `Assets/Scenes/Experiment1_OneCurveCurvature` was not changed.
- Old `Assets/Scenes/Experiment2` was not changed or deleted.
- Full participant trial flow was not implemented.
- CSV production schema/logger was not implemented.
- Practice Mode details, Rest, Finished screen flow, progress bar, randomization loader, and abort CSV handling were not implemented.

## Verification

Codex-side verification:

- Ran Unity batchmode compile:
  - `C:\Program Files\Unity\Hub\Editor\2022.3.62f2\Editor\Unity.exe -batchmode -quit -projectPath D:\somei\unity\BumpySurface-v29 -logFile _outputs\unity-experiment2-toh-staircase-core.log`
- Unity exited with code 0.
- No `error CS`, `Compilation failed`, `Script errors`, `NullReferenceException`, or `Missing script` lines were found in `_outputs/unity-experiment2-toh-staircase-core.log`.
- Searched `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity` for `m_Script: {fileID: 0}` and `Missing`; no matches were found.
- Searched Experiment2_ToH UI code for `Current View: Participant` and `[Space]`; no participant-facing matches remain.

Unity GUI checks still recommended:

- Open `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity`.
- Press Play and confirm no console errors.
- Confirm participant view does not show `Current View: Participant`.
- Press `T` and confirm experimenter view shows `Current View: Experimenter`.
- Confirm participant instruction text uses `[S]`.
- In experimenter/debug view, press `F1` / `F2` and confirm selectedTrackId, currentDistanceMm, reversalCount, reversalDistances, stageCandidateCount, and currentStage update.
- Confirm endpoint censoring manually with repeated boundary-opposite responses.
- Confirm selected track method/theta/distance are reflected in the visuals.

Send-call-rate estimate:

- This task did not change the send path.
- The existing NoAwait target remains Frequency 5 Hz x PointsPerCycle 100 = 500 points/s enqueue target when stimulus is active.

Hardware:

- AUTD hardware/TwinCAT haptic confirmation was not performed.

## Remaining uncertainty

- GUI Play-mode behavior and visual progression were not manually inspected in the Unity editor during this run.
- The staircase core is debug-driven only; it is not yet connected to the final participant response UI or CSV logger.
- Manual `M` / theta / distance controls remain available. The selected track is applied at staircase selection time; manual edits can temporarily change the manager until the next debug staircase selection reapplies a track.

## Next phase

- Connect participant response UI and confirmation flow.
- Add CSV production schema and trial logging.
- Implement Practice Mode details.
- Add Rest and Finished screen flow.
- Add progress bar/stage display for the participant if needed.
- Add randomization/session loading if the protocol requires it.
- Validate full behavior in Unity Play mode and with AUTD hardware.
