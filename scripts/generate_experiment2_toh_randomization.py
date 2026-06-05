#!/usr/bin/env python3
"""Generate Experiment2_ToH track priority randomization CSV."""

from __future__ import annotations

import csv
import math
import random
from collections import Counter, defaultdict
from dataclasses import dataclass
from pathlib import Path
from typing import Callable, Iterable


REPO_ROOT = Path(__file__).resolve().parents[1]
OUTPUT_CSV = REPO_ROOT / "Assets" / "StreamingAssets" / "Experiment2_ToH" / "randomization_master.csv"
REPORT_PATH = REPO_ROOT / "docs" / "codex-runs" / "2026-06-02_experiment2-toh-randomization-csv.md"

PARTICIPANT_COUNT = 20
STAGE_COUNT = 5
TRACK_COUNT = 16
STIMULUS_WIDTH_MM = 10
BASE_RANDOM_SEED = 2000
CANDIDATES_PER_STAGE = 8000

CSV_HEADER = [
    "participantId",
    "randomSeed",
    "stageIndex",
    "stageOrderIndex",
    "trackOrderId",
    "conditionId",
    "method",
    "thetaMaxDeg",
    "thetaMaxRad",
    "startType",
    "stimulusWidthMm",
]


@dataclass(frozen=True)
class Track:
    track_order_id: int
    condition_id: int
    method: str
    theta_max_deg: float
    theta_max_rad: float
    start_type: str


@dataclass(frozen=True)
class Row:
    participant_id: str
    random_seed: int
    stage_index: int
    stage_order_index: int
    track: Track


@dataclass
class ValidationResult:
    passed: bool
    checks: dict[str, bool]
    row_count: int
    participant_count: int
    participant_row_counts: dict[str, int]
    stage_row_counts: dict[tuple[str, int], int]
    unique_order_count: int
    max_method_run: int
    max_start_run: int
    failures: list[str]


def participant_id(participant_number: int) -> str:
    return f"P{participant_number:03d}"


def build_tracks() -> list[Track]:
    theta_values = [
        (22.5, math.pi / 8.0),
        (45.0, math.pi / 4.0),
        (67.5, 3.0 * math.pi / 8.0),
        (90.0, math.pi / 2.0),
    ]

    tracks: list[Track] = []
    condition_id = 1

    for method in ("Position", "Strength"):
        for theta_deg, theta_rad in theta_values:
            tracks.append(
                Track(
                    track_order_id=(condition_id - 1) * 2 + 1,
                    condition_id=condition_id,
                    method=method,
                    theta_max_deg=theta_deg,
                    theta_max_rad=theta_rad,
                    start_type="LowStart",
                )
            )
            tracks.append(
                Track(
                    track_order_id=(condition_id - 1) * 2 + 2,
                    condition_id=condition_id,
                    method=method,
                    theta_max_deg=theta_deg,
                    theta_max_rad=theta_rad,
                    start_type="HighStart",
                )
            )
            condition_id += 1

    return tracks


def max_run(order: list[Track], key: Callable[[Track], object]) -> int:
    longest = 0
    current = 0
    previous = object()

    for track in order:
        value = key(track)
        if value == previous:
            current += 1
        else:
            current = 1
            previous = value
        longest = max(longest, current)

    return longest


def has_adjacent_same_condition(order: list[Track]) -> bool:
    return any(a.condition_id == b.condition_id for a, b in zip(order, order[1:]))


def monotonic_theta_run(order: list[Track]) -> int:
    if len(order) < 2:
        return len(order)

    longest = 1
    current = 1
    direction = 0

    for a, b in zip(order, order[1:]):
        delta = 1 if b.theta_max_deg > a.theta_max_deg else -1 if b.theta_max_deg < a.theta_max_deg else 0
        if delta != 0 and delta == direction:
            current += 1
        else:
            current = 2 if delta != 0 else 1
            direction = delta
        longest = max(longest, current)

    return longest


