# 1Curve Diagnostic Timing Breakdown

## Summary
- Extended `1Curve_Diagnostic` to break each logical loop into `wait`, `compute`, and `send`.
- Added `timingDiagnosticMode` to isolate the contribution of `Send` and wait logic to the observed `actualLoopRate` plateau.
- Added timing breakdown values to both the on-screen overlay and CSV export.
- Kept production `1Curve` scene/scripts untouched.

## Edited Files
- `Assets/Scenes/1Curve/Diagnostic/AUTDController1C2D_Diagnostic.cs`
  - Added timing breakdown measurement and timing diagnostic modes.
- `docs/codex-runs/2026-04-23_1curve-timing-diagnostic.md`
  - Added this run report.

## Reason For Each Change
- `AUTDController1C2D_Diagnostic.cs`
  - Added `timingDiagnosticMode` so the same duplicated diagnostic scene can be used to compare:
    - normal loop behavior
    - wait-only cost
    - send-only cost
    - loop/compute-only cost
  - Added per-loop timing measurement for:
    - `totalLoopMs`
    - `computeMs`
    - `sendMs`
    - `staticSendMs`
    - `focusSendMs`
    - `requestedWaitMs`
    - `actualWaitMs`
    - `loopOverrunMs`
    - `targetIntervalMs`
    - `effectiveLmFrequencyHz`
  - Added `bottleneckHint` as a quick first-pass classification to reduce guesswork during live runs.
  - Extended CSV export so offline comparison across points-per-cycle and timing modes is possible.

## Timing Diagnostic Modes
- `Normal`
  - Current diagnostic loop with both wait and send enabled.
- `NoSend_KeepWait`
  - Loop still paces itself to the requested interval, but skips loop-time sends.
  - Useful for checking whether the wait/scheduling side alone is capping the loop.
- `Send_NoWait`
  - Loop still computes and sends, but does not pace itself with wait logic.
  - Useful for checking whether synchronous `Send` cost alone is capping the loop.
- `NoSend_NoWait`
  - Loop skips send and pacing waits.
  - Compute still runs so `computeMs` remains observable, but send/wait costs are removed from the loop.

## Added Overlay Items
- `timingDiagnosticMode`
- `effectiveLmFrequencyHz`
- `bottleneckHint`
- `totalLoopMs`
- `computeMs`
- `sendMs`
- `staticSendMs`
- `focusSendMs`
- `targetIntervalMs`
- `requestedWaitMs`
- `actualWaitMs`
- `loopOverrunMs`

## Added CSV Columns
- `totalLoopMs`
- `computeMs`
- `sendMs`
- `staticSendMs`
- `focusSendMs`
- `requestedWaitMs`
- `actualWaitMs`
- `loopOverrunMs`
- `targetIntervalMs`
- `effectiveLmFrequencyHz`
- `timingDiagnosticMode`
- `bottleneckHint`

## Send-Call-Rate Estimate
- The requested estimate remains:
  - `requestedPointRate = Frequency * PointsPerCycle`
  - `requestedSendCallRate = requestedPointRate * (resendStaticEveryLoop ? 2 : 1)`
- Timing diagnostic modes do not change the theoretical requested rate fields.
- In `NoSend_*` modes, the loop intentionally skips loop-time sends even though the theoretical requested rate is still shown for comparison.

## Bottleneck Hint Heuristic
- The current heuristic is intentionally simple:
  - if `sendMs / totalLoopMs > 0.55` and wait share is small => `Send-bound`
  - if `actualWaitMs / totalLoopMs > 0.55` and send share is small => `Wait-bound`
  - if both are at least `0.25` => `Mixed`
  - otherwise => `Unclear`
- This is only a quick triage hint, not a final conclusion.

## Manual Verification Steps In Unity
1. Open `Assets/Scenes/1Curve/Diagnostic/1Curve_Diagnostic.unity`.
2. Use Preset `C` as the baseline.
3. Set `PointsPerCycle` to one of the observed values such as `20`, `16`, `12`, or `10`.
4. Run with `timingDiagnosticMode=Normal`.
5. Record overlay or CSV values for:
   - `actualLoopRate`
   - `totalLoopMs`
   - `computeMs`
   - `sendMs`
   - `requestedWaitMs`
   - `actualWaitMs`
   - `loopOverrunMs`
   - `effectiveLmFrequencyHz`
   - `bottleneckHint`
6. Repeat with `timingDiagnosticMode=NoSend_KeepWait`.
7. Repeat with `timingDiagnosticMode=Send_NoWait`.
8. Repeat with `timingDiagnosticMode=NoSend_NoWait`.
9. Stop Play mode and inspect the generated CSV under `_outputs/1curve-diagnostic/`.

## How To Read The Result
- If `NoSend_KeepWait` still stays around `70–90 Hz`:
  - the bottleneck is likely on the wait/scheduling side or general PC-side pacing side.
- If `Send_NoWait` stays around `70–90 Hz`:
  - synchronous `Send` is a likely bottleneck.
- If `NoSend_NoWait` becomes much faster than `Normal`:
  - the plateau is not pure compute overhead; send and/or wait is the main cause.
- If `NoSend_NoWait` is also unexpectedly low:
  - compute cost or broader thread/runtime overhead is still significant.
- If `sendMs` is small but `actualWaitMs` is large:
  - likely `Wait-bound`.
- If `actualWaitMs` is near zero but `sendMs` dominates:
  - likely `Send-bound`.
- If both are non-trivial:
  - likely `Mixed`.

## Remaining Uncertainty
- Unity compile/runtime was not executed from this environment, so final verification still needs an in-Editor run.
- `NoSend_NoWait` still keeps the compute path active so that `computeMs` remains meaningful; it is therefore “send/wait removed” rather than literally zero-work loop overhead.
- The current `bottleneckHint` is a heuristic and should be interpreted together with the raw timing numbers, not instead of them.
