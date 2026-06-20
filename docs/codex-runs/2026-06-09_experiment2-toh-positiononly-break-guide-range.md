# Experiment2_ToH PositionOnly Break and Guide Range Update

Date: 2026-06-09

## Edited files

- `Assets/Scenes/Experiment2_ToH/Experiment2ToHTrialManager.cs`
- `Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_4Theta_PositionOnly.unity`
- `docs/codex-runs/2026-06-09_experiment2-toh-positiononly-break-guide-range.md`

## Reason for each change

- `Experiment2ToHTrialManager.cs`
  - Updated `ShouldEnterBreakAfterStage(int completedStage)` to branch by staircase profile.
  - `PositionOnly4Theta` now enters `BreakInstruction` only after `FirstBreakCompletedStage` (`completedStage == 0`, corresponding to Reversal 1 stage completion).
  - `ThreeThetaMethodSpecific` keeps the existing behavior: breaks after `FirstBreakCompletedStage` and `SecondBreakCompletedStage`.
  - Other profiles still do not auto-enter Break.

- `Experiment2_ToH_4Theta_PositionOnly.unity`
  - Changed only the new scene's serialized `guideHalfRangeMm` from `35` to `30`.
  - This changes MovementGuide range from `-35..+35 mm` to `-30..+30 mm`, i.e. total exploration width from `70 mm` to `60 mm`.
  - Other guide settings were preserved: `countdownSec = 2`, `guideSpeedMmPerSec = 40`, `guideRoundTrips = 1.5`, `endpointPauseSec = 0.1`, `guideCircleRadiusMm = 4`, `guideFingerRadiusM = 0.0078`, `guideGapM = -0.006`, `hapticFocusSec = 5`.

- This report file
  - Added to satisfy the repository reporting requirement.

## Break behavior

`PositionOnly4Theta`:

```text
completedStage == FirstBreakCompletedStage
&& !CompletedBreakStages.Contains(completedStage)
```

This means one automatic break after Reversal 1 stage completion only. Reversal 3 stage completion does not trigger a second break for this profile.

`ThreeThetaMethodSpecific`:

```text
completedStage == FirstBreakCompletedStage
or completedStage == SecondBreakCompletedStage
```

The existing two-break behavior is preserved.

`EnterBreakInstruction()` already turns tactile output off, clears selected response, resets position-guide runtime state, logs a Break row, writes a resume snapshot, and enters `BreakInstruction`. Since OnGUI guide overlays are drawn only for Countdown, MovementGuide, HapticFocus, and Response, the guide overlays are not drawn during BreakInstruction.

`ResumeAfterBreak()` keeps the existing behavior: tactile output remains off, guide runtime is reset, and the next state is `TrialReady`.

## Resume / Undo impact

- Break display state is still tracked through `_completedBreakStages`.
- Break entry still writes a resume snapshot, so `CompletedBreakStages` is saved for resume.
- Undo snapshots already include `CompletedBreakStages`; undo restores the previous break-state list along with staircase state.
- No new CSV schema was added. Existing Break/Resume/Undo marker rows are reused.

## Logging

The logger uses runtime `guideHalfRangeMm`; for the new scene this now records:

```text
guideHalfRangeMm = 30
guideSpeedMmPerSec = 40
guideRoundTrips = 1.5
hapticFocusSec = 5
```

## Verification performed

- Confirmed `ShouldEnterBreakAfterStage()` now has separate branches for `PositionOnly4Theta` and `ThreeThetaMethodSpecific`.
- Confirmed `Experiment2_ToH_4Theta_PositionOnly.unity` has `guideHalfRangeMm: 30`.
- Confirmed the old `Experiment2_ToH_3Theta.unity` was not edited for guide range.
- Ran:

```text
dotnet build CurvedSurface.sln --no-restore
```

Result:

```text
Build succeeded, 0 errors.
```

Warnings remain from existing Unity/.NET references and unrelated files: `System.Net.Http`, `System.Security.Cryptography.Algorithms`, nullable annotations in `TrackingAM.cs`, and async-without-await in `FixedLM.cs`.

## Manual verification steps in Unity

1. Open `D:\somei\unity\AUTDv29-CurveSurfaces\CurvedSurface\Assets\Scenes\Experiment2_ToH_3Theta\Experiment2_ToH_4Theta_PositionOnly.unity`.
2. Enter Play Mode with `P001`.
3. Confirm Debug/Inspector shows `staircaseProfile = PositionOnly4Theta`.
4. Confirm Debug/Inspector shows `guideHalfRangeMm = 30`.
5. During MovementGuide, confirm the red guide circle moves from `-30 mm` to `+30 mm`, then back to `-30 mm`, then to `+30 mm`.
6. Confirm total MovementGuide exploration width is `60 mm`.
7. Confirm `guideSpeedMmPerSec = 40`, `guideRoundTrips = 1.5`, `endpointPauseSec = 0.1`, and `hapticFocusSec = 5`.
8. Confirm tactile output is off in TrialReady, Countdown, MovementGuide, and BreakInstruction, and on in HapticFocus and Response.
9. Continue until Reversal 1 stage completion and confirm `BreakInstruction` appears once.
10. Confirm BreakInstruction does not show red guide circle, guide bar, or virtual finger overlay.
11. Press Space from BreakInstruction and confirm the next trial starts at TrialReady, then proceeds through `S -> Countdown -> MovementGuide -> HapticFocus -> Response`.
12. Continue past Reversal 3 stage completion and confirm no second BreakInstruction appears for `PositionOnly4Theta`.
13. If possible, resume from a snapshot after the break and confirm the same break is not displayed again.
14. If possible, undo around the break boundary and confirm the repeated trial starts from TrialReady and CSV order remains sensible.

## Send-call-rate estimate

- No AUTD send loop or point-rate setting was changed.
- The active tactile send behavior remains governed by `Frequency = 5` and `PointsPerCycle = 100`, i.e. approximately `500 requested/enqueued points/s` while tactile output is active.
- `MovementGuide` remains haptics-off, so changing its visual guide range does not increase tactile send rate.
- The new guide range changes MovementGuide motion duration: half-trip distance is `60 mm`, speed is `40 mm/s`, and three half-trips take about `4.5 s`; endpoint pauses add roughly `0.3 s`, so MovementGuide is about `4.8 s`.

## Remaining uncertainty

- Play Mode was not run interactively in this Codex session.
- The exact Reversal 1 break timing should be verified in Unity because it depends on staircase stage progression during participant responses.
- Resume/Undo were reasoned from the existing snapshot paths and build-checked, but should be manually tested around the new break point.