def adjacent_pair_overlap(order_a: tuple[int, ...], order_b: tuple[int, ...]) -> int:
    pairs_a = set(zip(order_a, order_a[1:]))
    pairs_b = set(zip(order_b, order_b[1:]))
    return len(pairs_a & pairs_b)


def same_position_count(order_a: tuple[int, ...], order_b: tuple[int, ...]) -> int:
    return sum(1 for left, right in zip(order_a, order_b) if left == right)


def hard_constraints_pass(order: list[Track]) -> bool:
    if sorted(track.track_order_id for track in order) != list(range(1, TRACK_COUNT + 1)):
        return False
    if has_adjacent_same_condition(order):
        return False
    if max_run(order, lambda track: track.method) >= 4:
        return False
    if max_run(order, lambda track: track.start_type) >= 4:
        return False
    return True


def score_order(order: list[Track], previous_stage_order: tuple[int, ...] | None) -> int:
    method_repeats = sum(1 for a, b in zip(order, order[1:]) if a.method == b.method)
    start_repeats = sum(1 for a, b in zip(order, order[1:]) if a.start_type == b.start_type)
    theta_repeats = sum(1 for a, b in zip(order, order[1:]) if a.theta_max_deg == b.theta_max_deg)
    method_run = max_run(order, lambda track: track.method)
    start_run = max_run(order, lambda track: track.start_type)
    theta_monotonic = monotonic_theta_run(order)

    score = 0
    score += method_repeats * 18
    score += start_repeats * 14
    score += theta_repeats * 8
    score += max(0, method_run - 2) * 40
    score += max(0, start_run - 2) * 30
    score += max(0, theta_monotonic - 3) * 25

    if previous_stage_order is not None:
        current_order = tuple(track.track_order_id for track in order)
        score += same_position_count(current_order, previous_stage_order) * 12
        score += adjacent_pair_overlap(current_order, previous_stage_order) * 20

    return score


def choose_stage_order(
    tracks: list[Track],
    rng: random.Random,
    used_orders: set[tuple[int, ...]],
    previous_stage_order: tuple[int, ...] | None,
) -> list[Track]:
    best_order: list[Track] | None = None
    best_score: int | None = None

    for _ in range(CANDIDATES_PER_STAGE):
        candidate = tracks[:]
        rng.shuffle(candidate)
        order_key = tuple(track.track_order_id for track in candidate)

        if order_key in used_orders:
            continue
        if not hard_constraints_pass(candidate):
            continue

        score = score_order(candidate, previous_stage_order)
        if best_score is None or score < best_score:
            best_order = candidate
            best_score = score
            if score == 0:
                break

    if best_order is None:
        raise RuntimeError("Could not find a valid stage order.")

    used_orders.add(tuple(track.track_order_id for track in best_order))
    return best_order


def generate_rows() -> list[Row]:
    tracks = build_tracks()
    rows: list[Row] = []
    used_orders: set[tuple[int, ...]] = set()

    for participant_number in range(1, PARTICIPANT_COUNT + 1):
        pid = participant_id(participant_number)
        random_seed = BASE_RANDOM_SEED + participant_number
        rng = random.Random(random_seed)
        previous_stage_order: tuple[int, ...] | None = None

        for stage_index in range(STAGE_COUNT):
            order = choose_stage_order(tracks, rng, used_orders, previous_stage_order)
            previous_stage_order = tuple(track.track_order_id for track in order)

            for stage_order_index, track in enumerate(order, start=1):
                rows.append(
                    Row(
                        participant_id=pid,
                        random_seed=random_seed,
                        stage_index=stage_index,
                        stage_order_index=stage_order_index,
                        track=track,
                    )
                )

    return rows


def group_rows(rows: Iterable[Row]) -> dict[tuple[str, int], list[Row]]:
    grouped: dict[tuple[str, int], list[Row]] = defaultdict(list)
    for row in rows:
        grouped[(row.participant_id, row.stage_index)].append(row)
    return grouped


