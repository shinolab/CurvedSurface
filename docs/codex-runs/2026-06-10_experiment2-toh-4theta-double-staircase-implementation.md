# Experiment2 ToH 4Theta Double Staircase Implementation

## Edited files

- `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2_ToH_4Theta_DoubleStaircase.unity`
- `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2ToHDoubleStaircaseCondition.cs`
- `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2ToHDoubleStaircaseRandomization.cs`
- `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2ToHDoubleStaircaseLogger.cs`
- `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2ToHTempoGuideView.cs`
- `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2ToHDoubleStaircaseUIController.cs`
- `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2ToHDoubleStaircaseTrialManager.cs`
- Corresponding `.meta` files under the same scene folder.
- `Assets/StreamingAssets/Experiment2_ToH_4Theta_DoubleStaircase/randomization_master_experiment2_4theta_double_staircase.csv`
- `Assets/StreamingAssets/Experiment2_ToH_4Theta_DoubleStaircase/randomization_validation_report_experiment2_4theta_double_staircase.md`
- `scripts/generate_experiment2_toh_4theta_double_staircase_randomization.py`

## Reason for each change

- Added a dedicated Experiment2 4-theta double-staircase scene by duplicating the existing PositionOnly scene. The original scene is unchanged.
- Added new condition/track classes for distance-only double staircase: theta 25/45/65/85 deg, W=10 mm, d=0..48 mm, LowStart=0 mm, HighStart=24 mm, step 2/1/0.5 mm, target 6 reversals, threshold mean r3-r6.
- Added randomization loading and generated a 40-participant CSV with 4 cyclic condition orders, balanced by conditionOrderIndex.
- Added logger columns for trial rows, undo/resume rows, staircase state, tempo guide settings, and AUTD runtime rates.
- Added dot-only tempo guide fixed to 30 mm movement width, 40 mm/s, 0.2 s endpoint pause, with no scale bar/ticks.
- Added OnGUI participant UI for registration, practice, main ready/response, break, resume, finished, and hidden debug overlay.
- Added TrialManager for registration, 3 practice trials, main 4-condition flow, break after Condition 2, resume snapshot, undo, and automatic reference setup.
- In the new scene only, disabled the legacy Experiment2 trial manager/UI/logger and added the new TrialManager to the existing `Manager` GameObject.

## Verification performed

- Ran the generator with the bundled Codex Python runtime.
- Confirmed randomization validation report result is `PASSED`.
- Confirmed CSV has 160 rows: 40 participants x 4 conditions.
- Confirmed each theta appears 10 times at each conditionOrderIndex.
- Confirmed new scene has:
  - Experiment2ToHManager enabled.
  - Legacy Experiment2ToHTrialManager disabled.
  - Legacy Experiment2ToHUIController disabled.
  - Legacy Experiment2ToHLogger disabled.
  - Experiment2ToHSceneLayoutController enabled.
  - Experiment2ToHDoubleStaircaseTrialManager enabled with matching script GUID.
- Confirmed no asmdef files are present, so the new scripts can access the existing internal GUI draw helper in Assembly-CSharp.

## Manual verification steps in Unity

1. Open `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2_ToH_4Theta_DoubleStaircase.unity`.
2. Enter Play Mode and confirm the registration screen appears with an empty participant number.
3. Enter participant `1`, press Space, and confirm Practice 1 appears.
4. Press Keypad0 at Practice ready screens, select responses with `1`/`2` or Keypad6/Keypad9, confirm with Enter.
5. Confirm Practice 1 has no tempo guide during response, and Practice 2/3 show the upper-right dot-only guide.
6. In Main, confirm each TrialReady starts with Keypad0 and response screen has no countdown/movement-guide/haptic-focus stage.
7. Confirm a CSV is created under `_outputs/experiment2-toh-4theta-double-staircase/`.
8. During Main TrialReady or Response, press `U` after one confirmed trial and confirm an `Undo` row is appended.
9. Stop during Main, restart Play Mode, and confirm compatible resume prompt appears; press Space to resume and confirm first new CSV row is `Resume`.
10. Complete Condition 2 and confirm the break screen appears, haptics are off, timer is 3 minutes, and Space can continue.

## Send-call-rate estimate

- The new flow does not change `AUTDController2C2D_Experiment2ToH`.
- Scene defaults remain `Frequency=5` and `PointsPerCycle=100`, so requested point rate is approximately `5 * 100 = 500` focus updates/sec while stimulus is active.
- With `NoAwaitFireAndForget` + `LatestOnlySingleSender`, one latest focus is queued per active haptic loop and overwritten sends may be collapsed by the existing controller.
- Tempo guide is visual only and adds no AUTD sends.
- `SetStimulusActive(false)` still sends Static(0); haptics are active only in Practice ready/response as specified and Main response.

## Remaining uncertainty

- Unity Editor was not launched in this run, so C# compilation and runtime UI layout still need Unity validation.
- Practice 1 uses the existing scene-layout single visual preview area; final visual placement should be checked in the actual display setup.
- The break is implemented after completing Condition 2 of 4. After Condition 4 the experiment finishes rather than showing a final break.
