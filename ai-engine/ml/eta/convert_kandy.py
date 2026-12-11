"""
Converts the public Kandy route 654 dataset into one row per stop-to-stop segment.

Source: https://www.kaggle.com/datasets/shiveswarranr/bus-travel-time-data
Extract the CSVs into data/raw/kandy/, then from ai-engine/:
    python -m ml.eta.convert_kandy

As in export_segments.py, a segment runs from arrival at one stop to arrival at the
next, so duration = dwell at the first stop + running time. The first segment of a
trip starts at a terminal, which has no dwell record. Times are Sri Lanka local time.
The trips file is not used: its trip IDs do not agree with the other two files.
"""
import sys
from pathlib import Path

import pandas as pd

from ml.eta.preprocessing import is_peak_hour

REPO_ROOT = Path(__file__).resolve().parents[3]
RAW_DIR = REPO_ROOT / "data" / "raw" / "kandy"
OUTPUT_PATH = REPO_ROOT / "data" / "processed" / "eta_segments_kandy.csv"

ROUTE = 654
# Faster than a bus can plausibly average between two stops in Kandy
MAX_SPEED_KMH = 80.0
TRIP_KEY = ["trip_id", "deviceid", "date", "direction"]


def read(name: str) -> pd.DataFrame:
    path = RAW_DIR / name
    if not path.exists():
        sys.exit(f"Missing {path}. Download the Kandy dataset and extract it there.")
    return pd.read_csv(path, encoding="utf-8-sig")


def timestamps(df: pd.DataFrame, column: str) -> pd.Series:
    return pd.to_datetime(df["date"] + " " + df[column], format="%Y-%m-%d %H:%M:%S")


def drop(df: pd.DataFrame, bad: pd.Series, reason: str) -> pd.DataFrame:
    print(f"  dropped {int(bad.sum()):>5}  {reason}")
    return df[~bad]


def build_segments(running: pd.DataFrame, dwell: pd.DataFrame) -> pd.DataFrame:
    print(f"Running-time rows read: {len(running)}")
    df = drop(running, running[["trip_id", "date", "start_time", "run_time_in_seconds"]]
              .isna().any(axis=1), "missing trip, date, time or run time")
    df = drop(df, df.duplicated(), "exact duplicates")

    elapsed = (timestamps(df, "end_time") - timestamps(df, "start_time")).dt.total_seconds()
    df = drop(df, (elapsed - df["run_time_in_seconds"]).abs() > 1,
              "run time disagrees with start and end times")
    df = drop(df, df["length"] / df["run_time_in_seconds"] * 3600 > MAX_SPEED_KMH,
              f"faster than {MAX_SPEED_KMH:.0f} km/h")
    df = df.astype({c: int for c in ["trip_id", "deviceid", "direction", "segment"]})

    # Segments are numbered along each direction, and the origin of the k-th one is
    # stop <direction>(k-1): e.g. segment 3 of direction 1 starts at stop 102.
    position = df["segment"] - df.groupby("direction")["segment"].transform("min") + 1
    df = df.assign(first=position == 1, stop=df["direction"] * 100 + position - 1)

    # Matching on departure == segment start also picks the right row among duplicates
    at_origin = (dwell.rename(columns={"bus_stop": "stop", "departure_time": "start_time"})
                 [TRIP_KEY + ["stop", "start_time", "dwell_time_in_seconds"]]
                 .drop_duplicates(TRIP_KEY + ["stop", "start_time"]))
    df = df.merge(at_origin, on=TRIP_KEY + ["stop", "start_time"], how="left", validate="many_to_one")
    df = drop(df, ~df["first"] & df["dwell_time_in_seconds"].isna(),
              "no matching dwell record at the first stop")

    dwell_seconds = df["dwell_time_in_seconds"].fillna(0)
    arrival = timestamps(df, "start_time") - pd.to_timedelta(dwell_seconds, unit="s")
    out = pd.DataFrame({
        "route": ROUTE,
        "direction": df["direction"],
        "segment": df["segment"],
        "trip_id": df["trip_id"],
        "start_time": arrival,
        "distance_km": df["length"],
        "hour": arrival.dt.hour,
        "day_of_week": arrival.dt.day_of_week,  # Monday = 0
        "is_peak": arrival.dt.hour.map(is_peak_hour),
        "duration_min": ((df["run_time_in_seconds"] + dwell_seconds) / 60.0).round(4),
    })
    print(f"Segments kept: {len(out)}")
    return out.sort_values(["start_time", "trip_id", "segment"])


def main():
    df = build_segments(read(f"bus_running_times_{ROUTE}.csv"), read(f"bus_dwell_times_{ROUTE}.csv"))
    OUTPUT_PATH.parent.mkdir(parents=True, exist_ok=True)
    df.to_csv(OUTPUT_PATH, index=False)
    print(f"Wrote {OUTPUT_PATH}")


if __name__ == "__main__":
    main()
