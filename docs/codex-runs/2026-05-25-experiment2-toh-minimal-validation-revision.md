# Experiment 2 ToH Minimal Validation Revision

## Edited files
- `Assets/Scenes/Experiment2/Experiment2_TwoConvexSpatialResolution.unity`
- `Assets/Scenes/Experiment2/Experiment2TrialManager.cs`
- `Assets/Scenes/Experiment2/Experiment2UIController.cs`
- `Assets/Scenes/Experiment2/Experiment2Logger.cs`
- `docs/codex-runs/2026-05-25-experiment2-toh-minimal-validation-revision.md`

## Reason for each change
- Set the default condition preset to `ToH_MinimalValidation`, which generates only two default method blocks: `r=5 mm, h=5 mm, Position` and `r=5 mm, h=5 mm, Strength`, both using `OneUpOneDownStaircase`.
- Kept `AscendingUntilTwo` available in `Custom` mode, but disabled it in the default serialized scene.
- Added `methodOrderMode` with `BalancedByParticipantId`, `PositionFirst`, `StrengthFirst`, and `Random`; default is `BalancedByParticipantId`.
- Implemented odd/even participant-ID counterbalancing: `P001` starts Position, `P002` starts Strength.
- Added method-order and method-block fields to per-trial and summary CSV logs.
- Reworked participant UI to a plain white background with black text and no method/distance/radius/height/debug disclosure.
- Reworked experimenter UI into a right-side dashboard with an upper-right participant-preview panel and lower-right debug panel.
- Moved the 3D preview camera viewport to the upper-left and disabled the extra real camera to prevent lower-screen overlap.

## Manual verification steps in Unity
1. Open `Assets/Scenes/Experiment2/Experiment2_TwoConvexSpatialResolution.unity`.
2. Confirm the `Experiment2TrialManager` inspector defaults:
   - `conditionPreset = ToH_MinimalValidation`
   - `methodOrderMode = BalancedByParticipantId`
   - `stepDistanceMm = 2`
   - `staircaseStartDistanceMm = 0`
   - `maxReversals = 7`
   - `discardFirstReversal = true`
   - `includeAscendingUntilTwo = false`
3. With `participantId = P001`, enter Play Mode and confirm experimenter view shows block 1 as `Position (CPC)`.
4. Stop Play Mode, set `participantId = P002`, enter Play Mode, and confirm block 1 is `Strength (CSC)`.
5. In participant view, confirm a plain white background, black text, no old rectangles, no 3D scene, no clipped bottom line, and no method/distance/radius/height/debug values.
6. During a trial, confirm participant text shows `Part x / 2`, `Trial N`, the stroke instruction, response options, and a visible `Selected:` line.
7. Press Tab for experimenter view and confirm the 3D preview is upper-left, participant preview is upper-right, debug text is readable in the lower-right, and no participant text leaks into lower-left/lower-middle areas.
8. For staircase behavior, confirm `One surface` increases distance, `Two surfaces` decreases distance, reversals increment only when response direction changes, the block ends after 7 reversals, and the threshold is the mean of reversals excluding the first.
9. Confirm per-trial and summary CSV files include participant ID, method-order fields, method block index/count, actual method, legacy label, protocol, reversals, and threshold fields.

## Requested verification mapping
- Default two blocks: `ToH_MinimalValidation` creates exactly one staircase block for Position and one for Strength.
- P001/P002 order: `BalancedByParticipantId` parses trailing participant digits; odd means Position-first, even means Strength-first.
- Participant view: white full-screen UI background and transparent text panel hide scene visuals without black masks.
- Experimenter view: camera viewport is serialized to upper-left; participant preview/status/debug panels are constrained to the right side.
- Staircase: direction is derived from response (`One=+1`, `Two=-1`); reversal count increments only when direction changes; completion requires `maxReversals`.
- CSV: trial and summary rows include `conditionPreset`, `methodOrderMode`, `methodOrderIndex`, `methodBlockIndex`, `methodBlockCount`, `method`, `legacyMethodLabel`, `protocol`, and threshold/reversal fields.

## Send-call-rate estimate
- Tactile rendering defaults remain `Frequency = 5 Hz`, `PointsPerCycle = 100`, `SampleIndex`, `SpatialUniform`, and `NoAwaitFireAndForget`.
- Active in-range trials request about `5 * 100 = 500` focus enqueue attempts per second.
- `resendStaticEveryLoop` remains false by default, so `Static(255)` is not resent every loop.

## Remaining uncertainty
- Unity import/play-mode compilation was not run because it would write to ignored Unity-generated folders such as `Library` and `Logs`.
- AUTD/TwinCAT runtime behavior still needs verification on the actual hardware stack.