def validate(rows: list[Row]) -> ValidationResult:
    failures: list[str] = []
    checks = {
        "1600 data rows": True,
        "P001-P020 participants": True,
        "80 rows per participant": True,
        "stageIndex 0-4 per participant": True,
        "16 rows per participant-stage": True,
        "stageOrderIndex 1-16 once per participant-stage": True,
        "trackOrderId 1-16 once per participant-stage": True,
        "8 conditionIds x 2 startTypes per participant-stage": True,
        "no adjacent same conditionId": True,
        "no method run of 4 or more": True,
        "no startType run of 4 or more": True,
        "orders vary by participant and stage": True,
    }

    expected_participants = {participant_id(i) for i in range(1, PARTICIPANT_COUNT + 1)}
    participants = {row.participant_id for row in rows}
    participant_counts = Counter(row.participant_id for row in rows)
    stage_counts = Counter((row.participant_id, row.stage_index) for row in rows)
    orders: set[tuple[int, ...]] = set()
    max_method = 0
    max_start = 0

    if len(rows) != PARTICIPANT_COUNT * STAGE_COUNT * TRACK_COUNT:
        checks["1600 data rows"] = False
        failures.append(f"Expected 1600 data rows, got {len(rows)}.")

    if participants != expected_participants:
        checks["P001-P020 participants"] = False
        failures.append(f"Participant mismatch: {sorted(participants)}.")

    for pid in sorted(expected_participants):
        if participant_counts[pid] != STAGE_COUNT * TRACK_COUNT:
            checks["80 rows per participant"] = False
            failures.append(f"{pid} has {participant_counts[pid]} rows.")

        stages = {row.stage_index for row in rows if row.participant_id == pid}
        if stages != set(range(STAGE_COUNT)):
            checks["stageIndex 0-4 per participant"] = False
            failures.append(f"{pid} stage coverage is {sorted(stages)}.")

    for pid in sorted(expected_participants):
        for stage_index in range(STAGE_COUNT):
            stage_rows = sorted(
                [row for row in rows if row.participant_id == pid and row.stage_index == stage_index],
                key=lambda row: row.stage_order_index,
            )

            if len(stage_rows) != TRACK_COUNT:
                checks["16 rows per participant-stage"] = False
                failures.append(f"{pid} stage {stage_index} has {len(stage_rows)} rows.")
                continue

            stage_order_indices = [row.stage_order_index for row in stage_rows]
            if stage_order_indices != list(range(1, TRACK_COUNT + 1)):
                checks["stageOrderIndex 1-16 once per participant-stage"] = False
                failures.append(f"{pid} stage {stage_index} has invalid stageOrderIndex values.")

            track_order_ids = [row.track.track_order_id for row in stage_rows]
            if sorted(track_order_ids) != list(range(1, TRACK_COUNT + 1)):
                checks["trackOrderId 1-16 once per participant-stage"] = False
                failures.append(f"{pid} stage {stage_index} has invalid trackOrderId coverage.")

            condition_start_pairs = {(row.track.condition_id, row.track.start_type) for row in stage_rows}
            expected_pairs = {(condition_id, start) for condition_id in range(1, 9) for start in ("LowStart", "HighStart")}
            if condition_start_pairs != expected_pairs:
                checks["8 conditionIds x 2 startTypes per participant-stage"] = False
                failures.append(f"{pid} stage {stage_index} has invalid condition/start coverage.")

            track_order = [row.track for row in stage_rows]
            if has_adjacent_same_condition(track_order):
                checks["no adjacent same conditionId"] = False
                failures.append(f"{pid} stage {stage_index} has adjacent same conditionId.")

            method_run = max_run(track_order, lambda track: track.method)
            start_run = max_run(track_order, lambda track: track.start_type)
            max_method = max(max_method, method_run)
            max_start = max(max_start, start_run)

            if method_run >= 4:
                checks["no method run of 4 or more"] = False
                failures.append(f"{pid} stage {stage_index} has method run {method_run}.")

            if start_run >= 4:
                checks["no startType run of 4 or more"] = False
                failures.append(f"{pid} stage {stage_index} has startType run {start_run}.")

            orders.add(tuple(track_order_ids))

    if len(orders) != PARTICIPANT_COUNT * STAGE_COUNT:
        checks["orders vary by participant and stage"] = False
        failures.append(f"Expected 100 unique participant-stage orders, got {len(orders)}.")

    return ValidationResult(
        passed=all(checks.values()),
        checks=checks,
        row_count=len(rows),
        participant_count=len(participants),
        participant_row_counts=dict(participant_counts),
        stage_row_counts=dict(stage_counts),
        unique_order_count=len(orders),
        max_method_run=max_method,
        max_start_run=max_start,
        failures=failures,
    )


