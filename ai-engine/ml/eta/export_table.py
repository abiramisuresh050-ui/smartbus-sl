"""
Exports the trained Kandy ETA model as a lookup table that the backend reads, so the application
needs no Python at run time.

The chosen model's inputs are the segment, its (fixed) road length, the hour and the day of week
(the peak flag follows from the hour). That is 15 segments x 24 hours x 7 days = 2,520 possible
inputs, so every prediction the model could ever make for route 654, Kandy -> Digana, is written
to a JSON file. The numbers are exactly the model's predictions; nothing is re-learned.

Run again after retraining. From ai-engine/:
    python -m ml.eta.export_table
    python -m ml.eta.export_table --out other/path.json
"""
import argparse
import csv
import json
import random
import sys
from datetime import date
from pathlib import Path

import joblib
import pandas as pd

from ml.eta.convert_kandy import OUTPUT_PATH as SEGMENTS_PATH
from ml.eta.preprocessing import is_peak_hour
from ml.eta.train_kandy import FEATURES, MODEL_PATH, RESULTS_PATH, split_by_date

ROOT = Path(__file__).resolve().parents[3]
STOPS_CSV = ROOT / "data" / "raw" / "kandy" / "bus_stops_and_terminals_654.csv"
DEFAULT_OUT = ROOT / "backend" / "SmartBus.API" / "EtaModels" / "eta_table_kandy_654.json"

OUTBOUND_DIRECTION = 1  # Kandy -> Digana, segments 1..15
STOP_IDS = ["BT01"] + [str(n) for n in range(101, 115)] + ["BT02"]  # same order as the route 654 seed
MIN_MINUTES = 0.1  # a prediction is never zero or negative


def stop_names() -> list:
    with STOPS_CSV.open(encoding="utf-8-sig", newline="") as file:
        rows = {row["stop_id"]: row for row in csv.DictReader(file)}
    return [rows[stop_id]["address"] for stop_id in STOP_IDS]


def main():
    parser = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    parser.add_argument("--out", type=Path, default=DEFAULT_OUT)
    args = parser.parse_args()

    for path, hint in ((MODEL_PATH, "python -m ml.eta.train_kandy"), (SEGMENTS_PATH, "python -m ml.eta.convert_kandy"),
                       (RESULTS_PATH, "python -m ml.eta.train_kandy"), (STOPS_CSV, "extract the Kandy dataset into data/raw/kandy/")):
        if not path.exists():
            sys.exit(f"{path} not found. Run: {hint}")

    model = joblib.load(MODEL_PATH)
    segments = pd.read_csv(SEGMENTS_PATH, parse_dates=["start_time"])
    train, validation, test = split_by_date(segments)
    outbound = segments[segments["direction"] == OUTBOUND_DIRECTION]
    # Road length per segment: the dataset records it with tiny differences between trips
    distance = outbound.groupby("segment")["distance_km"].median().round(4)
    numbers = list(distance.index)
    if numbers != list(range(1, len(STOP_IDS))):
        sys.exit(f"Expected segments 1..{len(STOP_IDS) - 1} for direction {OUTBOUND_DIRECTION}, got {numbers}")
    names = stop_names()

    grid = pd.DataFrame(
        [(s, distance[s], hour, dow, is_peak_hour(hour)) for dow in range(7) for hour in range(24) for s in numbers],
        columns=FEATURES)
    grid["minutes"] = model.predict(grid[FEATURES]).clip(min=MIN_MINUTES).round(3)

    # minutes[day_of_week][hour][segment - 1], Monday = 0 (pandas), segment 1 = Kandy -> Wales Park
    minutes = grid["minutes"].to_numpy().reshape(7, 24, len(numbers)).tolist()

    # Check: the table must equal the model asked one row at a time, on random inputs
    rng = random.Random(42)
    for _ in range(200):
        dow, hour, segment = rng.randrange(7), rng.randrange(24), rng.choice(numbers)
        row = pd.DataFrame([(segment, distance[segment], hour, dow, is_peak_hour(hour))], columns=FEATURES)
        expected = max(MIN_MINUTES, round(float(model.predict(row)[0]), 3))
        assert abs(minutes[dow][hour][segment - 1] - expected) < 1e-9, (dow, hour, segment)

    results = pd.read_csv(RESULTS_PATH)
    chosen = results[results["selected"]].iloc[0]
    document = {
        "routeId": "ROUTE-654",
        "routeNumber": "654",
        "direction": "Kandy-Digana",
        "model": type(model).__name__,
        "modelFamily": chosen["method"],
        "testMaeMinutes": float(chosen["test_mae_min"]),
        "trainedOn": f"{train['start_time'].min():%Y-%m-%d} to {train['start_time'].max():%Y-%m-%d}",
        "source": "Kandy route 654 bus travel time data (Shiveswarranr and Thayasivam, ICCT 2023)",
        "generatedOn": date.today().isoformat(),
        "note": "minutes[dayOfWeek][hour][segment-1]: predicted minutes from stop k to stop k+1 including the dwell at stop k. "
                "dayOfWeek: Monday=0. Local (Sri Lanka) time. Exported by ai-engine/ml/eta/export_table.py.",
        "stops": names,
        "segmentKm": [float(distance[s]) for s in numbers],
        "minutes": minutes,
    }
    args.out.parent.mkdir(parents=True, exist_ok=True)
    args.out.write_text(json.dumps(document, separators=(",", ":")), encoding="utf-8")

    whole_trip = [sum(minutes[dow][hour]) for dow in range(7) for hour in range(24)]
    print(f"Wrote {args.out} ({args.out.stat().st_size / 1024:.0f} KB), {len(grid)} predictions")
    print(f"Whole trip, Kandy -> Digana: {min(whole_trip):.1f} to {max(whole_trip):.1f} min over the week "
          f"(timetable says 53 min); chosen model test MAE {chosen['test_mae_min']} min")
    print("Table matches the model on 200 random single-row predictions.")


if __name__ == "__main__":
    main()
