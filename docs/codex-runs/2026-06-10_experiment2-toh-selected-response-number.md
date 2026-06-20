# Experiment2 ToH Selected Response Number Update

## Edited files

- `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2ToHDoubleStaircaseTrialManager.cs`

## Reason for each change

- Changed the UI-facing selected response text from `One convex surface` / `Two convex surfaces` to `1` / `2`.
- This keeps the answer labels descriptive while making the selected status display as `Selected: 1` or `Selected: 2`.

## Manual verification steps in Unity

1. Open `Assets/Scenes/Experiment2_ToH_4Theta_DoubleStaircase/Experiment2_ToH_4Theta_DoubleStaircase.unity`.
2. Enter any Practice or Main response screen.
3. Confirm the initial state displays `Selected: -`.
4. Press `1` and confirm the display changes to `Selected: 1`.
5. Press `2` and confirm the display changes to `Selected: 2`.
6. Confirm the response labels still read `[1] One convex surface` and `[2] Two convex surfaces`.

## Send-call-rate estimate

- No AUTD controller or haptic loop logic was changed.
- The logging/UI display change adds no AUTD sends.

## Remaining uncertainty

- Unity Editor was not launched in this run, so the visual result still needs confirmation in Play Mode.
