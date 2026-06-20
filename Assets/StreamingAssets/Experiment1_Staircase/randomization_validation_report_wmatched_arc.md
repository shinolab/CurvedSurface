# WMatchedArc Randomization Validation Report

## Summary
- total rows: 2400
- participant count: 20
- each participant has 120 rows
- each participant-stage has 24 rows
- each participant-stage has 24 unique tracks
- each participant-stage has all W x theta x start combinations
- half-block failures: 0
- stage uniqueness failures: 0
- max W run: 3
- max theta run: 3
- max startType run: 2
- validation status: PASS

## R Range By W
| W | R_min | R_semicircle | R_max | LowStart |
|---:|---:|---:|---:|---:|
| 10 | 2.5 | 5 | 100 | 50 |
| 30 | 7.5 | 15 | 750 | 375 |
| 50 | 12.5 | 25 | 2000 | 1000 |

## Step Schedule
- initial: 0.10
- after 1st reversal: 0.05
- after 2nd reversal and later: 0.025

## Guide / Focus Profile
| W | guideRangeMm | guideHalfRangeMm | guideSpeedMmPerSec | guideRoundTrips | endpointPauseSec | hapticFocusSec |
|---:|---:|---:|---:|---:|---:|---:|
| 10 | 30 | 15 | 40 | 1.5 | 0.1 | 3.0 |
| 30 | 50 | 25 | 40 | 1.5 | 0.1 | 4.5 |
| 50 | 70 | 35 | 40 | 1.5 | 0.1 | 6.0 |

## HapticFocus Profile
- profile: `ByW_3_4p5_6`
- W=10 -> 3.0 sec
- W=30 -> 4.5 sec
- W=50 -> 6.0 sec
- `hapticFocusSec` and `hapticFocusSecThisTrial` are identical for every row.

## Half-Block Rule
- each 12-row half-block has W counts 10/30/50 = 4 each
- each 12-row half-block has theta counts 25/45/65/85 = 3 each
- each 12-row half-block has startType counts HighStart/LowStart = 6 each

## Issues
- none

## Note
- `guideCycles` is kept as the legacy integer column value `2`.
- `guideRoundTrips` is the active guide duration column and is `1.5` for every W.
