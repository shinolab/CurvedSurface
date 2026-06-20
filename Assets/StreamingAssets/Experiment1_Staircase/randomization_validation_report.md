# Experiment1 Staircase PositionGuide Randomization Validation

- profile: Experiment1_260608_PositionOnly_R5_R2000_Theta25_45_65_85_Guide_ResponseRemap
- csv: D:/somei/unity/AUTDv29-CurveSurfaces/CurvedSurface/Assets/StreamingAssets/Experiment1_Staircase/randomization_master.csv
- participants: 20 (P001-P020)
- rows: 2400
- rows per participant: 120
- stages per participant: 5
- tracks per stage: 24
- methods: Position only
- MovementGuide speed: 40.0 mm/sec
- MovementGuide guide cycles: 2
- HapticFocus duration: 7.0 sec
- W values: [10.0, 30.0, 50.0]
- theta values: [25.0, 45.0, 65.0, 85.0]
- start values: ['HighStart', 'LowStart']

## Mapping Checks

- R=5 mm -> x=0.000000000
- R=25 mm -> x=0.268621787
- R=1000 mm -> x=0.884310893
- R=2000 mm -> x=1.000000000
- HighStart: R=25 mm, x=0.268621787
- LowStart: R=1000 mm, x=0.884310893

## Balance Checks

- per participant-stage: all 24 W x theta x start tracks appear exactly once
- each 12-row half-block: W counts are 4/4/4, theta counts are 3/3/3/3, start counts are 6/6
- maximum W run length: 3
- maximum theta run length: 3
- maximum start run length: 2

## Result

PASS
