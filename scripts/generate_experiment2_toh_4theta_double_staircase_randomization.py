from __future__ import annotations

import csv
import math
from collections import Counter, defaultdict
from pathlib import Path


PROJECT_ROOT = Path(__file__).resolve().parents[1]
OUTPUT_DIR = PROJECT_ROOT / "Assets" / "StreamingAssets" / "Experiment2_ToH_4Theta_DoubleStaircase"
CSV_PATH = OUTPUT_DIR / "randomization_master_experiment2_4theta_double_staircase.csv"
REPORT_PATH = OUTPUT_DIR / "randomization_validation_report_experiment2_4theta_double_staircase.md"

THETAS_DEG = [25, 45, 65, 85]
PARTICIPANT_COUNT = 20
EXPECTED_SEQUENCE_REPEATS = PARTICIPANT_COUNT // len(THETAS_DEG)
SEQUENCES = [
    [25, 45, 65, 85],
    [45, 65, 85, 25],
    [65, 85, 25, 45],
    [85, 25, 45, 65],
]
FIXED_PARTICIPANT_SEQUENCES = {
    # P003 has already been run. Keep this order unchanged.
    3: [65, 85, 25, 45],
}

STIMULUS_WIDTH_MM = 10.0
D_MIN_MM = 0.0
D_MAX_MM = 48.0
LOW_START_MM = 0.0
HIGH_START_MM = 24.0
STEP_SCHEDULE_TYPE = "Distance_2_1_0p5_TargetR6"


def condition_id(theta_deg: int) -> str:
    return f"T{theta_deg}"


def condition_seed(participant_number: int, order_index: int, theta_deg: int) -> int:
    return 620000 + participant_number * 100 + order_index * 10 + theta_deg


def build_rows() -> list[dict[str, object]]:
    rows: list[dict[str, object]] = []
    for participant_number in range(1, PARTICIPANT_COUNT + 1):
        sequence = FIXED_PARTICIPANT_SEQUENCES.get(
            participant_number,
            SEQUENCES[(participant_number - 1) % len(SEQUENCES)],
        )
        participant_id = f"P{participant_number:03d}"
        for order_index, theta_deg in enumerate(sequence, start=1):
            rows.append(
                {
                    "participantNumber": participant_number,
                    "participantId": participant_id,
                    "conditionOrderIndex": order_index,
                    "conditionId": condition_id(theta_deg),
                    "thetaMaxDeg": theta_deg,
                    "thetaMaxRad": f"{math.radians(theta_deg):.9f}",
                    "conditionSeed": condition_seed(participant_number, order_index, theta_deg),
                    "stimulusWidthMm": f"{STIMULUS_WIDTH_MM:.1f}",
                    "dMinMm": f"{D_MIN_MM:.1f}",
                    "dMaxMm": f"{D_MAX_MM:.1f}",
                    "lowStartMm": f"{LOW_START_MM:.1f}",
                    "highStartMm": f"{HIGH_START_MM:.1f}",
                    "stepScheduleType": STEP_SCHEDULE_TYPE,
                }
            )
    return rows


