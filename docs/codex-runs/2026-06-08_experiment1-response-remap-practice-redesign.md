# Experiment1 Response Remap and Practice Redesign

Date: 2026-06-08

## Summary

Updated `Experiment1_OneCurveCurvature_Staircase_PositionGuide.unity` behavior for the new participant-centered C/F response mapping, redesigned the three practice phases, added the Practice 3 projected-width marker on the visual arc, and changed MovementGuide speed to 40.0 mm/sec.

## C/F Mapping

Old mapping:
- C / Keypad7: `VisualMoreCurvedThanTactile`, `IncreaseX`
- F / Keypad4: `VisualFlatterThanTactile`, `DecreaseX`

New mapping:
- C / Keypad7: `FeltMoreCurvedThanScreen`, `DecreaseX`
- F / Keypad4: `FeltFlatterThanScreen`, `IncreaseX`

Main CSV rows now write the new `responseLabel` values and matching `directionAfterResponse`. Debug recommended keys were updated so previous `IncreaseX` recommends C, previous `DecreaseX` recommends F, x=0 recommends F inward, and x=1 recommends C inward.

## Practice Redesign

P1:
- One-screen visual-haptic check.
- Uses Position, W=30 mm, theta=85 deg, R_display=70 mm.
- Shows the visual reference while tactile output is active.
- Text mentions the real thread and using it to keep a consistent fingertip height.
- The experimenter advances from the visual-haptic check to the response with Space.

P2:
- Main-like flow: TrialReady -> Countdown -> MovementGuide -> HapticFocus -> Response.
- Uses Position, W=50 mm, theta=85 deg, R_display=70 mm.
- TrialReady explains that the visual bump is hidden while the stimulus is felt and that the guide controls movement speed.
- R repeats Practice 2 from TrialReady while still in Practice 2.

P3:
- Main-like flow: TrialReady -> Countdown -> MovementGuide -> HapticFocus -> Response.
- Uses Position, W=10 mm, theta=85 deg, R_display=70 mm.
- TrialReady explains that short-width stimuli should be compared with the corresponding part of the screen curve.
- R repeats Practice 3 from TrialReady while still in Practice 3.

Practice responses are not written to the main CSV and do not update staircase tracks.

## P3 Arc Width Bar

Added a second reference-arc graphic named `ProjectedWidthMarker`. During Practice 3 Response only, it draws the central part of the visual arc whose projected horizontal width is 10 mm. The marker converts 10 display-mm into the reference curve's virtual-mm coordinates using the current display calibration, then redraws only that central arc segment as a thicker overlay.

## MovementGuide Speed

Changed MovementGuide speed from 50.0 mm/sec to 40.0 mm/sec:
- TrialManager default `guideSpeedMmPerSec = 40.0f`
- PositionGuide scene serialized `guideSpeedMmPerSec: 40`
- randomization CSV `guideSpeedMmPerSec=40.0` for all 2400 rows
- randomization loader fallback default `guideSpeedMmPerSec=40.0`

Existing values remain:
- `guideCycles=2`
- `endpointPauseSec=0.1`
- `countdownSec=2`
- `hapticFocusSec=7.0`

## CSV / Resume / Endpoint Updates

- Main Trial rows use `FeltMoreCurvedThanScreen` / `FeltFlatterThanScreen`.
- Main Trial `directionAfterResponse` now follows C=DecreaseX and F=IncreaseX.
- Endpoint censoring now follows the new direction mapping:
  - x=0 and C clamps to `EndpointClampMin`
  - x=1 and F clamps to `EndpointClampMax`
  - repeated same endpoint clamps still finish as censored.
- Resume defaults now use guide speed 40.0 mm/sec and HapticFocus 7.0 sec.
- `StaircaseProfileVersion` was updated to `Experiment1_260608_PositionOnly_R5_R2000_Theta25_45_65_85_Guide_ResponseRemap` so old response-mapping snapshots are rejected.

## Edited Files

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseCondition.cs`
  - Renamed response meanings and remapped directions, labels, response codes, and profile version.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseTrialManager.cs`
  - Added P1/P2/P3 practice branching, repeat handling, projected-width marker control, new recommended-key text, and guide speed default.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseUIController.cs`
  - Updated Practice and Main response text and adjusted practice instruction layout.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceCurveController.cs`
  - Added projected-width marker drawing for Practice 3.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseRandomization.cs`
  - Updated guide speed and HapticFocus fallback defaults.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseResumeSnapshot.cs`
  - Updated guide speed and HapticFocus snapshot defaults.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide.unity`
  - Serialized `guideSpeedMmPerSec: 40`.
- `Assets/StreamingAssets/Experiment1_Staircase/randomization_master.csv`
  - Updated all rows to `guideSpeedMmPerSec=40.0`.
- `Assets/StreamingAssets/Experiment1_Staircase/randomization_validation_report.md`
  - Updated profile and guide speed summary.

## Verification

- `dotnet build Assembly-CSharp.csproj --no-restore`: succeeded with 0 errors.
- Existing warnings remain for assembly version conflicts, nullable annotations, and one async method without await.
- `git diff --check` on touched files: no whitespace errors; existing LF-to-CRLF normalization warnings were reported.
- CSV check: 2400 rows, 0 bad rows, no participant count issues, no participant-stage count issues.

## Send-Call-Rate Estimate

- P1 visual-haptic check and P1 response: tactile output is active; with NoAwait500Hz, focus sends can reach approximately 500 calls/sec while tracking is valid.
- P2/P3 Countdown and MovementGuide: tactile output is disabled, so expected active AUTD focus send rate is 0 calls/sec.
- P2/P3 HapticFocus and Practice responses: tactile output is active; with NoAwait500Hz, focus sends can reach approximately 500 calls/sec while tracking is valid.
- Main Trial response/HapticFocus behavior remains active tactile output, with the same approximate 500 calls/sec upper bound.

## Manual Verification Steps

1. Play `Experiment1_OneCurveCurvature_Staircase_PositionGuide.unity`.
2. Go through P1.
3. Confirm P1 shows the one-screen visual-haptic check.
4. Confirm P1 text mentions the thread and finger height control.
5. Confirm Space advances from P1 visual check to P1 response.
6. Confirm P1 response shows the Practice C/F text.
7. Confirm P1 answer is not saved as a main Trial row.
8. Go through P2.
9. Confirm P2 uses TrialReady -> Countdown -> MovementGuide -> HapticFocus -> Response.
10. Confirm R repeats P2 before P3.
11. Confirm P2 response text is the Practice C/F text.
12. Go through P3.
13. Confirm P3 uses TrialReady -> Countdown -> MovementGuide -> HapticFocus -> Response.
14. Confirm P3 response has a central 10 mm projected-width marker on the visual arc.
15. Confirm R repeats P3 before Main.
16. Confirm P3 answer is not saved as a main Trial row.
17. Start Main.
18. Confirm Reversal 0 response text.
19. Press C and confirm x decreases.
20. Press F and confirm x increases.
21. Confirm CSV labels and `directionAfterResponse` are correct.
22. Confirm endpoint censoring uses the new mapping.

## Remaining Uncertainty

- Unity Play Mode and AUTD hardware were not run in this environment.
- The exact P1 text fit and P3 10 mm marker alignment should be visually checked on the actual experiment display.
- The marker uses the reference curve display calibration, so final physical 10 mm accuracy depends on the calibration values being correct in the scene.
