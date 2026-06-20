# Experiment2 4Theta Randomization 20 Participants

Date: 2026-06-12

## Edited files

- `CurvedSurface/scripts/generate_experiment2_toh_4theta_double_staircase_randomization.py`
- `CurvedSurface/Assets/StreamingAssets/Experiment2_ToH_4Theta_DoubleStaircase/randomization_master_experiment2_4theta_double_staircase.csv`
- `CurvedSurface/Assets/StreamingAssets/Experiment2_ToH_4Theta_DoubleStaircase/randomization_validation_report_experiment2_4theta_double_staircase.md`
- `CurvedSurface/docs/codex-runs/2026-06-12_experiment2-4theta-randomization-20participants.md`

## Reason for each change

- Changed the 4-theta double-staircase randomization from 40 participants to 20 participants.
- Kept P003 fixed because it has already been run.
- Preserved P003's existing order and seeds:
  - T65, seed 620375
  - T85, seed 620405
  - T25, seed 620355
  - T45, seed 620385
- Updated the generator so future regeneration produces P001-P020 only.
- Updated the validation report to describe the 20-participant design.

## Verification performed

- Regenerated the CSV with the bundled Python runtime.
- Confirmed the CSV has 80 data rows: 20 participants x 4 conditions.
- Confirmed participants are P001-P020 only.
- Confirmed P021-P040 do not appear in the CSV.
- Confirmed P003 remains:
  - `T65 -> T85 -> T25 -> T45`
- Confirmed the 4 cyclic orders each appear 5 times:
  - `T25-T45-T65-T85`: 5 participants
  - `T45-T65-T85-T25`: 5 participants
  - `T65-T85-T25-T45`: 5 participants
  - `T85-T25-T45-T65`: 5 participants
- Confirmed each theta appears 5 times at each conditionOrderIndex.
- Confirmed the validation report says `PASSED`.

## Manual verification steps in Unity

1. Open the 4-theta double-staircase scene.
2. Start with participant `3`.
3. Confirm the loaded condition order is `T65`, `T85`, `T25`, `T45`.
4. Start with participant `20`.
5. Confirm the CSV is accepted and the loaded order is `T85`, `T25`, `T45`, `T65`.
6. Try participant `21` and confirm it is no longer available or fails randomization lookup, depending on the scene's participant registration handling.

## Send-call-rate estimate

No haptic send logic was changed. Expected requested/enqueued point sequence remains about 500 points/s while stimulus is active.

## Remaining uncertainty

- Unity was not launched during this run, so Play Mode randomization loading still needs manual confirmation.
- P003 is fixed by keeping the same existing cyclic order and seeds. If P003's already-run CSV must be preserved byte-for-byte against a separate archived copy, compare it with that archive before continuing.
