# Codex Run Report - PositionGuide Movement Timing Update

Date: 2026-06-09

## Request

Update `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide.unity` to use:

- MovementGuide: 1.5 round trips
- MovementGuide speed: 40 mm/s
- MovementGuide endpointPauseSec: 0.1 sec
- HapticFocus: 5 sec

## Edited Files

### `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseTrialManager.cs`

Reason:
- Added an Inspector-serialized `guideRoundTrips` float so MovementGuide can represent non-integer round trips.
- Added half-trip completion tracking so `1.5` round trips completes after three one-way traversals.
- Preserved the existing integer `GuideCycles` CSV/snapshot field by reporting the ceiling of `guideRoundTrips` for legacy columns.

### `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide.unity`

Reason:
- Set `guideRoundTrips` to `1.5`.
- Set `hapticFocusSec` to `5`.
- Confirmed `guideSpeedMmPerSec` was already `40` and `endpointPauseSec` was already `0.1`, and left those values in place.

### `docs/codex-runs/2026-06-09_position-guide-1p5-roundtrips-hapticfocus-5s.md`

Reason:
- Added this run report per repository instructions.

## Verification

- Ran `git diff --check -- Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1StaircaseTrialManager.cs Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide.unity`.
  - Result: no whitespace errors. Git printed only the existing LF-to-CRLF warning for the C# file.
- Ran `dotnet build Assembly-CSharp.csproj --no-restore`.
  - Result: build succeeded with 0 errors.
  - Warnings remained in unrelated existing areas: Unity/.NET reference conflicts, nullable annotations in `TrackingAM.cs`, and an async warning in `FixedLM.cs`.

## Manual Verification Steps in Unity

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature_Staircase/Experiment1_OneCurveCurvature_Staircase_PositionGuide.unity`.
2. Select the object that has `Experiment1StaircaseTrialManager`.
3. Confirm these Inspector values:
   - `guideSpeedMmPerSec = 40`
   - `guideRoundTrips = 1.5`
   - `endpointPauseSec = 0.1`
   - `hapticFocusSec = 5`
4. Enter Play Mode and start a practice/trial that uses the PositionGuide flow.
5. Confirm MovementGuide starts from the left endpoint and moves left -> right -> left -> right, with about 0.1 sec endpoint pauses.
6. Confirm HapticFocus lasts about 5 sec before the Response phase.

## Send-Call-Rate Estimate

No AUTD send-call-rate increase is expected from this change. MovementGuide and HapticFocus timing/display behavior changed, while the stimulus send behavior remains under the existing active-stimulus controller. During the non-response guide/focus phases, the existing flow keeps haptics off.

## Remaining Uncertainty

- Unity Play Mode and hardware timing were not manually tested in this run.
- `1.5` round trips is implemented as three one-way traversals from the left endpoint, ending at the right endpoint.
