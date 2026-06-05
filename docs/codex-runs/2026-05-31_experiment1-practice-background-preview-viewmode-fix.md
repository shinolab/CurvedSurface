# Experiment1 Practice Background / Preview / View Mode Fix

## Summary

Fixed the practice-flow display issues by adding a full-screen background clear camera, keeping registration isolated as a white full-screen input screen, switching the initial view mode to Participant, adding an Experimenter mode label, and allowing the participant preview finger to keep moving on the flat plane outside the convex surface.

## Edited files

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1SceneLayoutController.cs`
  - Added runtime `Experiment1BackgroundClearCamera`.
  - Added registration-specific camera layout.
  - Changed internal initial view mode to `Participant`.
  - Applies the practice participant `displayThetaMax` override to both curve and finger preview controllers.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1UIController.cs`
  - Changed default view mode to `Participant`.
  - Changed panel default alpha to opaque white.
  - Added a left-top `Experimenter mode` label shown only in Experimenter view outside registration.
  - Keeps registration full-screen and hides instruction/status/debug/mode-label panels during registration.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1TrialManager.cs`
  - Removed the forced switch back to Experimenter mode at registration entry.
  - Passes registration state to `Experiment1SceneLayoutController`.
  - Keeps `Practice1Ready` / `Practice2Ready` reference visibility from the previous practice-ready fix.
- `Assets/Scenes/Experiment1_OneCurveCurvature/FingerController1C2D_Experiment1.cs`
  - Removed the `-1..1` clamp from the normalized preview finger position so the finger continues onto the flat plane outside the convex surface.
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`
  - Set serialized `Experiment1UIController.viewMode` to `Participant`.
  - Set serialized `panelBackgroundColor` alpha to `1`.

## Background Remaining Cause And Fix

Cause: Practice participant view used a partial `virtualCamera.rect`. Unity only clears the camera rect, so pixels outside that rect could retain previous frames, other camera output, black bands, or registration UI remnants.

Fix: `Experiment1SceneLayoutController` now creates and keeps enabled a full-screen camera:

```text
Experiment1BackgroundClearCamera
clearFlags = SolidColor
backgroundColor = white
cullingMask = 0
rect = full screen
depth < virtualCamera/realCamera
```

This camera clears the full screen white every frame before the partial virtual/real cameras draw their regions.

## Registration Layout

Registration now uses:

```text
background clear camera: ON
virtualCamera: disabled
realCamera: disabled
registrationPanel: full-screen opaque white
instruction/status/debug/view-mode label: OFF
```

The participant-number input behavior is preserved:

```text
1 -> P001
3 -> P003
20 -> P020
sessionId = S001
```

## Initial View Mode

Default view mode is now `Participant` in both:

- `Experiment1UIController`
- `Experiment1SceneLayoutController`

The scene YAML also has `viewMode: 1`, matching `Participant`. `EnterParticipantRegistration()` no longer forces the UI to Experimenter view.

## Experimenter Mode Label

The runtime UI now creates `Experiment1ViewModeLabelPanel` with:

```text
Experimenter mode
```

It appears at the upper-left only when `viewMode == Experimenter` and registration is not active. It is hidden in Participant view and during Registration.

## Practice Ready

`Practice1Ready` and `Practice2Ready` continue to show the reference curve before AUTD output starts:

```text
PracticeReady:
  preview/reference visible
  AUTD inactive

PracticeActive:
  preview/reference visible
  AUTD active
```

## Finger Preview Tracking

Previously, the display remap clamped normalized finger position to `-1..1`, which made the preview finger stop at the convex surface edge.

The clamp was removed:

```csharp
var normalizedFingerX = (_fingerPosX - _manager.Gap) / tactileHalfFingerTravel;
```

The finger display still uses the same participant-preview `displayThetaMax = pi/4` geometry as the curve mesh, but it now keeps moving outside the convex region and falls back to the flat green plane there.

## CSV / Randomization Checks

Static checks performed:

- CSV header remains 27 columns.
- No AUTD diagnostic columns were added.
- `P001` has 48 rows and seed `260601001`.
- `P003` has 48 rows and seed `260601003`.
- `KeyCode.Tab` is not used for view switching.
- Toggle key remains `T`.
- Practice logging behavior was not changed.

## What Was Not Changed

- AUTD send mode
- NoAwait500Hz implementation
- `randomization_master.csv`
- Randomization loader schema
- Experiment CSV columns/order
- Main condition table
- Key-input mapping
- Reference-curve adjustment math
- Production `1Curve` / `2Curves`
- `Packages/`, `ProjectSettings/`, `UserSettings/`

## Manual Verification Steps

1. Open `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`.
2. Enter Play Mode and confirm the first view is Participant mode.
3. Confirm Registration is full-screen white and no preview/reference/debug/black bands are visible.
4. Enter `1` and continue; confirm `participantId=P001`, `sessionId=S001`, seed `260601001`.
5. Restart and enter `3`; confirm `participantId=P003`, `sessionId=S001`, seed `260601003`.
6. Confirm `Practice1Ready` and `Practice2Ready` show preview and reference before pressing Space/Keypad0.
7. Confirm AUTD is off during ready states and on during active practice.
8. Confirm background remnants do not appear in Practice, HeadphoneInstruction, or Main experiment transitions.
9. Move the finger/mouse beyond the convex surface in participant practice preview and confirm the finger keeps moving on the flat plane.
10. In Practice 2 participant preview, confirm the curve and finger are both aligned to the `pi/4` display curve while tactile output remains Practice 2 geometry.
11. Press `T`; confirm Experimenter view appears and the upper-left label says `Experimenter mode`.
12. Press `T` again; confirm Participant view returns. Confirm Tab does nothing.
13. Confirm practice trials are not saved and the first main CSV row is `trialIndex=1`.
14. Confirm CSV remains 27 columns and `endpointType` is populated.

## Send-call-rate estimate

No AUTD send logic was changed. The existing NoAwait500Hz target remains `5 Hz * 100 points/cycle = 500 focus sends/s`.

## Remaining uncertainty

- Unity Play Mode was not run from Codex, so the background-clear behavior and exact UI positions need editor confirmation.
- The finger preview change is visual-only by code inspection; the Practice 2 alignment should be checked visually while moving the finger/mouse across the surface and flat plane.