def validate(rows: list[dict[str, object]]) -> list[str]:
    errors: list[str] = []
    by_participant: dict[int, list[dict[str, object]]] = defaultdict(list)
    for row in rows:
        by_participant[int(row["participantNumber"])].append(row)

    if len(by_participant) != PARTICIPANT_COUNT:
        errors.append(f"Expected {PARTICIPANT_COUNT} participants, found {len(by_participant)}.")

    position_counts: dict[int, Counter[int]] = {index: Counter() for index in range(1, 5)}
    sequence_counts: Counter[tuple[int, ...]] = Counter()
    for participant_number in range(1, PARTICIPANT_COUNT + 1):
        participant_rows = sorted(
            by_participant.get(participant_number, []),
            key=lambda row: int(row["conditionOrderIndex"]),
        )
        if len(participant_rows) != 4:
            errors.append(f"P{participant_number:03d}: expected 4 rows, found {len(participant_rows)}.")
            continue

        seen_thetas = [int(row["thetaMaxDeg"]) for row in participant_rows]
        if sorted(seen_thetas) != THETAS_DEG:
            errors.append(f"P{participant_number:03d}: theta set mismatch {seen_thetas}.")

        for expected_order_index, row in enumerate(participant_rows, start=1):
            if int(row["conditionOrderIndex"]) != expected_order_index:
                errors.append(f"P{participant_number:03d}: order index mismatch.")
            if row["participantId"] != f"P{participant_number:03d}":
                errors.append(f"P{participant_number:03d}: participantId mismatch.")
            if float(row["stimulusWidthMm"]) != STIMULUS_WIDTH_MM:
                errors.append(f"P{participant_number:03d}: stimulusWidthMm mismatch.")
            if float(row["dMinMm"]) != D_MIN_MM or float(row["dMaxMm"]) != D_MAX_MM:
                errors.append(f"P{participant_number:03d}: d range mismatch.")
            if float(row["lowStartMm"]) != LOW_START_MM or float(row["highStartMm"]) != HIGH_START_MM:
                errors.append(f"P{participant_number:03d}: start distance mismatch.")
            if row["stepScheduleType"] != STEP_SCHEDULE_TYPE:
                errors.append(f"P{participant_number:03d}: stepScheduleType mismatch.")
            position_counts[expected_order_index][int(row["thetaMaxDeg"])] += 1

        sequence_counts[tuple(seen_thetas)] += 1

    for order_index, counts in position_counts.items():
        for theta_deg in THETAS_DEG:
            if counts[theta_deg] != EXPECTED_SEQUENCE_REPEATS:
                errors.append(
                    f"Order {order_index}: theta {theta_deg} appears {counts[theta_deg]} times, expected {EXPECTED_SEQUENCE_REPEATS}."
                )

    for sequence in SEQUENCES:
        count = sequence_counts[tuple(sequence)]
        if count != EXPECTED_SEQUENCE_REPEATS:
            errors.append(f"Sequence {sequence} appears {count} times, expected {EXPECTED_SEQUENCE_REPEATS}.")

    return errors


def write_report(errors: list[str]) -> None:
    lines = [
        "# Experiment2 ToH 4Theta Double Staircase Randomization Validation",
        "",
        f"- Participants: {PARTICIPANT_COUNT} (P001-P{PARTICIPANT_COUNT:03d})",
        f"- Conditions per participant: 4",
        f"- Theta values: {', '.join(str(theta) for theta in THETAS_DEG)} deg",
        f"- Stimulus width: {STIMULUS_WIDTH_MM:.1f} mm",
        f"- Distance range: {D_MIN_MM:.1f}-{D_MAX_MM:.1f} mm",
        f"- Starts: Low={LOW_START_MM:.1f} mm, High={HIGH_START_MM:.1f} mm",
        f"- Step schedule: {STEP_SCHEDULE_TYPE}",
        f"- Sequence balance: 4 cyclic orders, {EXPECTED_SEQUENCE_REPEATS} participants each",
        f"- Position balance: each theta appears {EXPECTED_SEQUENCE_REPEATS} times at each conditionOrderIndex",
        "- Fixed assignment: P003 keeps T65, T85, T25, T45",
        "",
    ]
    if errors:
        lines.append("## Result")
        lines.append("")
        lines.append("FAILED")
        lines.append("")
        for error in errors:
            lines.append(f"- {error}")
    else:
        lines.append("## Result")
        lines.append("")
        lines.append("PASSED")
    lines.append("")
    REPORT_PATH.write_text("\n".join(lines), encoding="utf-8")


def main() -> None:
    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    rows = build_rows()
    errors = validate(rows)
    if errors:
        write_report(errors)
        raise SystemExit("Randomization validation failed.")

    with CSV_PATH.open("w", newline="", encoding="utf-8") as f:
        writer = csv.DictWriter(f, fieldnames=list(rows[0].keys()))
        writer.writeheader()
        writer.writerows(rows)

    write_report(errors)
    print(f"Wrote {CSV_PATH}")
    print(f"Wrote {REPORT_PATH}")


if __name__ == "__main__":
    main()
