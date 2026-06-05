# 2026-05-27 1Curve WTheta Scene

## Summary

Created a new isolated interactive 1-curve scene for the `W` and `p_theta` parameterization:

- Scene: `Assets/Scenes/1Curve/WTheta/1Curve_WTheta.unity`
- Scripts: `Assets/Scenes/1Curve/WTheta/*_WTheta.cs`

The scene was copied from `Assets/Scenes/1Curve/Revised/1Curve_Revised.unity` because that revised 1Curve variant already used the requested stable LM defaults:

- `Frequency = 4`
- `PointsPerCycle = 16`
- `LMRadius = 0.003`
- `thetaMode = SampleIndex`
- `pointSpacingMode = SpatialUniform`
- `resendStaticEveryLoop = false`

No production scene or production script was overwritten.

## Files Created Or Edited

- `Assets/Scenes/1Curve/WTheta/1Curve_WTheta.unity`
  - Copied from `1Curve_Revised.unity`.
  - Rewired Manager, AUTD, Finger, Curve, and Plane components to WTheta-specific scripts.
  - Assigned the existing scroll-view TextMeshPro content text as the live WTheta debug display.
  - Disabled the copied log-appending UI component on that scroll view so the parameter readout is not overwritten.

- `Assets/Scenes/1Curve/WTheta/Manager1C2D_WTheta.cs`
  - Owns `W`, `p_theta`, key controls, clamping, and derived geometry.
  - Cycles only `Position Convex` and `Strength Convex`.
  - Exposes compatibility properties used by the visual and haptic controllers: `CurveRadius`, `CurveHeightDepth`, `HalfCurveLength`, and `Delay`.

- `Assets/Scenes/1Curve/WTheta/AUTDController1C2D_WTheta.cs`
  - Implements the WTheta position and strength methods.
  - Preserves SampleIndex LM, SpatialUniform LM, Inspector-adjustable LM settings, and non-repeated `Static(255)`.
  - Displays runtime geometry, positions, amplitude, loop rate, and LM settings.

- `Assets/Scenes/1Curve/WTheta/FingerController1C2D_WTheta.cs`
  - Visualizes real and virtual finger positions for the convex WTheta geometry.

- `Assets/Scenes/1Curve/WTheta/CurveController1C2D_WTheta.cs`
  - Draws the derived convex arc from `a`, `r_c`, `h`, and `theta_max`.

- `Assets/Scenes/1Curve/WTheta/PlaneController1C2D_WTheta.cs`
  - Draws flat plane regions aligned to `x = -a` and `x = +a`.

- `Assets/Scenes/1Curve/WTheta/*.meta`
  - New Unity metadata GUIDs for the copied scene and new scripts.

- `docs/codex-runs/2026-05-27_1curve-wtheta-scene.md`
  - This report.

## Formulas Implemented

The manager computes:

```text
theta_max = 0.5 * PI * p_theta
a = W / 2
r_c = a / sin(theta_max)
h = a * tan(theta_max / 2)
D_arc = p_theta * PI * r_f
delta = r_f * sin(theta_max)
D_lat = 2 * delta
alpha = a / (a + delta)
actualFingerTravelWidth = 2 * (a + delta)
```

Mapping to existing concepts:

- `CurveRadius = r_c`
- `CurveHeightDepth = h`
- `HalfCurveLength = a`
- `Delay = alpha`

Default derived values for `W = 30 mm`, `p_theta = 0.50`, `r_f = 7.5 mm`:

- `a = 15.00 mm`
- `theta_max = 45.00 deg`
- `r_c = 21.21 mm`
- `h = 6.21 mm`
- `D_arc = 11.78 mm`
- `D_lat = 10.61 mm`
- `alpha = 0.7388`
- `actualFingerTravelWidth = 40.61 mm`

## Input Controls

- `LeftArrow`: decrease `W` by `5 mm`
- `RightArrow`: increase `W` by `5 mm`
- `DownArrow`: decrease `p_theta` by `0.05`
- `UpArrow`: increase `p_theta` by `0.05`
- `Alpha0` / `Keypad0`: cycle method

Only these methods are implemented:

- `0`: `Position Convex`
- `1`: `Strength Convex`

## Haptic Behavior

Position method:

