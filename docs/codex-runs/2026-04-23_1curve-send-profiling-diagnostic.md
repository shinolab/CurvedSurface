# 1Curve Diagnostic Send Path Profiling

## Summary
- Extended `1Curve_Diagnostic` so the existing duplicated diagnostic scene can further split the heavy `Send` path into:
  - pre-send compute
  - datagram object build
  - `controller.Send(...)` call time
  - post-send bookkeeping
- Added `sendProfilingMode`, LM/final position freeze controls, and debug feature toggles.
- Kept production `1Curve` scene/scripts untouched.

## Edited Files
- `Assets/Scenes/1Curve/Diagnostic/AUTDController1C2D_Diagnostic.cs`
  - Added send-path profiling, profiler modes, fixed/frozen LM options, debug toggles, overlay fields, CSV fields, and send-cost heuristics.
- `docs/codex-runs/2026-04-23_1curve-send-profiling-diagnostic.md`
  - Added this run report.

## Reason For Each Change
- `AUTDController1C2D_Diagnostic.cs`
  - Added `sendProfilingMode` so the same diagnostic scene can compare:
    - normal full send
    - build-only without send
    - focus-only send
    - static-only send
    - managed-object cached focus send
    - managed-object cached static+focus send
  - Added `freezeLmAtCurrentTheta`, `useFixedFinalPos`, and `fixedFinalPos` so we can check whether changing `finalPos` itself contributes to the observed send cost.
  - Added `buildSilencerDatagramInLoop` so silencer object build cost can be measured without adding a loop-time silencer send.
  - Added `enableOverlay`, `enableRuntimeMarkers`, `enableCsvLogging`, and `enableRingBufferLogging` so debug overhead can be compared directly.
  - Added timing fields for:
    - `preSendComputeMs`
    - `staticDatagramBuildMs`
    - `focusDatagramBuildMs`
    - `silencerDatagramBuildMs`
    - `sendCallMs`
    - `postSendBookkeepingMs`
    - `totalSendPathMs`
  - Added `sendCostHint` as a quick first-pass classifier.
  - Extended CSV export so offline comparison across send modes and debug toggles is possible.

## Send Profiling Modes
- `FullSend`
  - Current diagnostic behavior with the existing static/focus send rules preserved.
- `BuildOnly_NoSend`
  - Builds the same loop payload objects that `FullSend` would use, but skips `controller.Send(...)`.
- `FocusOnly_Send`
  - Sends focus only.
- `StaticOnly_Send`
  - Sends static only.
- `CachedFocus_Send`
  - Preserves the normal send pattern, but reuses the managed `Focus` object when `finalPos` and intensity are unchanged.
- `CachedStaticAndFocus_Send`
  - Preserves the normal send pattern and reuses both managed `Static` and `Focus` objects when possible.

## Debug Toggles
- `enableOverlay`
  - Shows or hides the on-screen diagnostics box.
- `enableRuntimeMarkers`
  - Enables or disables the runtime visualizer markers.
- `enableCsvLogging`
  - Controls shutdown CSV export.
- `enableRingBufferLogging`
  - Controls per-loop ring-buffer logging.
- `buildSilencerDatagramInLoop`
  - Builds the current silencer datagram every loop for cost measurement, but does not send it.

## Added Overlay Items
- `sendProfilingMode`
- `sendCostHint`
- `preSendComputeMs`
- `staticDatagramBuildMs`
- `focusDatagramBuildMs`
- `silencerDatagramBuildMs`
- `sendCallMs`
- `postSendBookkeepingMs`
- `totalSendPathMs`
- `freezeLmAtCurrentTheta`
- `useFixedFinalPos`
- debug toggle state

## Added CSV Columns
- `preSendComputeMs`
- `staticDatagramBuildMs`
- `focusDatagramBuildMs`
- `silencerDatagramBuildMs`
- `sendCallMs`
- `postSendBookkeepingMs`
- `totalSendPathMs`
- `sendProfilingMode`
- `sendCostHint`
- `freezeLmAtCurrentTheta`
- `useFixedFinalPos`
- `buildSilencerDatagramInLoop`
- `enableOverlay`
- `enableRuntimeMarkers`
- `enableCsvLogging`
- `enableRingBufferLogging`

## Datagram Reuse Note
- Installed AUTD3Sharp v29 allows C#-side object reuse for `Focus` and `Static`.
- However, `Sender.Send(...)` still calls `IDatagram.Ptr(Geometry)` on every send.
- Therefore the cached modes in this diagnostic mean:
  - managed-object reuse is reduced
  - native-side datagram conversion/send cost may still remain
