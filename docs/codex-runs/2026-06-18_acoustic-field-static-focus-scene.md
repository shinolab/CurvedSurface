# Acoustic Field Measurement Static Focus Scene

Date: 2026-06-18
Project root: `D:\somei\unity\AUTDv29-CurveSurfaces\CurvedSurface`

## Edited files

- `Assets/Scripts.meta`
  - Added Unity folder metadata for the new top-level `Assets/Scripts/` folder.
- `Assets/Scripts/AcousticFieldMeasurement.meta`
  - Added Unity folder metadata for the new measurement script folder.
- `Assets/Scripts/AcousticFieldMeasurement/AcousticFieldMeasurementStaticFocusController.cs`
  - Added the Day1 static-focus controller.
  - Opens the existing TwinCAT link with `AUTD3Device` objects ordered by `ID`.
  - Requires 12 detected devices by default.
  - Starts with `Static(0)` and does not output until Space is pressed.
  - Sends carrier-only static focus using `Static(255)` plus `FocusOption.Intensity`.
  - Supports Space toggle, Esc stop, 1-6 amplitude presets, and optional Left/Right focus-X adjustment.
  - Writes event CSV rows to `_outputs/AcousticFieldMeasurement/day1/summary/unity_static_focus_events.csv`.
- `Assets/Scripts/AcousticFieldMeasurement/AcousticFieldMeasurementStaticFocusController.cs.meta`
  - Added Unity script metadata with stable GUID for scene reference.
- `Assets/Scenes/AcousticFieldMeasurement_StaticFocus.meta`
  - Added Unity folder metadata for the new scene folder.
- `Assets/Scenes/AcousticFieldMeasurement_StaticFocus/AcousticFieldMeasurement_StaticFocus.unity`
  - Added the new Day1 scene by copying the existing 12-AUTD simple scene.
  - Replaced the sample controller with `AcousticFieldMeasurementStaticFocusController`.
  - Kept the existing 12 AUTD device placement and focus marker.
  - Removed the copied `Test`/`Scene2Reader` runtime position-loader object from this new scene.
  - Serialized default focus to `x=0 mm, y=0 mm, z=150 mm` and amplitude to `10%`.
- `Assets/Scenes/AcousticFieldMeasurement_StaticFocus/AcousticFieldMeasurement_StaticFocus.unity.meta`
  - Added Unity scene metadata with stable GUID.
- `docs/codex-runs/2026-06-18_acoustic-field-static-focus-scene.md`
  - Added this implementation report.

## Reason for changes

- The new scene is isolated under `Assets/Scenes/AcousticFieldMeasurement_StaticFocus/` so existing experiment scenes are not overwritten.
- The new script is isolated under `Assets/Scripts/AcousticFieldMeasurement/` and contains only static-focus measurement controls, not staircase, randomization, participant response, Dobot, PicoScope, LM, or AM logic.
- Existing amplitude behavior was matched to the project pattern: UI/Inspector uses percent, internal amplitude is `percent / 100`, and AUTD focus intensity is `(byte)(internal * 255)`.
- Carrier-only output uses `Static(255)` as the modulation gate and never sends `Sine`, so it avoids AM.

## Static verification done

- Confirmed the new scene has 12 `AUTD3Device` ID entries.
- Confirmed the new scene controller references GUID `6b86f9022f594b50933c1c4f6d6fa801`, the new script meta GUID.
- Confirmed the copied sample controller GUID is no longer referenced by the new scene.
- Confirmed no `Scene2Reader` or copied `Test` object remains in the new scene.
- Confirmed no new measurement files contain keywords for `Sine`, `GainSTM`, `LMRadius`, `Staircase`, `Randomization`, `Participant`, `Dobot`, `Pico`, `MovementGuide`, `Countdown`, or response flow.
- Confirmed the script contains `Static(0)`, `Static(255)`, `Focus`, `FocusOption`, `EmitIntensity`, Space, Esc, 1-6 presets, and the requested CSV header.
- Did not run Unity Editor or Play Mode from Codex, to avoid modifying `Library`, `Logs`, or hardware state.

## Manual verification steps in Unity

1. Open `D:\somei\unity\AUTDv29-CurveSurfaces\CurvedSurface` in Unity.
2. Open `Assets/Scenes/AcousticFieldMeasurement_StaticFocus/AcousticFieldMeasurement_StaticFocus.unity`.
3. Check the Console for compile errors or missing script warnings.
4. Select `AUTD3Controller` and verify Inspector fields: `focusXmm`, `focusYmm`, `focusZmm`, `amplitudePercent`, `expectedDeviceCount=12`.
5. Enter Play Mode with TwinCAT/AUTD ready and verify startup shows `Output: OFF`.
6. Confirm the overlay shows scene name, AUTD connection status, focus coordinates, amplitude percent, stimulus `Static focus / no AM / no LM`, last command timestamp, and key help.
7. Press Space and confirm `Output: ON`; verify the microphone/PicoScope sees the expected 40 kHz carrier focus.
8. Press Esc and confirm output stops immediately.
9. Press 1-6 and confirm amplitude changes to 10%, 20%, 40%, 60%, 80%, and 100%.
10. Optionally press Left/Right and Shift+Left/Right to move `focusXmm` by 1 mm or 10 mm.
11. Check `_outputs/AcousticFieldMeasurement/day1/summary/unity_static_focus_events.csv` for `scene_started`, `output_on`, `output_off`, and `amplitude_changed` rows.
12. Stop Play Mode and confirm an application/scene shutdown row is logged and AUTD is stopped.

## Send-call-rate estimate

- Idle OFF after startup: approximately 0 send calls/s after the startup `Static(0)` safety command; the script may issue it twice during open for safety.
- Space ON: 2 send calls once, `Static(255)` and `Focus`.
- Esc/OFF/scene shutdown: 1 send call once, `Static(0)`.
- Amplitude preset while ON: 2 send calls per key press, `Static(255)` and `Focus`.
- Focus-X adjustment while ON: 2 send calls per key press, `Static(255)` and `Focus`.
- There is no continuous LM/AM loop, so this scene should not generate the previous 500 Hz focus-send workload.

## Remaining uncertainty

- Unity import/compile and scene opening were not verified in the Editor in this run.
- AUTD/TwinCAT hardware connection and B&K/PicoScope measurement were not verified from Codex.
- The default focus is set to `x=0, y=0, z=150 mm` following the prompt example. If the Day1 coordinate convention should match the recent experiment plane, set the Inspector value accordingly before output.
- Existing unrelated dirty worktree changes were present before this task and were left untouched.
