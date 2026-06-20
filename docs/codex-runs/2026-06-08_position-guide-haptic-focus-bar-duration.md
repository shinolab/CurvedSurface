# Codex Run Report: Position Guide HapticFocus Bar and Duration

Date: 2026-06-08

## Summary

Updated the Experiment1 position-guide scene so the endpoint bar has no center tick, MovementGuide runs for 2 round trips, and HapticFocus shows the endpoint bar plus Virtual finger without the red guide circle. HapticFocus duration is now matched to 3 guide round trips, and the HapticFocus instruction text is now "Keep moving and feel the curve."

## Edited Files

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseTrialManager.cs`
  - Changed MovementGuide default `guideCycles` to 2.
  - Added `hapticFocusGuideCycles` and resolved HapticFocus duration from guide motion timing.
  - Removed the center tick from the endpoint bar drawing.
  - Kept countdown and MovementGuide bar/finger/red-circle behavior, while HapticFocus now draws only the bar and Virtual finger.
  - Kept tactile output disabled during countdown and MovementGuide; HapticFocus still enables tactile output.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseUIController.cs`
  - Changed HapticFocus text to "Keep moving and feel the curve."
  - Moved the HapticFocus instruction upward to avoid competing with the guide/finger area.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide.unity`
  - Serialized `guideCycles: 2`.
  - Serialized `hapticFocusSec: 9`.
  - Serialized `hapticFocusGuideCycles: 3`.
  - Removed obsolete center-tick color serialization.
- `Assets/StreamingAssets/Experiment1_Staircase/randomization_master.csv`
  - Updated all rows to `guideCycles=2` and `hapticFocusSec=9.0`.
- `Assets/StreamingAssets/Experiment1_Staircase/randomization_validation_report.md`
  - Updated the profile summary to document 2 MovementGuide round trips and 9.0 sec HapticFocus duration.

## Verification

- Ran `git diff --check` on the touched files: no whitespace errors; Git reported existing LF-to-CRLF normalization warnings.
- Ran `dotnet build Assembly-CSharp.csproj --no-restore`: build succeeded with 0 errors. Existing assembly version warnings for `System.Net.Http` and `System.Security.Cryptography.Algorithms` remain.
- Checked `randomization_master.csv`: 2400 rows, all with `guideCycles=2`, `hapticFocusSec=9.0`, and 0 bad rows.

## Manual Verification Steps in Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide.unity`.
2. Enter Play Mode and start a trial with `S`.
3. During countdown, confirm the red circle is at the left endpoint, the Virtual finger follows the real finger, and the endpoint bar has only left/right ticks.
4. During MovementGuide, confirm the red circle makes 2 round trips and the endpoint bar still has no center tick.
5. During HapticFocus, confirm the endpoint bar and Virtual finger remain visible, the red circle is hidden, the text reads "Keep moving and feel the curve.", and the phase lasts about 9.0 seconds.
6. Confirm tactile output is off during countdown and MovementGuide, then active during HapticFocus.

## Send-Call-Rate Estimate

- Countdown: tactile output is disabled, so expected active AUTD focus send rate is 0 calls/sec.
- MovementGuide: tactile output is disabled, so expected active AUTD focus send rate is 0 calls/sec.
- HapticFocus: tactile output is enabled. With the current NoAwait500Hz controller mode, focus updates can send at up to approximately 500 calls/sec while tracking is valid.

## Remaining Uncertainty

- Unity Play Mode and AUTD hardware verification were not run in this environment.
- The final on-screen placement of the HapticFocus text, endpoint bar, and Virtual finger should be visually checked at the actual experiment display resolution.
