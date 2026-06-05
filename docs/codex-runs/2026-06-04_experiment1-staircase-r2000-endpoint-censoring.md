# Experiment1 Staircase R2000 Endpoint Censoring

Date: 2026-06-04

## Summary

Implemented Step5 for `Experiment1_OneCurveCurvature_Staircase`: the normalized visual reference range is now R=25..2000 mm, LowStart represents R=1000 mm, and repeated same-end endpoint clamps finish a track as censored boundary estimates.

## Edited Files

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseCondition.cs`
  - Changed the visual conversion defaults to `DisplayRadiusMinMm=25`, `DisplayRadiusMaxMm=2000`.
  - Added `LowStartRDisplayMm=1000`, `LowStartX=log(1000/25)/log(2000/25)=0.84182040906021782`.
  - Added `EndpointCensorFinishThreshold=2`, `VisualRangeProfile=R25_R2000`, and `StaircaseProfileVersion=Experiment1_260604_R25_R2000_LowStart1000_Censor2`.
  - Added finish reasons `CensoredMinX` and `CensoredMaxX`.
  - Added per-track endpoint clamp state and censored PSE fields.
  - Added censored finish behavior:
    - min clamp: `trackPSEX=0`, `trackPSERDisplayMm=25`, `trackPSEMatchedVisualCurvature=1/25`, `trackPSECensorDirection=BelowMinX`.
    - max clamp: `trackPSEX=1`, `trackPSERDisplayMm=2000`, `trackPSEMatchedVisualCurvature=1/2000`, `trackPSECensorDirection=AboveMaxX`.
  - DeepCopy now carries endpoint censoring state, so Undo can restore and undo a censored finish.

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseLogger.cs`
  - Added CSV columns:
    - `consecutiveEndpointClampCount`
    - `lastEndpointClampType`
    - `trackPSEIsCensored`
    - `trackPSECensorDirection`

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseTrialManager.cs`
  - Trial CSV rows now write endpoint censoring state after each response.
  - Resume snapshot capture now writes schema/profile/range/threshold metadata.
  - Resume validation now requires schema v2, matching experiment name, matching staircase profile, matching visual range profile, matching R min/max/LowStart values, matching endpoint threshold, and a matching randomization CSV SHA256 identifier.
  - Old schema v1 / R25-R1000 snapshots are rejected.
  - Debug overlay now shows endpoint clamp counters and censored PSE state.

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseResumeSnapshot.cs`
  - Bumped `SchemaVersion` to 2.
  - Added top-level profile/range/threshold fields.
  - Added track-level endpoint censoring fields and R range metadata.
  - Track restoration carries endpoint censoring state.

- `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseRandomization.cs`
  - Randomization validation now expects LowStart `xStart=Experiment1StaircaseDefaults.LowStartX` instead of `1.0`.

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1ReferenceCurveController.cs`
  - Updated normalized-log visual reference helper max from 1000 mm to 2000 mm.
  - Practice 2 remains `VisualX=1.0`, which now displays R=2000 mm.
  - Practice 3 continues to calculate R=70 using the shared defaults, now using denominator `log(80)`.

- `Assets/StreamingAssets/Experiment1_Staircase/randomization_master.csv`
  - Updated only `xStart` values:
    - `HighStart -> 0.0`
    - `LowStart -> 0.84182040906021782`
  - Row order, randomization order, condition fields, xMin/xMax, step schedule, and target reversals were preserved.

## Validation

- Unity batchmode compile:
  - Log: `_outputs/unity-compile-experiment1-staircase-r2000-endpoint-censoring.log`
  - `error CS` count: 0
  - Existing unrelated warnings remain in `TrackingAM`, `Simple12AUTDs`, `FixedLM`, and `SimpleSTM`.

- Randomization CSV validation:
  - rows: 3600
  - participants: 20
  - participant-stages: 100
  - HighStart xStart rows: 1800 at `0.0`
  - LowStart xStart rows: 1800 at `0.84182040906021782`
  - `R(LowStartX)=1000.000000000`
  - `R(0)=25.000000000`
  - `R(1)=2000.000000000`
  - Practice 3 R=70 x under the new range: `0.23496420789276748`

## Manual Verification Steps In Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase.unity`.
2. Start P001 / S001 and confirm regular start/progress screens still display `[S]` while using physical `Keypad0`.
3. Confirm ResumeConfirmation and BreakInstruction display and accept `[Space]`.
4. In Practice 2, confirm the visual reference shown for `VisualX=1.0` corresponds to R=2000 mm.
5. Confirm Practice 3 uses the new x for R=70 (`0.23496420789276748`) while haptics stay unchanged.
6. Start a main LowStart track and confirm debug overlay shows `currentX` near `0.841820` and `R_display_mm` near `1000`.
7. Force a max endpoint case: reach or set `x=1`, press `C / Keypad7`, confirm `EndpointClampMax`, repeat the same clamp, then confirm `FinishReason=CensoredMaxX`, `trackPSEX=1`, `trackPSERDisplayMm=2000`, `trackPSEMatchedVisualCurvature=0.0005`, `trackPSEIsCensored=true`, and `trackPSECensorDirection=AboveMaxX`.
8. Force a min endpoint case: reach or set `x=0`, press `F / Keypad4`, confirm `EndpointClampMin`, repeat the same clamp, then confirm `FinishReason=CensoredMinX`, `trackPSEX=0`, `trackPSERDisplayMm=25`, `trackPSEMatchedVisualCurvature=0.04`, `trackPSEIsCensored=true`, and `trackPSECensorDirection=BelowMinX`.
9. Confirm censored finished tracks are not presented in later stages and progress units count them as complete.
10. After a censored finish, use Undo and confirm the track returns to the pre-response state, including endpoint clamp count, finish reason, PSE fields, and active/finished state.
11. Create a v2 resume snapshot and confirm it includes the new top-level profile/range/threshold fields and track endpoint censor fields.
12. Try resuming from an old schema v1 / R25-R1000 snapshot and confirm it is rejected.
13. Confirm Trial CSV rows include and populate the four new endpoint censoring columns.
14. Confirm C/F mapping is unchanged:
    - `C / Keypad7 -> IncreaseX`
    - `F / Keypad4 -> DecreaseX`

## Send-Call-Rate Estimate

No AUTD backend, `NoAwait500Hz`, `LatestOnlySingleSender`, tactile geometry, or stimulus generation code was changed. The expected send-call behavior should remain the same as Step4; runtime confirmation should use the existing `actualLoopRate`, `actualEnqueueRate`, `effectiveLmFrequencyHz`, `queuedFocusSends`, and `faultedFocusSends` fields.

## Remaining Uncertainty

- I verified compilation and CSV structure in batchmode, but did not perform a live Unity play-mode run with the AUTD hardware.
- Endpoint censored finish and Undo restoration are implemented in the same track state that Undo/Resume already clones/restores, but should still be manually checked in Unity with the forced endpoint steps above.
