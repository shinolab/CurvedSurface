# Experiment1 W-Matched Arc / LowStart Half RMax / Step 0.10-0.05-0.025 Scene

## Summary

Created a new W-matched PositionGuide scene from the existing PositionGuide scene. The original source scene was not edited for this task. The new scene uses a visual reference arc width matched to stimulus width W, W-dependent display-radius ranges, LowStart at Rmax(W)/2, and the requested 0.10 -> 0.05 -> 0.025 staircase step schedule.

## Created Scene

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide_WMatchedArc.unity`
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide_WMatchedArc.unity.meta`

The scene points to:

- `Assets/StreamingAssets/Experiment1_Staircase/randomization_master_wmatched_arc.csv`

## Edited Files

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseCondition.cs`
  - Added per-track visual profile fields for visual width, R range, LowStart, and step schedule.
  - Changed track radius/curvature/step calculations to use each track profile.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseRandomization.cs`
  - Added parsing and validation for W-matched CSV columns.
  - Applies row profile values to created tracks.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseLogger.cs`
  - Added runtime CSV output columns for `visualReferenceWidthMm`, `RDisplayMinMm`, and `RDisplayLowStartMm`.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseResumeSnapshot.cs`
  - Added profile metadata and per-track visual profile fields.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseTrialManager.cs`
  - Added scene-level profile override fields.
  - Configures the reference curve with active-track W-dependent R range.
  - Writes and validates schema/profile-specific resume snapshots.
- `Assets/StreamingAssets/Experiment1_Staircase/randomization_master_wmatched_arc.csv`
  - New 2400-row constrained randomization CSV.
- `Assets/StreamingAssets/Experiment1_Staircase/randomization_validation_report_wmatched_arc.md`
  - New validation report for the generated CSV.

## Visual Reference Width

- W = 10 mm: visual reference width = 10 mm
- W = 30 mm: visual reference width = 30 mm
- W = 50 mm: visual reference width = 50 mm

## R Range By W

| W | R_min | R_semicircle | R_max | LowStart |
|---:|---:|---:|---:|---:|
| 10 | 2.5 | 5 | 100 | 50 |
| 30 | 7.5 | 15 | 750 | 375 |
| 50 | 12.5 | 25 | 2000 | 1000 |

HighStart uses `R_semicircle(W) = W/2`. LowStart uses `R_max(W)/2`, not the upper boundary.

## Step Schedule

- Initial: `0.10`
- After 1st reversal: `0.05`
- After 2nd reversal and later: `0.025`

## Randomization Validation

Generated:

- total rows: 2400
- participant count: 20
- rows per participant: 120
- rows per participant-stage: 24
- unique tracks per participant-stage: 24
- half-block failures: 0
- max W run: 3
- max theta run: 3
- max startType run: 2
- validation status: PASS

## CSV / Resume Changes

Runtime CSV now includes explicit profile columns for the new scene:

- `visualReferenceWidthMm`
- `RDisplayMinMm`
- `RDisplayLowStartMm`

Resume snapshots for the new scene use:

- `schemaVersion = 4`
- `staircaseProfileVersion = Experiment1_260609_PositionOnly_WMatchedArc_RangeByW_LowStartHalfMax_Step010_005_0025`
- `visualRangeProfile = WMatched_RangeByW_LowStartHalfMax`
- `visualReferenceWidthMode = MatchStimulusWidth`
- `RRangeMode = WidthDependent`

Old schema/profile snapshots are rejected by this new scene.

## What Was Not Changed

- The source `Experiment1_OneCurveCurvature_Staircase_PositionGuide.unity` scene was not edited for this task.
- No AUTD backend, sender, C/F mapping, Enter confirmation, or Position method haptic geometry was changed.
- MovementGuide/HapticFocus settings were kept from the current PositionGuide flow:
  - `guideRoundTrips = 1.5`
  - `guideSpeedMmPerSec = 40`
  - `endpointPauseSec = 0.1`
  - `hapticFocusSec = 5`

## Verification

- Generated and validated the new randomization CSV.
- Ran `dotnet build Assembly-CSharp.csproj --no-restore`.
  - Result: build succeeded with 0 errors.
  - Existing unrelated warnings remain from Unity/.NET reference conflicts, nullable annotations in `TrackingAM.cs`, and an async warning in `FixedLM.cs`.
- Ran `git diff --check` for changed files.
  - Result: no whitespace errors; Git only reported existing LF-to-CRLF warnings for C# files.

## Send-Call-Rate Estimate

No send-call-rate increase is expected. The change affects visual reference display, staircase profile data, randomization, and CSV/resume metadata. AUTD send backend and haptic geometry were not changed.

## Manual Verification Steps

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide_WMatchedArc.unity`.
2. Confirm the TrialManager randomization path is `Experiment1_Staircase/randomization_master_wmatched_arc.csv`.
3. Enter Play Mode with `P001`.
4. Confirm track count is 24.
5. Confirm W=10/30/50 trials show visual widths 10/30/50 mm.
6. Confirm W=10 uses R_min=2.5, R_semicircle=5, R_max=100, LowStart=50.
7. Confirm W=30 uses R_min=7.5, R_semicircle=15, R_max=750, LowStart=375.
8. Confirm W=50 uses R_min=12.5, R_semicircle=25, R_max=2000, LowStart=1000.
9. Confirm the visual arc line is thinner than the previous PositionGuide scene.
10. Confirm C decreases x and F increases x.
11. Confirm runtime CSV rows include the new profile columns and W-specific values.
12. Confirm `.resume.json` uses schemaVersion 4 and the WMatched profile strings.

## Remaining Uncertainty

- Unity Play Mode and hardware timing were not manually tested in this run.
- The generated randomization uses `guideCycles = 2` in the legacy integer CSV column; the actual scene timing uses `guideRoundTrips = 1.5`.
