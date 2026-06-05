# Experiment1 Randomization Validation Report

## Summary

Generated at: 2026-05-29 20:20:51 +09:00
Total participants: 20
Trials per participant: 48
Total rows: 960
Base seed: 260601000
Candidate count per participant: 20000
Minimum Low/High distance: 8
Elapsed seconds: 36.23
Output CSV path: Assets/StreamingAssets/Experiment1/randomization_master.csv
Output validation report path: Assets/StreamingAssets/Experiment1/randomization_validation_report.md

Scoring: lower is better. The score includes max-run penalties, early W/theta balance penalties, and a first-trial-method target penalty. Half-balance is enforced by design because one start from each tactile condition is placed in trials 1-24 and the other in trials 25-48.

## Hard Constraint Check

| Check | Result |
|---|---:|
| Each participant has 48 trials | Pass |
| Each participant has all 48 conditionIds exactly once | Pass |
| Each participant has all 24 tactileConditionIds exactly twice | Pass |
| Each tactileConditionId has one LowStart and one HighStart per participant | Pass |
| Method counts per participant are 24 / 24 | Pass |
| Start counts per participant are 24 / 24 | Pass |
| W counts per participant are 16 / 16 / 16 | Pass |
| Theta counts per participant are 12 / 12 / 12 / 12 | Pass |
| Low/High distance >= 8 for each tactileConditionId | Pass |
| LowFirst / HighFirst is 10 / 10 for each tactileConditionId across 20 participants | Pass |

## Participant-Level Summary

| participantId | randomSeed | maxRunMethod | maxRunW | maxRunTheta | maxRunStart | minLowHighDistance | firstTrialMethod | earlyWCounts | earlyThetaCounts | score |
|---|---:|---:|---:|---:|---:|---:|---|---|---|---:|
| P001 | 260601001 | 3 | 3 | 2 | 3 | 8 | Strength | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 11 |
| P002 | 260601002 | 3 | 3 | 3 | 4 | 8 | Position | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 13 |
| P003 | 260601003 | 4 | 2 | 2 | 4 | 8 | Strength | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 12 |
| P004 | 260601004 | 3 | 3 | 3 | 4 | 9 | Position | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 13 |
| P005 | 260601005 | 4 | 3 | 2 | 4 | 15 | Strength | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 13 |
| P006 | 260601006 | 4 | 3 | 2 | 4 | 8 | Position | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 13 |
| P007 | 260601007 | 4 | 4 | 2 | 3 | 12 | Position | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 13 |
| P008 | 260601008 | 4 | 3 | 2 | 3 | 12 | Strength | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 12 |
| P009 | 260601009 | 4 | 3 | 2 | 3 | 8 | Position | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 12 |
| P010 | 260601010 | 4 | 3 | 2 | 4 | 8 | Position | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 13 |
| P011 | 260601011 | 3 | 3 | 3 | 4 | 8 | Position | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 13 |
| P012 | 260601012 | 3 | 3 | 2 | 3 | 9 | Strength | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 11 |
| P013 | 260601013 | 4 | 4 | 2 | 3 | 10 | Strength | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 13 |
| P014 | 260601014 | 4 | 3 | 2 | 3 | 11 | Strength | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 12 |
| P015 | 260601015 | 3 | 3 | 2 | 4 | 9 | Strength | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 12 |
| P016 | 260601016 | 3 | 2 | 2 | 4 | 9 | Strength | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 11 |
| P017 | 260601017 | 4 | 3 | 2 | 3 | 9 | Strength | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 12 |
| P018 | 260601018 | 4 | 3 | 2 | 3 | 9 | Position | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 12 |
| P019 | 260601019 | 4 | 3 | 2 | 3 | 10 | Position | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 12 |
| P020 | 260601020 | 3 | 3 | 2 | 3 | 10 | Position | 10:4; 30:4; 50:4 | 22.5:3; 45.0:3; 67.5:3; 90.0:3 | 11 |

## Across-Participant Summary

### First Trial Method Counts

Position: 10
Strength: 10

### Condition Half Counts

| conditionId | firstHalfCount | secondHalfCount |
|---:|---:|---:|
| 1 | 10 | 10 |
| 2 | 10 | 10 |
| 3 | 10 | 10 |
| 4 | 10 | 10 |
| 5 | 10 | 10 |
| 6 | 10 | 10 |
| 7 | 10 | 10 |
| 8 | 10 | 10 |
| 9 | 10 | 10 |
| 10 | 10 | 10 |
| 11 | 10 | 10 |
| 12 | 10 | 10 |
| 13 | 10 | 10 |
| 14 | 10 | 10 |
| 15 | 10 | 10 |
| 16 | 10 | 10 |
| 17 | 10 | 10 |
| 18 | 10 | 10 |
| 19 | 10 | 10 |
| 20 | 10 | 10 |
| 21 | 10 | 10 |
| 22 | 10 | 10 |
| 23 | 10 | 10 |
| 24 | 10 | 10 |
| 25 | 10 | 10 |
| 26 | 10 | 10 |
| 27 | 10 | 10 |
| 28 | 10 | 10 |
| 29 | 10 | 10 |
| 30 | 10 | 10 |
| 31 | 10 | 10 |
| 32 | 10 | 10 |
| 33 | 10 | 10 |
| 34 | 10 | 10 |
| 35 | 10 | 10 |
| 36 | 10 | 10 |
| 37 | 10 | 10 |
| 38 | 10 | 10 |
| 39 | 10 | 10 |
| 40 | 10 | 10 |
| 41 | 10 | 10 |
| 42 | 10 | 10 |
| 43 | 10 | 10 |
| 44 | 10 | 10 |
| 45 | 10 | 10 |
| 46 | 10 | 10 |
| 47 | 10 | 10 |
| 48 | 10 | 10 |

### Tactile Pair-Order Counts

| tactileConditionId | LowFirst count | HighFirst count |
|---:|---:|---:|
| 1 | 10 | 10 |
| 2 | 10 | 10 |
| 3 | 10 | 10 |
| 4 | 10 | 10 |
| 5 | 10 | 10 |
| 6 | 10 | 10 |
| 7 | 10 | 10 |
| 8 | 10 | 10 |
| 9 | 10 | 10 |
| 10 | 10 | 10 |
| 11 | 10 | 10 |
| 12 | 10 | 10 |
| 13 | 10 | 10 |
| 14 | 10 | 10 |
| 15 | 10 | 10 |
| 16 | 10 | 10 |
| 17 | 10 | 10 |
| 18 | 10 | 10 |
| 19 | 10 | 10 |
| 20 | 10 | 10 |
| 21 | 10 | 10 |
| 22 | 10 | 10 |
| 23 | 10 | 10 |
| 24 | 10 | 10 |

## Warnings

None.
