# Experiment1 WMatchedArc HapticFocus By W

## Summary
- Target scene: `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide_WMatchedArc.unity`
- Changed WMatchedArc HapticFocus duration from fixed 5.5 sec to W-dependent values.
- Runtime truth remains the active track's `HapticFocusSec`.
- Original `Experiment1_OneCurveCurvature_Staircase_PositionGuide.unity` was not changed.

## Reason for change
- The guide range is shorter for W10 and longer for W50.
- Keeping HapticFocus fixed at 5.5 sec gives unequal effective exploration time across W conditions.
- New profile gives shorter focus for W10 and longer focus for W50.

## Edited files
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseCondition.cs`
  - Added `WMatchedHapticFocusSec(stimulusWidthMm)`.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseRandomization.cs`
  - Reads and validates `hapticFocusSec`, `hapticFocusSecThisTrial`, and `hapticFocusProfile`.
  - Validates WMatched rows against the W-dependent HapticFocus profile.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseTrialManager.cs`
  - Practice specs use W-dependent HapticFocus values.
  - Resume metadata validates `HapticFocusProfile` and `HapticFocusSecByW`.
  - Runtime CSV writes `hapticFocusSecThisTrial` and `hapticFocusProfile`.
  - Debug overlay shows `hapticFocusProfile`.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseLogger.cs`
  - Added runtime CSV columns `hapticFocusSecThisTrial` and `hapticFocusProfile`.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseResumeSnapshot.cs`
  - Added snapshot metadata fields `HapticFocusProfile` and `HapticFocusSecByW`.
- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide_WMatchedArc.unity`
  - Updated profile version and added HapticFocus By-W metadata.
- `Assets/StreamingAssets/Experiment1_Staircase/randomization_master_wmatched_arc.csv`
  - Updated all 2400 rows with W-dependent HapticFocus values.
  - Added `hapticFocusSecThisTrial` and `hapticFocusProfile`.
- `Assets/StreamingAssets/Experiment1_Staircase/randomization_validation_report_wmatched_arc.md`
  - Updated HapticFocus profile documentation.

## HapticFocus profile
| W | guideRange | guideHalfRange | hapticFocusSec |
|---:|---:|---:|---:|
| 10 | 30 | 15 | 3.0 |
| 30 | 50 | 25 | 4.5 |
| 50 | 70 | 35 | 6.0 |

## Runtime behavior
- Countdown: haptic OFF.
- MovementGuide: haptic OFF.
- HapticFocus: haptic ON for active track `HapticFocusSec`.
- Response: haptic ON.
- Practice 2 uses W50, so HapticFocus is 6.0 sec.
- Practice 3 uses W10, so HapticFocus is 3.0 sec.
- Practice 1 remains VisualHapticCheck flow; if its practice profile value is referenced, W30 resolves to 4.5 sec.

## CSV / resume changes
- Runtime CSV now includes:
  - `hapticFocusSec`
  - `hapticFocusSecThisTrial`
  - `hapticFocusProfile`
- Randomization CSV values:
  - W10 rows: `hapticFocusSec=3.0`, `hapticFocusSecThisTrial=3.0`, `hapticFocusProfile=ByW_3_4p5_6`
  - W30 rows: `4.5`, `4.5`, `ByW_3_4p5_6`
  - W50 rows: `6.0`, `6.0`, `ByW_3_4p5_6`
- Resume snapshot metadata:
  - `HapticFocusProfile=ByW_3_4p5_6`
  - `HapticFocusSecByW=10:3.0,30:4.5,50:6.0`
- Profile version:
  - `Experiment1_260609_PositionOnly_WMatchedArc_RangeByW_LowStartHalfMax_Step010_005_0025_GuideRangeByW_HapticFocusByW_3_4p5_6`

## Randomization validation
- `rows=2400`
- `columns=39`
- `participants=20`
- `participant-stage groups=100`
- W-specific R ranges, guide ranges, step schedule, endpoint pause, guide round trips, and HapticFocus values were checked.
- Validation result: PASS.

## Practice behavior
- Practice 2: W50, HapticFocus 6.0 sec.
- Practice 3: W10, HapticFocus 3.0 sec.

## Undo / Resume verification
- Undo concept and code path were not changed.
- Track `HapticFocusSec` is copied by `DeepCopy()`, so Undo restores the per-track HapticFocus value with the track state.
- Resume snapshot now stores profile metadata and per-track `HapticFocusSec`.
- Old `HapticFocus55` snapshots should be rejected by the profile version mismatch.
- Unity Play Mode Undo/Resume was not manually exercised in this environment.

## Manual verification steps
1. Open `Experiment1_OneCurveCurvature_Staircase_PositionGuide_WMatchedArc.unity`.
2. Confirm profile version ends with `HapticFocusByW_3_4p5_6`.
3. Confirm `hapticFocusProfile=ByW_3_4p5_6` and `hapticFocusSecByW=10:3.0,30:4.5,50:6.0`.
4. Run participant number 3 and inspect debug overlay:
   - W10: `hapticFocusSec=3.0`
   - W30: `hapticFocusSec=4.5`
   - W50: `hapticFocusSec=6.0`
5. Confirm Practice 2 HapticFocus is 6.0 sec and Practice 3 HapticFocus is 3.0 sec.
6. Confirm output CSV Trial rows include `hapticFocusSecThisTrial` and `hapticFocusProfile`.
7. Confirm a new resume snapshot resumes successfully.
8. Confirm an old `HapticFocus55` snapshot is rejected.

## Send-call-rate estimate
- AUTD send backend, NoAwait500Hz, LatestOnlySingleSender, and Position Method haptic geometry were not changed.
- Expected send-call-rate behavior is unchanged from the current haptic controller path.
- Confirm in Unity with `actualEnqueueRate` and `effectiveLmFrequencyHz` if needed.

## Remaining uncertainty
- Unity Play Mode timing, Undo, and Resume were not manually tested in this environment.
- Scene-level serialized `hapticFocusSec` remains as a fallback value; runtime WMatchedArc trials use the active track value loaded from the WMatched CSV.
