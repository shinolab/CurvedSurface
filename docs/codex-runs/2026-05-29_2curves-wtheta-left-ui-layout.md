# 2Curves WTheta Left UI Layout Fix

Date: 2026-05-29

## Edited files

- `Assets/Scenes/2Curves/WTheta/Manager2C2D_WTheta.cs`
  - Changed only the left-side UI text assignment.
  - `textRadius` now acts as the main column: method, W, theta_max, Distance.
  - `textDepth` now acts as the derived column: r_c, h.
  - `textDistance` is treated as an optional legacy slot and cleared if assigned.
  - Removed Travel from the left-side UI text.
- `Assets/Scenes/2Curves/WTheta/2Curves_WTheta.unity`
  - Repositioned `TextRadius` and `TextDepth` into a compact two-column layout.
  - Reduced both column font sizes from 24 to 22.
  - Cleared and disabled the redundant `TextMethod` object.
  - Unassigned AUTDController's `textMethod` scene reference so it no longer writes a duplicate visible method label.

## UI objects found / changed / disabled

- `TextRadius`
  - Active.
  - Assigned to `Manager2C2D_WTheta.textRadius`.
  - Changed to Column 1 at anchored position `(-305, -76)`, size `(190, 96)`.
  - Displays: `Position/Strength`, `W`, `theta_max`, `Distance`.
- `TextDepth`
  - Active.
  - Assigned to `Manager2C2D_WTheta.textDepth`.
  - Changed to Column 2 at anchored position `(-130, -76)`, size `(150, 58)`.
  - Displays: `r_c`, `h`.
- `TextMethod`
  - Was active and assigned to `AUTDController2C2D_WTheta.textMethod`, causing duplicate `Position`/`Strength` display.
  - Now inactive, text cleared, and AUTDController scene reference set to null.
- Debug/runtime text
  - Left unchanged.

## Duplicate method removal

- The method label now appears only through `Manager2C2D_WTheta.textRadius`.
- The copied `TextMethod` object was the duplicate method display; it was disabled and unassigned.

## Final left UI layout

Column 1:

```text
Position
W: 30 mm
theta_max: 45°
Distance: 30.0 mm
```

Column 2:

```text
r_c: 21.2 mm
h: 6.2 mm
```

Travel is not shown on the left-side UI.

## Files intentionally not edited

- `Assets/Scenes/1Curve/WTheta/`
- `Assets/Scenes/2Curves/NoAwaitCompare/`
- Experiment 1 scenes
- Experiment 2 scenes
- `Assets/Scenes/2Curves/WTheta/AUTDController2C2D_WTheta.cs`
- `Assets/Scenes/2Curves/WTheta/FingerController2C2D_WTheta.cs`
- `Assets/Scenes/2Curves/WTheta/CurveController2C2D_WTheta.cs`
- `Assets/Scenes/2Curves/WTheta/PlaneController2C2D_WTheta.cs`
- `Packages/`
- `ProjectSettings/`
- `Library/`, `Temp/`, `Logs/`, `obj/`, `UserSettings/`

## Tactile/send/geometry confirmation

- No AUTD send code was edited.
- No W/theta formulas were edited.
- No LM settings were edited.
- No curve distance logic was edited.
- No Position Method or Strength Method logic was edited.
- No curve mesh, plane mesh, or finger visual scripts were edited.

## Static checks performed

- Confirmed `2Curves_WTheta.unity` has no `m_Script: {fileID: 0}` Missing Script marker.
- Confirmed the copied `TextMethod` object is inactive and cleared.
- Confirmed AUTDController's serialized `textMethod` reference is null in the scene.
- Confirmed no `Travel:` label remains in `2Curves_WTheta.unity` or `Manager2C2D_WTheta.cs`.
- `dotnet --list-sdks` returned no installed SDKs, so a shell `dotnet build` compile check was not available.
- Unity batchmode was not run because it would write generated data under forbidden folders such as `Library`/`Logs`.

## Manual verification steps

1. Open Unity project.
2. Open `Assets/Scenes/2Curves/WTheta/2Curves_WTheta.unity`.
3. Confirm Console has no compile errors.
4. Confirm no Missing Script.
5. Play scene.
6. Confirm the left-side UI shows only one method label.
7. Confirm the left-side UI is arranged as two columns:
   - Column 1: Position/Strength, W, theta_max, Distance
   - Column 2: r_c, h
8. Confirm Travel is not shown on the left-side UI.
9. Press Alpha0 and confirm the method label changes between Position and Strength without duplicating or overlapping.
10. Press Left/Right and confirm W updates.
11. Press Up/Down and confirm theta_max, r_c, h update.
12. Press A/D and confirm Distance updates.
13. Confirm NoAwait settings and tactile output were not affected.

## Remaining uncertainty

- Visual overlap with the AUTD device illustration must be confirmed in the Unity Game view because I did not run Unity.
- Compile acceptance must be confirmed in Unity, since no .NET SDK is installed for a shell compile check and Unity batchmode was avoided to respect the no-`Library`/`Logs` rule.
