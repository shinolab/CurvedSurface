# 1Curve Diagnostic BuildOnly_NoSend Fix

## Summary
- Checked only the `BuildOnly_NoSend` path in `1Curve_Diagnostic`.
- Confirmed the haptic loop branch itself already skipped loop-time `Static` / `Focus` sends.
- Fixed the inconsistent behavior by clearing previously latched output when entering or starting in `BuildOnly_NoSend`, and by suppressing non-loop `ApplySilencer(force:false)` sends while that mode is active.

## Edited Files
- `Assets/Scenes/1Curve/Diagnostic/AUTDController1C2D_Diagnostic.cs`
  - Added a small helper to clear latched output once for `BuildOnly_NoSend`, zeroed the visible send counters, and skipped loop-external silencer apply while the mode is active.
- `docs/codex-runs/2026-04-23_1curve-build-only-nosend-fix.md`
  - Added this run report.

## What Was Causing It
- In the loop itself, `BuildOnly_NoSend` already avoided `controller.Send(...)` for `Static` and `Focus`.
- The inconsistency came from outside that loop:
  - `Awake()` primes `Static(255)` once at startup.
  - If the scene starts directly in `BuildOnly_NoSend`, the mode-change handler does not fire, so that previously latched output may remain.
  - `ApplySilencer(force:false)` could also still send on the main thread while `BuildOnly_NoSend` was selected.
- So the remaining touch sensation was more consistent with previously latched state and side-path sends than with the loop branch itself.

## What Changed
- Added `EnsureBuildOnlyNoSendState(...)` and call it:
  - once on `Start()` if the scene is already in `BuildOnly_NoSend`
  - once when switching into `BuildOnly_NoSend`
  - during `Update()` while `BuildOnly_NoSend` stays active
- That helper:
  - sends `Static(0)` once to clear prior latched output
  - forces `_isStaticEnabled=false`
  - resets the visible loop send counters/timers to zero:
    - `sendCallsThisLoop`
    - `sendMs`
    - `sendCallMs`
    - `staticSendMs`
    - `focusSendMs`
- While `BuildOnly_NoSend` is active, `ApplySilencer(force:false)` is skipped so the mode does not keep sending from that side path.
- Added a short overlay note that explicitly says `BuildOnly_NoSend` is active and loop send is suppressed.

## BuildOnly_NoSend Overlay Checks
- `sendProfilingMode=BuildOnly_NoSend`
- `sendCallsThisLoop=0`
- `sendCallMs=0`
- `staticSendMs=0`
- `focusSendMs=0`
- `BuildOnly_NoSend active: loop send suppressed...`

## Manual Verification Steps In Unity
1. Open `Assets/Scenes/1Curve/Diagnostic/1Curve_Diagnostic.unity`.
2. Set `sendProfilingMode=BuildOnly_NoSend` before entering Play mode.
3. Confirm no touch sensation remains after startup settles.
4. Check the overlay shows:
   - `sendCallsThisLoop=0`
   - `sendCallMs=0`
   - `staticSendMs=0`
   - `focusSendMs=0`
5. Switch from `FullSend` to `BuildOnly_NoSend` during Play mode.
6. Confirm the touch stops and the same overlay fields return to zero immediately.
7. Stop Play mode and inspect the CSV under `_outputs/1curve-diagnostic/`.
8. Confirm rows with `sendProfilingMode=BuildOnly_NoSend` also keep:
   - `sendCallsThisLoop=0`
   - `sendCallMs=0`
   - `staticSendMs=0`
   - `focusSendMs=0`

## Send-Call-Rate Note
- The displayed theoretical `requestedSendCallRate` formula was not changed in this fix.
- For `BuildOnly_NoSend`, the important verification is the measured loop fields:
  - `sendCallsThisLoop=0`
  - `sendCallMs=0`

## Remaining Uncertainty
- Unity compile/runtime was not executed from this environment, so final confirmation still needs an in-Editor run.
- There is still a one-time clear send (`Static(0)`) when entering or starting in `BuildOnly_NoSend`; this is intentional to remove previously latched output and is not part of the profiled loop send path.
