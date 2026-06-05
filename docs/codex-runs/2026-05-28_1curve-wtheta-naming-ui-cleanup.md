# 2026-05-28 1Curve WTheta Naming And UI Cleanup

## Summary

Cleaned up the WTheta-only 1Curve scene and scripts so the scene now presents the parameterization as `W`, `HalfStimulusWidth`, and user-facing `theta_max` degrees. The haptic geometry and behavior were kept the same.

## Files Edited

- `Assets/Scenes/1Curve/WTheta/Manager1C2D_WTheta.cs`
  - Replaced the controlled `p_theta` field with `thetaMaxDeg`.
  - Added `HalfStimulusWidth` as the primary half-width property.
  - Kept `HalfCurveLength` and `HalfExploreLength` only as read-only legacy aliases.
  - Updated compact parameter labels to show `W`, `theta_max`, `r_c`, and `h`.

- `Assets/Scenes/1Curve/WTheta/AUTDController1C2D_WTheta.cs`
  - Simplified method labels to `Position` and `Strength`.
  - Added `P_angle` tracking for Strength mode.
  - Updated detailed debug names to `stimulusWidthMm`, `halfStimulusWidthMm`, and `theta_max`.
  - Kept `amp` displayed separately from `P_angle`.

- `Assets/Scenes/1Curve/WTheta/1Curve_WTheta.unity`
  - Updated initial compact UI text.
  - Widened compact TextMeshPro fields and gave the parameter fields enough height for two-line labels.

## Naming Changes

Primary WTheta naming is now:

- `StimulusWidth`
- `HalfStimulusWidth`
- `theta_max`
- `r_c`
- `h`

Compatibility aliases kept in `Manager1C2D_WTheta.cs`:

```csharp
public float HalfCurveLength => HalfStimulusWidth;
public float HalfExploreLength => HalfStimulusWidth;
```

WTheta-specific scripts now read `manager.HalfStimulusWidth`.

## UI Changes

The lower-left compact UI now uses:

```text
Position
W: 30 mm
theta_max: 45 deg
r_c: 21.2 mm
h: 6.2 mm
```

Strength mode uses `Strength` as the method label. The detailed debug UI reports:

```text
P_angle=...
amp=...
```

`P_angle` is the normalized angle-based pressure/radiation-force profile. `amp` is the emitted amplitude-like value sent to `FocusOption.Intensity`.

## Formulas Used

```text
W = stimulusWidth
a = W / 2 = HalfStimulusWidth
theta_max = thetaMaxDeg * Deg2Rad
p_theta = thetaMaxDeg / 90

r_c = a / sin(theta_max)
h = a * tan(theta_max / 2)
D_arc = p_theta * PI * r_f
delta = r_f * sin(theta_max)
D_lat = 2 * delta
alpha = a / (a + delta)
actualFingerTravelWidth = 2 * (a + delta)
```

Strength mode still computes:

```text
phi = asin(clamp(surfaceX / r_c, -1, 1))
P_angle = clamp01(1 - abs(phi) / theta_max)
amp = sqrt(P_angle)
```

## Manual Verification Steps

1. Open `Assets/Scenes/1Curve/WTheta/1Curve_WTheta.unity`.
2. Confirm no compile errors.
3. Confirm no Missing Script components.
4. Press Play.
5. Confirm compact lower-left UI shows `Position` or `Strength`, `W`, `theta_max`, `r_c`, and `h`.
6. Confirm `Position Convex` and `Strength Convex` no longer appear in the compact UI.
7. Press Left/Right and confirm `W`, `halfStimulusWidthMm`, and the visual width change.
8. Press Up/Down and confirm `theta_max`, `r_c`, `h`, and visual curvature change.
9. Press `0` / `Keypad0` and confirm the method cycles only between `Position` and `Strength`.
10. In debug UI, confirm no `HalfCurveLength` label appears and `halfStimulusWidthMm` appears.
11. In debug UI, confirm `theta_max` appears in degrees.
12. In Strength mode, confirm `P_angle` is near 100% at the center and approaches 0% near stimulus edges.
13. Confirm `amp = sqrt(P_angle)` is displayed separately and is not labeled as strength.
14. In Position mode, confirm `amp` remains 1 while active.

## Validation Performed

- Static-searched WTheta files for old compact labels and old debug labels.
- Confirmed `HalfCurveLength` and `HalfExploreLength` remain only as compatibility aliases.
- Confirmed WTheta scene still references WTheta script GUIDs for Manager, AUTD, Finger, Curve, and Plane.

## Remaining Uncertainty

- Unity Editor compile and Missing Script checks still need to be run manually.
- No production scene/script, `Packages`, or `ProjectSettings` files were intentionally modified.
