# Experiment2_ToH Retest Scene

## Summary

Created a dedicated Experiment2_ToH retest scene for measuring one selected participant x condition x startType track after a censored endpoint result.

## Reason for retest scene

The normal Experiment2_ToH scene runs the full LowStart / HighStart double staircase with registration, practice, instructions, randomization, stage interleaving, and undo. The retest path stays separate so that censored-condition follow-up does not add extra branching to the production experiment flow.

## Edited files

- `Assets/Scenes/Experiment2_ToH_Retest/Experiment2_ToH_Retest.unity`
  - Duplicated from `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity`.
  - Disabled the normal Experiment2_ToH TrialManager and UIController only in the duplicate scene.
  - Added RetestTrialManager, RetestUIController, and RetestLogger components on the existing Manager object.
- `Assets/Scenes/Experiment2_ToH_Retest/Experiment2ToHRetestCondition.cs`
  - Adds retest setup data, reason/state enums, method+theta to conditionId mapping, trackOrderId mapping, and single-track creation.
- `Assets/Scenes/Experiment2_ToH_Retest/Experiment2ToHRetestTrialManager.cs`
  - Implements RetestRegistration -> RetestReady -> StimulusActive -> Finished/Aborted flow.
  - Uses the existing `Experiment2ToHTrack` staircase logic for dMin/dMax, step schedule, reversals, and endpoint censoring.
- `Assets/Scenes/Experiment2_ToH_Retest/Experiment2ToHRetestUIController.cs`
  - Adds runtime experimenter setup UI and participant/experimenter views.
- `Assets/Scenes/Experiment2_ToH_Retest/Experiment2ToHRetestLogger.cs`
  - Writes retest CSV files under `_outputs/experiment2_toh_retest/`.
- `.meta` files under `Assets/Scenes/Experiment2_ToH_Retest/`
  - Adds Unity GUIDs for the new folder, scene, and scripts.

## New scene

`Assets/Scenes/Experiment2_ToH_Retest/Experiment2_ToH_Retest.unity`

The normal scene at `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity` was not edited.

## Retest setup UI

The experimenter view can specify:

- Participant ID, normalized so `1` becomes `P001`
- Session ID, default `S001`
- Retest ID, default `R001`
- Method: `Position` / `Strength`
- Theta: `pi/8`, `pi/4`, `3pi/8`, `pi/2`
- StartType: `LowStart` / `HighStart`
- Retest reason: `CensoredLow` / `CensoredHigh` / `Other`

`T` toggles participant/experimenter view.

## Retest staircase

- `d_min = 0 mm`
- `d_max = 56 mm`
- `LowStart` starts at `0 mm`
- `HighStart` starts at `56 mm`
- Step schedule and threshold are inherited from `Experiment2ToHTrack`:
  - reversal 0: 8 mm
  - reversal 1: 4 mm
  - reversal >= 2: 2 mm
  - target reversals: 5
  - threshold: mean of reversals 3, 4, and 5

Ending conditions:

- `NormalFinished`: reversalCount reaches 5
- `CensoredLow`: at 0 mm, `Two` is confirmed twice
- `CensoredHigh`: at 56 mm, `One` is confirmed twice
- `Aborted`: `Esc`

## CSV output

Output folder:

`_outputs/experiment2_toh_retest/`

Filename format:

`experiment2_toh_retest_{participantId}_{sessionId}_{retestId}_{conditionId}_{startType}_{timestamp}.csv`

Example:

`experiment2_toh_retest_P001_S001_R001_C06_HighStart_2026-06-02_20-30-00.csv`

The CSV includes retest metadata, condition mapping, staircase state, threshold fields, and haptic runtime rates/counters.

## What was not changed

- Normal `Experiment2_ToH.unity`
- NoAwait lockless send implementation
- WTheta haptic geometry
- AUTD open behavior
- randomization loader / `randomization_master.csv`
- normal Experiment2_ToH stage interleaving
- normal Experiment2_ToH CSV schema
- normal Experiment2_ToH practice/registration/main flow
- Undo implementation
- Package versions and ProjectSettings

## Verification

- Built `Assembly-CSharp.csproj` with MSBuild redirected to `_outputs/msbuild-*`; build succeeded with existing warnings only.
- Built a temporary retest-inclusive csproj with the new retest scripts included; build succeeded with existing warnings only.
- Searched the retest scene for Missing Script markers; no matches found.
- Confirmed retest scene file exists.
- Confirmed retest script GUIDs in the scene match the new `.meta` files.
- Confirmed `dMax = 56`, `HighStart`, `NormalFinished`, `CensoredLow`, and `CensoredHigh` use the existing Experiment2_ToH staircase implementation.

Send-call-rate estimate:

- The retained AUTD controller still requests `Frequency * PointsPerCycle = 5 * 100 = 500` focus enqueue opportunities per second while stimulus output is active.
- The scene records `actualLoopRate`, `actualEnqueueRate`, and `effectiveLmFrequencyHz` in the experimenter view and CSV.

## Manual check procedure

1. Open `Assets/Scenes/Experiment2_ToH_Retest/Experiment2_ToH_Retest.unity`.
2. Press Play.
3. Confirm the retest setup view appears in experimenter mode.
4. Enter participant/session/retest values and select method, theta, startType, and reason.
5. Press `Space` to confirm setup.
6. For HighStart retest, choose `Strength`, `pi/2`, `HighStart`; confirm current distance starts at `56 mm` in experimenter debug.
7. Press `S` to start stimulus.
8. Use `1`/`Keypad6` for One, `2`/`Keypad9` for Two, and `Enter`/`KeypadEnter` to confirm.
9. Confirm 5 reversals ends as `NormalFinished`.
10. For CensoredHigh, start HighStart at 56 mm and confirm One twice; confirm `CensoredHigh`.
11. For CensoredLow, start LowStart at 0 mm and confirm Two twice; confirm `CensoredLow`.
12. Confirm a CSV is written under `_outputs/experiment2_toh_retest/`.

## Remaining uncertainty

- Unity Editor play-mode verification was not run from Codex to avoid modifying `Library`, `Logs`, or `UserSettings`.
- The runtime UI uses OnGUI for a minimal, robust setup and status screen; if a fully styled TMP/Canvas UI is preferred, that can be a later polish pass.
- AUTD hardware behavior still needs physical verification in Unity with the actual device/TwinCAT environment.

## Next phase

- Run the manual Unity checks above.
- Optionally replace the OnGUI setup panel with a full Canvas/TMP experimenter UI after confirming the retest staircase and CSV behavior.