def write_csv(rows: list[Row], output_csv: Path) -> None:
    output_csv.parent.mkdir(parents=True, exist_ok=True)
    with output_csv.open("w", encoding="utf-8", newline="") as file:
        writer = csv.writer(file, lineterminator="\n")
        writer.writerow(CSV_HEADER)
        for row in rows:
            writer.writerow(
                [
                    row.participant_id,
                    row.random_seed,
                    row.stage_index,
                    row.stage_order_index,
                    row.track.track_order_id,
                    row.track.condition_id,
                    row.track.method,
                    f"{row.track.theta_max_deg:g}",
                    f"{row.track.theta_max_rad:.10f}",
                    row.track.start_type,
                    STIMULUS_WIDTH_MM,
                ]
            )


def write_report(rows: list[Row], validation: ValidationResult, report_path: Path) -> None:
    report_path.parent.mkdir(parents=True, exist_ok=True)
    grouped = group_rows(rows)
    participant_counts = Counter(row.participant_id for row in rows)
    stage_counts_by_participant = {
        pid: sorted({stage for participant, stage in grouped if participant == pid})
        for pid in sorted(participant_counts)
    }

    lines = [
        "# Experiment2_ToH Randomization CSV",
        "",
        "## Summary",
        "",
        "Generated fixed track priority orders for Experiment2_ToH adaptive staircase stages.",
        "The CSV defines priority order within each reversal stage; it does not define full adaptive trial flow.",
        "",
        "## Output file",
        "",
        f"- CSV: `{OUTPUT_CSV.relative_to(REPO_ROOT)}`",
        f"- Generation script: `scripts/generate_experiment2_toh_randomization.py`",
        "",
        "## CSV schema",
        "",
        "`participantId,randomSeed,stageIndex,stageOrderIndex,trackOrderId,conditionId,method,thetaMaxDeg,thetaMaxRad,startType,stimulusWidthMm`",
        "",
        "## Edited files",
        "",
        "- `scripts/generate_experiment2_toh_randomization.py`",
        "- `Assets/StreamingAssets/Experiment2_ToH/randomization_master.csv`",
        "- `Assets/StreamingAssets/Experiment2_ToH.meta`",
        "- `Assets/StreamingAssets/Experiment2_ToH/randomization_master.csv.meta`",
        "- `docs/codex-runs/2026-06-02_experiment2-toh-randomization-csv.md`",
        "",
        "## Reason for each change",
        "",
        "- Added a Python generator so the CSV can be reproduced without changing Unity runtime code.",
        "- Added the Experiment2_ToH StreamingAssets CSV as the fixed stage-local track priority master.",
        "- Added Unity `.meta` files for the new StreamingAssets folder and CSV asset.",
        "- Added this Codex run report with validation results and follow-up notes.",
        "",
        "## Generation method",
        "",
        f"- Participant seeds are `2001` through `2020`.",
        f"- For each participant and stage, the script samples up to `{CANDIDATES_PER_STAGE}` candidate orders.",
        "- Invalid candidates are rejected by hard constraints.",
        "- Valid candidates are scored for method alternation, startType alternation, theta variety, and similarity to the previous stage.",
        "- The lowest-score candidate is kept.",
        "",
        "## Constraints",
        "",
        "- Each participant-stage contains all 16 tracks exactly once.",
        "- `stageOrderIndex` is 1-16 exactly once per participant-stage.",
        "- `trackOrderId` is 1-16 exactly once per participant-stage.",
        "- Adjacent rows do not share the same `conditionId`.",
        "- `method` never has a run of 4 or more.",
        "- `startType` never has a run of 4 or more.",
        "- All 100 participant-stage orders are unique.",
        "",
        "## Validation results",
        "",
        "| Check | Result |",
        "|---|---:|",
    ]

    for name, passed in validation.checks.items():
        lines.append(f"| {name} | {'Pass' if passed else 'Fail'} |")

    lines.extend(
        [
            "",
            "## Row counts",
            "",
            f"- Data rows: `{validation.row_count}`",
            f"- Header rows: `1`",
            f"- Total CSV lines: `{validation.row_count + 1}`",
            "",
            "## Participant coverage",
            "",
            f"- Participants: `{validation.participant_count}`",
            f"- Expected: `P001` through `P020`",
            "- Rows per participant: all participants have `80` rows.",
            "",
            "## Stage coverage",
            "",
            "- Each participant has `stageIndex` 0, 1, 2, 3, and 4.",
            "- Each participant-stage has `16` rows.",
            "",
            "## Track coverage",
            "",
            "- Each participant-stage has `trackOrderId` 1-16 exactly once.",
            "- Each participant-stage has all `8 conditionIds x 2 startTypes`.",
            f"- Unique participant-stage orders: `{validation.unique_order_count}` of `100`.",
            "",
            "## Consecutive constraint checks",
            "",
            f"- Max method run observed: `{validation.max_method_run}`.",
            f"- Max startType run observed: `{validation.max_start_run}`.",
            "- Adjacent same `conditionId`: none.",
            "",
            "## Manual verification steps in Unity",
            "",
            "1. Open the Unity project.",
            "2. Confirm `Assets/StreamingAssets/Experiment2_ToH/randomization_master.csv` is visible in the Project window.",
            "3. Open the CSV and confirm the header matches the schema above.",
            "4. Confirm the future Experiment2_ToH loader uses `participantId`, `stageIndex`, and `stageOrderIndex` as a priority table.",
            "5. Confirm no trial-flow, logger, UI, or staircase behavior has changed in this task.",
            "",
            "## Send-call-rate estimate",
            "",
            "- Not relevant. This change only creates a CSV and generator script; AUTD send timing and call rate are untouched.",
            "",
            "## Remaining uncertainty",
            "",
            "- Unity-side loader and staircase selection logic are intentionally not implemented in this task.",
            "- The future loader must treat this CSV as a stage-local priority order, not as a complete fixed trial list.",
            "- When a stage loops because tracks have not yet reached the reversal target, remaining tracks should be re-presented using the same CSV order.",
            "",
            "## Next step",
            "",
            "- Add a Unity loader that reads this CSV by participant and `stageIndex`.",
            "- During runtime, filter candidate tracks by the current stage and choose the lowest `stageOrderIndex` among active candidates.",
            "- Preserve the current adaptive staircase, undo, logging, and UI behavior unless those changes are explicitly requested.",
        ]
    )

    if validation.failures:
        lines.extend(["", "Validation failures:", ""])
        lines.extend(f"- {failure}" for failure in validation.failures)

    report_path.write_text("\n".join(lines) + "\n", encoding="utf-8")


def main() -> int:
    rows = generate_rows()
    validation = validate(rows)
    if not validation.passed:
        for failure in validation.failures:
            print(f"FAIL: {failure}")
        return 1

    write_csv(rows, OUTPUT_CSV)
    write_report(rows, validation, REPORT_PATH)

    print(f"Wrote {OUTPUT_CSV}")
    print(f"Wrote {REPORT_PATH}")
    print(f"Rows: {validation.row_count}")
    print(f"Participants: {validation.participant_count}")
    print(f"Unique participant-stage orders: {validation.unique_order_count}")
    print(f"Max method run: {validation.max_method_run}")
    print(f"Max startType run: {validation.max_start_run}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
