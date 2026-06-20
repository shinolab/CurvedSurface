# WMatchedArc guide speed investigation

## Summary
- No runtime files were changed.
- The guide circle uses a fixed physical/screen speed of `guideSpeedMmPerSec=40` for W10, W30, and W50.
- W10 feels faster because the guide bar is shorter, so the same 40 mm/s crosses a larger fraction of the bar per second.

## Evidence
- Movement code:
  - `MoveGuideRight()` adds `ResolveActiveGuideSpeedMmPerSec() * deltaTime`.
  - `MoveGuideLeft()` subtracts `ResolveActiveGuideSpeedMmPerSec() * deltaTime`.
- WMatched CSV values:
  - W10: `guideRangeMm=30`, `guideHalfRangeMm=15`, `guideSpeedMmPerSec=40`
  - W30: `guideRangeMm=50`, `guideHalfRangeMm=25`, `guideSpeedMmPerSec=40`
  - W50: `guideRangeMm=70`, `guideHalfRangeMm=35`, `guideSpeedMmPerSec=40`
- Display calibration:
  - `PxPerMm = 300 / 86.3 = 3.476`
  - Absolute red-circle speed is approximately `40 * 3.476 = 139 px/s` for every W.

## Per-W calculations
| W | guideRangeMm | speedMmPerSec | approx px/sec | bar length px | left-to-right time | normalized speed |
|---:|---:|---:|---:|---:|---:|---:|
| 10 | 30 | 40 | 139 | 104.3 | 0.75 s | 1.333 bars/s |
| 30 | 50 | 40 | 139 | 173.8 | 1.25 s | 0.800 bars/s |
| 50 | 70 | 40 | 139 | 243.3 | 1.75 s | 0.571 bars/s |

## MovementGuide duration
- Current profile uses `guideRoundTrips=1.5`, which is 3 half-trips.
- `endpointPauseSec=0.1` is applied per half-trip in the current duration estimate.
- W10: `3 * (30/40 + 0.1) = 2.55 s`
- W30: `3 * (50/40 + 0.1) = 4.05 s`
- W50: `3 * (70/40 + 0.1) = 5.55 s`

## Edited files
- `docs/codex-runs/2026-06-09_wmatched-guide-speed-investigation.md`
  - Reason: record investigation result.

## Manual verification steps in Unity
1. Run WMatchedArc and enable debug overlay.
2. Confirm `guideSpeedMmPerSec=40` for W10/W30/W50.
3. Confirm W10 guide bar is shorter and red circle crosses left-to-right in about 0.75 s.
4. Confirm W50 guide bar is longer and red circle crosses left-to-right in about 1.75 s.

## Send-call-rate estimate
- AUTD send path was not changed.
- This investigation concerns GUI guide speed only, not haptic send frequency.

## Remaining uncertainty
- Stopwatch/manual visual timing in Unity was not performed in this environment.
