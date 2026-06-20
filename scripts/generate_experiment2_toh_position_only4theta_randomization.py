#!/usr/bin/env python3
"""Generate Experiment2_ToH Position-only 4-theta randomization CSV."""

from __future__ import annotations

import csv
import itertools
import random
from collections import Counter
from dataclasses import dataclass
from pathlib import Path


REPO_ROOT = Path(__file__).resolve().parents[1]
OUTPUT_CSV = (
    REPO_ROOT
    / "Assets"
    / "StreamingAssets"
    / "Experiment2_ToH_4Theta_PositionOnly"
    / "randomization_master.csv"
)

PARTICIPANT_COUNT = 40
TRACK_COUNT = 8
BASE_RANDOM_SEED = 42000
STAGE_INDEX = 0
STIMULUS_WIDTH_MM = 10
LOW_START_MM = 0
HIGH_START_MM = 24
D_MIN_MM = 0
D_MAX_MM = 48
STEP_SCHEDULE_TYPE = "Position_4_2_1_Dmax48"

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
    "lowStartMm",
    "highStartMm",
    "dMinMm",
    "dMaxMm",
    "stepScheduleType",
]


@dataclass(frozen=True)
class Track:
    track_order_id: int
    condition_id: int
    theta_max_deg: int
    theta_max_rad: float
    start_type: str


def participant_id(participant_number: int) -> str:
    return f"P{participant_number:03d}"


def build_tracks() -> list[Track]:
    theta_values = [
        (25, 0.4363323130),
        (45, 0.7853981634),
        (65, 1.1344640138),
        (85, 1.4835298642),
    ]

    tracks: list[Track] = []
    for condition_index, (theta_deg, theta_rad) in enumerate(theta_values, start=1):
        tracks.append(
            Track(
                track_order_id=(condition_index - 1) * 2 + 1,
                condition_id=condition_index,
                theta_max_deg=theta_deg,
                theta_max_rad=theta_rad,
                start_type="LowStart",
            )
        )
        tracks.append(
            Track(
                track_order_id=(condition_index - 1) * 2 + 2,
                condition_id=condition_index,
                theta_max_deg=theta_deg,
                theta_max_rad=theta_rad,
                start_type="HighStart",
            )
        )
    return tracks


def max_run(values: list[object]) -> int:
    longest = 0
    current = 0
    previous = object()
    for value in values:
        if value == previous:
            current += 1
        else:
            current = 1
            previous = value
        longest = max(longest, current)
    return longest


def has_monotonic_theta_window(order: tuple[Track, ...], window_size: int = 4) -> bool:
    for start in range(0, len(order) - window_size + 1):
        theta = [track.theta_max_deg for track in order[start : start + window_size]]
        if all(left < right for left, right in zip(theta, theta[1:])):
            return True
        if all(left > right for left, right in zip(theta, theta[1:])):
            return True
    return False


def participant_constraints_pass(order: tuple[Track, ...]) -> bool:
    if sorted(track.track_order_id for track in order) != list(range(1, TRACK_COUNT + 1)):
        return False
    if any(left.theta_max_deg == right.theta_max_deg for left, right in zip(order, order[1:])):
        return False
    if sum(1 for track in order[:4] if track.start_type == "LowStart") != 2:
        return False
    if sum(1 for track in order[4:] if track.start_type == "LowStart") != 2:
        return False
    if max_run([track.start_type for track in order]) >= 3:
        return False
    if has_monotonic_theta_window(order):
        return False
    return True


def build_candidate_orders() -> list[tuple[Track, ...]]:
    tracks = build_tracks()
    return [order for order in itertools.permutations(tracks) if participant_constraints_pass(order)]


def projected_balance_score(
    order: tuple[Track, ...],
    participant_number: int,
    theta_position_counts: Counter[tuple[int, int]],
    start_position_counts: Counter[tuple[int, str]],
    half_theta_counts: Counter[tuple[str, int]],
) -> float:
    theta_counts = Counter(theta_position_counts)
    start_counts = Counter(start_position_counts)
    half_counts = Counter(half_theta_counts)

    for position, track in enumerate(order, start=1):
        theta_counts[(position, track.theta_max_deg)] += 1
        start_counts[(position, track.start_type)] += 1
        half_counts[("first", track.theta_max_deg) if position <= 4 else ("second", track.theta_max_deg)] += 1

    expected_theta_position = participant_number / 4.0
    expected_start_position = participant_number / 2.0
    expected_half_theta = participant_number

    score = 0.0
    for position in range(1, TRACK_COUNT + 1):
        for theta in (25, 45, 65, 85):
            score += (theta_counts[(position, theta)] - expected_theta_position) ** 2
        for start_type in ("LowStart", "HighStart"):
            score += (start_counts[(position, start_type)] - expected_start_position) ** 2

    for half in ("first", "second"):
        for theta in (25, 45, 65, 85):
            score += 0.5 * (half_counts[(half, theta)] - expected_half_theta) ** 2

    return score


