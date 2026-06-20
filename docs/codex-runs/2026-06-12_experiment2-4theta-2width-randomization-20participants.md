# Experiment2 4Theta 2Width Randomization 20 Participants

Date: 2026-06-12

## Edited files

- `CurvedSurface/scripts/generate_experiment2_toh_4theta_2width_double_staircase_randomization.ps1`
- `CurvedSurface/Assets/StreamingAssets/Experiment2_ToH_4Theta_2Width_DoubleStaircase/randomization_master_experiment2_4theta_2width_double_staircase.csv`
- `CurvedSurface/Assets/StreamingAssets/Experiment2_ToH_4Theta_2Width_DoubleStaircase/randomization_validation_report_experiment2_4theta_2width_double_staircase.md`
- `CurvedSurface/docs/codex-runs/2026-06-12_experiment2-4theta-2width-randomization-20participants.md`

## Reason for each change

- Confirmed this is the new Experiment2 randomization CSV for the 4 theta x 2 width, 8-condition scene.
- Changed the CSV from 40 participants to 20 participants.
- Kept P003 fixed because it has already been run.
- Updated the generator so future regeneration produces P001-P020 only.
- Updated validation criteria for the 20-participant 8-condition design. Exact condition-by-position balance is impossible with 20 participants and 8 conditions, so validation now checks near-balance.

## P003 fixed assignment

P003 remains sequence 2:

1. W30_T45
2. W10_T65
3. W10_T85
4. W10_T45
5. W30_T25
6. W10_T25
7. W30_T65
8. W30_T85

The existing P003 condition seeds were preserved.

## Verification performed

- Regenerated the CSV with the PowerShell generator.
- Confirmed the CSV has 160 data rows: 20 participants x 8 conditions.
- Confirmed participants are P001-P020 only.
- Confirmed P021-P040 do not appear in the CSV.
- Confirmed P003 remains sequence 2 with the same order and seeds.
- Confirmed sequence usage is 2 or 3 participants per sequence.
- Confirmed each condition appears 2 or 3 times at each conditionOrderIndex.
- Confirmed each width appears 9-11 times at each conditionOrderIndex.
- Confirmed each theta appears 4-6 times at each conditionOrderIndex.
- Confirmed each directed adjacent condition pair appears 2 or 3 times.
- Confirmed the validation report says `PASSED`.

## Manual verification steps in Unity

1. Open `Assets/Scenes/Experiment2_ToH_4Theta_2Width_DoubleStaircase/Experiment2_ToH_4Theta_2Width_DoubleStaircase.unity`.
2. Start participant `3`.
3. Confirm the loaded order is `W30_T45`, `W10_T65`, `W10_T85`, `W10_T45`, `W30_T25`, `W10_T25`, `W30_T65`, `W30_T85`.
4. Start participant `20` and confirm the CSV is accepted.
5. Try participant `21` and confirm it is unavailable or fails randomization lookup, depending on registration handling.

## Send-call-rate estimate

No haptic send logic was changed. Expected requested/enqueued point sequence remains about 500 points/s while stimulus is active.

## Remaining uncertainty

- Unity was not launched during this run, so Play Mode randomization loading still needs manual confirmation.
- The previous 4-theta-only CSV was also changed to 20 participants in the prior request. The new 4 theta x 2 width experiment uses the CSV updated in this report.
