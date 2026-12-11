"""
Offline ETA experiment: trains a Random Forest on segment traversals and compares it
with the formula the backend uses. The trained model is not used by the application.

Usage (from ai-engine/):
    python -m ml.eta.train
"""
import os
from pathlib import Path

import joblib
import numpy as np
import pandas as pd
from sklearn.ensemble import RandomForestRegressor
from sklearn.metrics import mean_absolute_error, root_mean_squared_error

from ml.eta.baseline import calculate_dynamic_eta
from ml.eta.preprocessing import FEATURE_COLUMNS, TARGET_COLUMN, is_peak_hour

DATA_DIR = Path(__file__).resolve().parents[3] / "data" / "processed"
SEGMENTS_PATH = DATA_DIR / "eta_segments.csv"
RESULTS_PATH = DATA_DIR / "eta_results.csv"
MIN_SEGMENTS = 2000
TRAIN_FRACTION = 0.8


def generate_synthetic_training_data(n_samples: int = 1500) -> pd.DataFrame:
    """Made-up segments, only so the script runs before any simulator data exists."""
    rng = np.random.default_rng(42)
    distances = rng.uniform(0.5, 5.0, n_samples)
    hours = rng.integers(6, 22, n_samples)
    peaks = np.array([is_peak_hour(h) for h in hours])
    occupancies = rng.uniform(10.0, 100.0, n_samples)

    durations = distances / rng.uniform(15.0, 35.0, n_samples) * 60.0
    durations += peaks * rng.uniform(3.0, 8.0, n_samples)
    durations += occupancies / 100.0 * rng.uniform(1.0, 4.0, n_samples)

    return pd.DataFrame({
        "distance_km": distances,
        "hour": hours,
        "day_of_week": rng.integers(0, 7, n_samples),
        "is_peak": peaks,
        "occupancy_rate": occupancies,
        TARGET_COLUMN: durations,
    })


def predict_baseline(test: pd.DataFrame) -> list:
    # Every segment is one stop apart. Passing sequences 0 -> 1 also covers inbound
    # trips, since the formula only uses the difference.
    return [
        calculate_dynamic_eta(0, 1, row.total_stops, row.route_duration_min,
                              row.speed_kmh_at_start, row.distance_km)
        for row in test.itertuples()
    ]


def score(name: str, actual, predicted) -> dict:
    return {
        "model": name,
        "mae_min": round(mean_absolute_error(actual, predicted), 3),
        "rmse_min": round(root_mean_squared_error(actual, predicted), 3),
    }


def train_eta_model(output_path: str = "models/eta_model.joblib"):
    """Trains, scores and saves the model."""
    use_real_data = SEGMENTS_PATH.exists()
    if use_real_data:
        # Oldest 80 % trains, newest 20 % tests
        df = pd.read_csv(SEGMENTS_PATH).sort_values("start_utc", kind="stable")
        print(f"Loaded {len(df)} simulator-generated segments from {SEGMENTS_PATH}")
        if len(df) < MIN_SEGMENTS:
            print(f"WARNING: fewer than {MIN_SEGMENTS} segments; treat the scores as provisional.")
    else:
        print(f"WARNING: SYNTHETIC FALLBACK. {SEGMENTS_PATH} not found; "
              "using made-up data. These scores say nothing about the system.")
        df = generate_synthetic_training_data()

    split = int(len(df) * TRAIN_FRACTION)
    train, test = df.iloc[:split], df.iloc[split:]

    model = RandomForestRegressor(n_estimators=100, max_depth=10, random_state=42)
    model.fit(train[FEATURE_COLUMNS], train[TARGET_COLUMN])
    forest = score("random_forest", test[TARGET_COLUMN], model.predict(test[FEATURE_COLUMNS]))

    if use_real_data:
        results = pd.DataFrame([
            score("baseline_formula", test[TARGET_COLUMN], predict_baseline(test)),
            forest,
        ])
        results["train_rows"] = len(train)
        results["test_rows"] = len(test)
        results.to_csv(RESULTS_PATH, index=False)
        print(f"\n{results.to_string(index=False)}\n\nSaved to {RESULTS_PATH}")
    else:
        # No stops or routes to run the formula on, so no comparison is saved
        print(f"Synthetic Random Forest -> MAE: {forest['mae_min']} min, RMSE: {forest['rmse_min']} min")

    os.makedirs(os.path.dirname(output_path) or ".", exist_ok=True)
    joblib.dump(model, output_path)
    print(f"Model saved to {output_path}")


if __name__ == "__main__":
    train_eta_model()
