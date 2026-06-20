# Experiment1 WMatchedArc profile unification and guide range by W

## Summary
- Target scene: `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide_WMatchedArc.unity`
- Unified WMatched runtime profile around active track values for visual radius mapping, guide range/timing, CSV logging, and resume snapshots.
- Restored the WMatchedArc scene to use `Experiment1_Staircase/randomization_master_wmatched_arc.csv`.
- Build passed with existing Unity/package warnings only.

## Edited files
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseCondition.cs`
  - Added per-track guide/focus fields and WMatched helper constants/functions.
  - Added `ConfigureGuideProfile()` and copied guide fields in `DeepCopy()`.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseRandomization.cs`
  - Added `guideRangeMm` and `guideRoundTrips` parsing.
  - Writes guide/focus values into created tracks.
  - Validates WMatched rows for R range, steps, guide range, guide timing, haptic focus, and endpoint pause.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseTrialManager.cs`
  - Added WMatched guide metadata fields for resume snapshots.
  - Countdown, MovementGuide, HapticFocus overlays now resolve guide range from active track/practice.
  - Runtime CSV rows now use active track guide/focus/step values.
  - Resume validation rejects mismatched step/guide/focus profiles.
  - Debug overlay shows active W, R range, starts, step schedule, guide range/timing, haptic focus, and endpoint pause.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseLogger.cs`
  - Added runtime CSV columns: `guideRangeMm`, `guideRoundTrips`, `guideRoundTripsThisTrial`, `movementGuideDurationSec`, `stepInitial`, `stepAfterFirstReversal`, `stepAfterSecondReversal`.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseResumeSnapshot.cs`
  - Added guide/focus metadata and per-track guide/focus snapshot fields.
  - Restores guide/focus values back onto tracks.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide_WMatchedArc.unity`
  - Updated profile version to `Experiment1_260609_PositionOnly_WMatchedArc_RangeByW_LowStartHalfMax_Step010_005_0025_GuideRangeByW_HapticFocus55`.
  - Added guide range metadata.
  - Set `hapticFocusSec=5.5`.
  - Set `useRandomizationMaster=1` and `randomizationRelativePath=Experiment1_Staircase/randomization_master_wmatched_arc.csv`.
- `Assets/StreamingAssets/Experiment1_Staircase/randomization_master_wmatched_arc.csv`
  - Preserved 2400 rows and existing participant/stage/order structure.
  - Added `guideRangeMm` and `guideRoundTrips`.
  - Updated guide range by W: W10=30/15, W30=50/25, W50=70/35.
  - Updated `hapticFocusSec=5.5`.
- `Assets/StreamingAssets/Experiment1_Staircase/randomization_validation_report_wmatched_arc.md`
  - Added guide/focus profile summary.

## Active WMatched profile
| W | visualReferenceWidth | R_min | R_semicircle | R_max | HighStart | LowStart | guideRange | guideHalfRange |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 10 | 10 | 2.5 | 5 | 100 | 5 | 50 | 30 | 15 |
| 30 | 30 | 7.5 | 15 | 750 | 15 | 375 | 50 | 25 |
| 50 | 50 | 12.5 | 25 | 2000 | 25 | 1000 | 70 | 35 |

## Timing/profile values
- Step schedule: `0.10 -> 0.05 -> 0.025`
- MovementGuide: `guideSpeedMmPerSec=40`, `guideRoundTrips=1.5`, `endpointPauseSec=0.1`
- HapticFocus: `hapticFocusSec=5.5`
- MovementGuide duration estimate:
  - W10 range 30 mm: `3 * (30/40 + 0.1) = 2.55 sec`
  - W30 range 50 mm: `3 * (50/40 + 0.1) = 4.05 sec`
  - W50 range 70 mm: `3 * (70/40 + 0.1) = 5.55 sec`

## Verification performed
- `dotnet build Assembly-CSharp.csproj --no-restore`
  - Result: success, 0 errors.
  - Warnings: existing `System.Net.Http` / crypto assembly conflicts from Unity package references.
- CSV validation:
  - rows: 2400
  - columns: 37
  - participants: 20
  - participant-stage groups: 100
  - W10/W30/W50 all have correct R ranges, guide ranges, steps, and `hapticFocusSec=5.5`.

## Manual verification steps in Unity
1. Open `Experiment1_OneCurveCurvature_Staircase_PositionGuide_WMatchedArc.unity`.
2. Confirm Inspector values:
   - `useRandomizationMaster=1`
   - `randomizationRelativePath=Experiment1_Staircase/randomization_master_wmatched_arc.csv`
   - `resumeSchemaVersion=4`
   - profile version ends with `GuideRangeByW_HapticFocus55`
   - `hapticFocusSec=5.5`
3. Run participant `P003` or another participant and confirm debug overlay:
   - W10 track: `visualReferenceWidthMm=10`, `RDisplayMin=2.5`, `RDisplaySemicircle=5`, `RDisplayMax=100`, `guideRange=30`, `guideHalfRange=15`
   - W30 track: `7.5/15/750`, guide `50/25`
   - W50 track: `12.5/25/2000`, guide `70/35`
4. During Countdown/MovementGuide/HapticFocus, confirm the guide bar length changes by W.
5. In Response, confirm the visual arc width matches the active stimulus width, not fixed 50 mm.
6. Confirm runtime CSV contains the new columns and values listed above.
7. Confirm Undo after one response restores the previous track state and writes an Undo row.
8. Confirm Resume from a newly generated schema 4 snapshot succeeds, and an older schema/profile snapshot is rejected.

## Send-call-rate estimate
- AUTD backend, NoAwait500Hz, LatestOnlySingleSender, and haptic geometry were not changed.
- Expected haptic send behavior is unchanged: the existing 500 Hz/latest-only control path remains the relevant estimate.
- Confirm actual rate in Unity via `actualEnqueueRate` and `effectiveLmFrequencyHz` debug/CSV fields.

## Remaining uncertainty
- Unity Play Mode was not run in this environment, so visual layout, Undo, and Resume were not manually exercised.
- Scene serialization was edited directly; open/save once in Unity if Inspector ordering needs to be normalized.