```text
surfaceX = alpha * fingerX
active if abs(surfaceX) <= a
relX = fingerX - surfaceX
focusY = r_f - sqrt(max(0, r_f^2 - relX^2))
centerPos = Vector3(surfaceX, focusY, 0) + PlaneYZ
amp = 1
finalPos = centerPos + Vector3(0, 0, lmOffsetZ)
```

Strength method:

```text
surfaceX = alpha * fingerX
centerPos = Vector3(fingerX, 0, 0) + PlaneYZ
theta = asin(clamp(surfaceX / r_c, -1, 1))
pressureNorm = clamp01(1 - abs(theta) / theta_max)
amp = sqrt(pressureNorm)
finalPos = centerPos + Vector3(0, 0, lmOffsetZ)
```

The AUTD output sends `Static(255)` only when entering active output unless `resendStaticEveryLoop` is explicitly enabled in the Inspector. It sends `Static(0)` when inactive.

## UI Values Added

The existing TextMeshPro labels show:

- `W`
- `p_theta`
- method label

The scroll-view TextMeshPro debug readout shows:

- method and active state
- `W`, `p_theta`, `a`, `theta_max`
- `D_arc`, `D_lat`, `r_c`, `h`
- `Delay/alpha`
- actual finger-center travel width
- `fingerX`, `surfaceX`
- `centerPos`, `finalPos`, `amp`
- strength-profile theta and LM theta
- `actualLoopRate`
- `effectiveLmFrequencyHz`
- LM settings and warnings

## Send-Call-Rate Estimate

With defaults:

- Requested LM point rate: `Frequency * PointsPerCycle = 4 * 16 = 64 focus sends/sec` while active.
- Target effective LM frequency: `4 Hz`.
- Static modulation calls are not resent every loop; expected extra calls are one `Static(255)` when active output starts and one `Static(0)` when output stops.

## Validation Performed

- Confirmed the copied scene references only the new WTheta script GUIDs for Manager, AUTD, Finger, Curve, and Plane.
- Confirmed no old 1Curve script GUIDs remain in the copied WTheta scene for those components.
- Confirmed only two WTheta methods are present in the new scripts.
- Confirmed the default formula values by calculation.

I did not run Unity compilation. Local tooling blockers:

- `dotnet build` could not run because no .NET SDK is installed on PATH.
- `MSBuild` failed before compilation due access denied under `C:\Users\zsome\AppData\Local\Microsoft SDKs`.
- I did not launch Unity in batchmode because the project instructions say not to edit `Library`, and opening Unity would likely update generated Library state.

## Manual Unity Verification Steps

1. Open `Assets/Scenes/1Curve/WTheta/1Curve_WTheta.unity`.
2. Confirm there are no compile errors.
3. Confirm no Missing Script components.
4. Press Play.
5. Confirm current `W` and `p_theta` are displayed.
6. Press Left/Right arrows and confirm:
   - `W` changes.
   - `a` changes as `W / 2`.
   - `r_c` and `h` update.
   - visual curve width changes.
7. Press Up/Down arrows and confirm:
   - `p_theta` changes.
   - `theta_max` changes.
   - `r_c` and `h` update.
   - visual curve becomes flatter/steeper accordingly.
8. Press Alpha0 / Keypad0 and confirm:
   - method switches only between `Position Convex` and `Strength Convex`.
9. In Position Method:
   - `centerPos.x` follows `surfaceX = alpha * fingerX`.
   - `centerPos.y` follows the finger-contact geometry.
   - `amp` stays `1.0` while active.
10. In Strength Method:
   - `centerPos.x` follows `fingerX`.
   - `centerPos.y` stays at the fingerpad center plane.
   - `amp` varies by `theta / theta_max`.
11. Confirm AUTD output turns off or becomes inactive outside the stimulus region.
12. Confirm stable LM behavior is preserved:
   - `SampleIndex`
   - `SpatialUniform`
   - no `Static(255)` resend every loop

## Remaining Uncertainty

- Unity compile and Missing Script checks still need to be performed in the Editor.
- The base scene uses the same mouse/fixed-X input pattern as the revised 1Curve scene. I did not find a separate sensor-specific 1Curve input source in the inspected stable interactive scenes.
- No CSV logger was added because the chosen revised base scene does not include CSV logging; the requested values are included in the TextMeshPro debug UI.