def choose_orders() -> list[tuple[int, tuple[Track, ...]]]:
    candidates = build_candidate_orders()
    if not candidates:
        raise RuntimeError("No valid candidate orders were generated.")

    chosen: list[tuple[int, tuple[Track, ...]]] = []
    used_orders: set[tuple[int, ...]] = set()
    theta_position_counts: Counter[tuple[int, int]] = Counter()
    start_position_counts: Counter[tuple[int, str]] = Counter()
    half_theta_counts: Counter[tuple[str, int]] = Counter()

    for participant_number in range(1, PARTICIPANT_COUNT + 1):
        seed = BASE_RANDOM_SEED + participant_number
        rng = random.Random(seed)
        shuffled_candidates = candidates[:]
        rng.shuffle(shuffled_candidates)

        best_order: tuple[Track, ...] | None = None
        best_score: float | None = None
        for order in shuffled_candidates:
            order_key = tuple(track.track_order_id for track in order)
            if order_key in used_orders:
                continue

            score = projected_balance_score(
                order,
                participant_number,
                theta_position_counts,
                start_position_counts,
                half_theta_counts,
            )
            if best_score is None or score < best_score:
                best_order = order
                best_score = score

        if best_order is None:
            raise RuntimeError(f"Could not choose a unique order for P{participant_number:03d}.")

        used_orders.add(tuple(track.track_order_id for track in best_order))
        chosen.append((seed, best_order))

        for position, track in enumerate(best_order, start=1):
            theta_position_counts[(position, track.theta_max_deg)] += 1
            start_position_counts[(position, track.start_type)] += 1
            half_theta_counts[("first", track.theta_max_deg) if position <= 4 else ("second", track.theta_max_deg)] += 1

    return chosen


def write_csv(chosen: list[tuple[int, tuple[Track, ...]]]) -> None:
    OUTPUT_CSV.parent.mkdir(parents=True, exist_ok=True)
    with OUTPUT_CSV.open("w", encoding="utf-8", newline="") as file:
        writer = csv.writer(file, lineterminator="\n")
        writer.writerow(CSV_HEADER)
        for participant_number, (seed, order) in enumerate(chosen, start=1):
            for stage_order_index, track in enumerate(order, start=1):
                writer.writerow(
                    [
                        participant_id(participant_number),
                        seed,
                        STAGE_INDEX,
                        stage_order_index,
                        track.track_order_id,
                        track.condition_id,
                        "Position",
                        track.theta_max_deg,
                        f"{track.theta_max_rad:.10f}",
                        track.start_type,
                        STIMULUS_WIDTH_MM,
                        LOW_START_MM,
                        HIGH_START_MM,
                        D_MIN_MM,
                        D_MAX_MM,
                        STEP_SCHEDULE_TYPE,
                    ]
                )


def validate(chosen: list[tuple[int, tuple[Track, ...]]]) -> list[str]:
    failures: list[str] = []
    if len(chosen) != PARTICIPANT_COUNT:
        failures.append(f"Expected {PARTICIPANT_COUNT} participants, got {len(chosen)}.")

    orders = set()
    for participant_number, (_, order) in enumerate(chosen, start=1):
        if not participant_constraints_pass(order):
            failures.append(f"{participant_id(participant_number)} failed participant constraints.")
        orders.add(tuple(track.track_order_id for track in order))

    if len(orders) != PARTICIPANT_COUNT:
        failures.append("Participant orders are not unique.")

    return failures


def balance_summary(chosen: list[tuple[int, tuple[Track, ...]]], participant_count: int) -> str:
    selected = chosen[:participant_count]
    theta_position_counts: Counter[tuple[int, int]] = Counter()
    start_position_counts: Counter[tuple[int, str]] = Counter()
    half_theta_counts: Counter[tuple[str, int]] = Counter()

    for _, order in selected:
        for position, track in enumerate(order, start=1):
            theta_position_counts[(position, track.theta_max_deg)] += 1
            start_position_counts[(position, track.start_type)] += 1
            half_theta_counts[("first", track.theta_max_deg) if position <= 4 else ("second", track.theta_max_deg)] += 1

    theta_values = list(theta_position_counts.values())
    start_values = list(start_position_counts.values())
    half_values = list(half_theta_counts.values())
    return (
        f"P001-P{participant_count:03d}: "
        f"theta-position range={min(theta_values)}..{max(theta_values)}, "
        f"start-position range={min(start_values)}..{max(start_values)}, "
        f"half-theta range={min(half_values)}..{max(half_values)}"
    )


def main() -> int:
    chosen = choose_orders()
    failures = validate(chosen)
    if failures:
        for failure in failures:
            print(f"FAIL: {failure}")
        return 1

    write_csv(chosen)
    print(f"Wrote {OUTPUT_CSV.relative_to(REPO_ROOT)}")
    print(f"Participants: {PARTICIPANT_COUNT}")
    print(f"Rows: {PARTICIPANT_COUNT * TRACK_COUNT}")
    print(f"Candidate orders: {len(build_candidate_orders())}")
    print(balance_summary(chosen, 30))
    print(balance_summary(chosen, 40))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