- If cached modes reduce `focusDatagramBuildMs` but not `sendCallMs`, that points to `controller.Send(...)` and deeper link-side work as the dominant cost.

## Send-Call-Rate Estimate
- Baseline requested estimate shown in the overlay remains:
  - `requestedPointRate = Frequency * PointsPerCycle`
  - `requestedSendCallRate = requestedPointRate * (resendStaticEveryLoop ? 2 : 1)`
- Additional mode-specific steady-state interpretation:
  - `BuildOnly_NoSend`: loop-time send calls are intentionally `0`
  - `FocusOnly_Send`: about `1` send call per active loop
  - `StaticOnly_Send`: about `1` send call per loop
  - `FullSend` / `CachedFocus_Send` / `CachedStaticAndFocus_Send`:
    - with `resendStaticEveryLoop=true`, active loops are about `2` sends
    - with `resendStaticEveryLoop=false`, steady-state active loops are usually about `1` focus send plus occasional static transition sends

## Send Cost Hint Heuristic
- The current heuristic is intentionally simple:
  - build share `>55%` and others small => `Datagram-build-bound`
  - send-call share `>55%` and others small => `Send-call-bound`
  - bookkeeping share `>35%` and others modest => `Debug-overhead`
  - multiple non-trivial contributors => `Mixed`
  - otherwise => `Unclear`
- This is only a triage aid and should be read together with the raw milliseconds.

## Manual Verification Steps In Unity
1. Open `Assets/Scenes/1Curve/Diagnostic/1Curve_Diagnostic.unity`.
2. Use Preset `C` as the baseline.
3. Set:
   - `Frequency=15`
   - `PointsPerCycle=20`
   - `useFixedFingerX=true`
   - `sendProfilingMode=FullSend`
4. Run the baseline with:
   - `enableOverlay=true`
   - `enableRuntimeMarkers=true`
   - `enableCsvLogging=true`
   - `enableRingBufferLogging=true`
5. Record:
   - `actualLoopRate`
   - `preSendComputeMs`
   - `focusDatagramBuildMs`
   - `silencerDatagramBuildMs`
   - `sendCallMs`
   - `postSendBookkeepingMs`
   - `totalSendPathMs`
   - `sendCostHint`
6. Repeat with all debug toggles off.
7. Repeat with `sendProfilingMode=BuildOnly_NoSend`.
8. Repeat with `sendProfilingMode=FocusOnly_Send`.
9. Repeat with `sendProfilingMode=StaticOnly_Send`.
10. Repeat with `silencerMode=Disabled`.
11. Repeat with `buildSilencerDatagramInLoop=true`.
12. Repeat with `freezeLmAtCurrentTheta=true` or `useFixedFinalPos=true`.
13. Repeat with `sendProfilingMode=CachedFocus_Send` and `CachedStaticAndFocus_Send`.
14. If needed, combine with `timingDiagnosticMode=NoSend_NoWait` to re-check loop-only overhead.
15. Stop Play mode and inspect the generated CSV under `_outputs/1curve-diagnostic/`.

## How To Read The Result
- `BuildOnly_NoSend` still heavy:
  - object construction or pre-send compute is more suspicious than `controller.Send(...)`.
- `FocusOnly_Send` still heavy but `StaticOnly_Send` light:
  - focus path or gain-side send is the stronger suspect.
- `StaticOnly_Send` already heavy:
  - modulation/static send itself is also expensive.
- `CachedFocus_Send` cuts `focusDatagramBuildMs` but `sendCallMs` barely changes:
  - C# object construction is not the main bottleneck.
- `CachedStaticAndFocus_Send` barely changes anything:
  - native send/link-side synchronous cost is the stronger suspect.
- `silencerMode=Disabled` helps but `buildSilencerDatagramInLoop=true` is cheap:
  - runtime send cost is more likely affected by the silencer setting on the device/link side than by C# object construction.
- Debug toggles off improves loop rate and `postSendBookkeepingMs`:
  - diagnostic overhead is contributing materially.
- `freezeLmAtCurrentTheta` or `useFixedFinalPos` helps:
  - changing `finalPos` / focus payload content itself is contributing.

## Remaining Uncertainty
- Unity compile/runtime was not executed from this environment, so final verification still needs an in-Editor run.
- `CachedFocus_Send` and `CachedStaticAndFocus_Send` reuse managed C# objects only; they do not prove native-side datagram caching.
- Marker transform updates happen on the Unity main thread, while send timing is measured on the haptic loop thread, so marker toggles are best interpreted via end-to-end `actualLoopRate` and `postSendBookkeepingMs` together.
