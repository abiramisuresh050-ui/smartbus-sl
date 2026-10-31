"""
Training script for the vehicle safety and risk scoring model.
"""
import os
import joblib
import numpy as np
import pandas as pd
from sklearn.ensemble import GradientBoostingRegressor
from sklearn.model_selection import train_test_split

from ml.vehicle_risk.preprocessing import RISK_FEATURE_COLUMNS


def generate_synthetic_telemetry(n_samples: int = 800) -> pd.DataFrame:
    """Generates synthetic bus driver telemetry data."""
    np.random.seed(42)
    speeds = np.random.uniform(20.0, 75.0, n_samples)
    accels = np.random.uniform(-4.0, 3.5, n_samples)
    turns = np.random.poisson(lam=1.2, size=n_samples)
    braking = np.random.poisson(lam=1.5, size=n_samples)
    speeding_sec = np.random.exponential(scale=10.0, size=n_samples)

    # Risk score calculation: 0 (safe) to 100 (high risk)
    risk_scores = (
        (speeds / 80.0) * 30.0 +
        np.abs(accels) * 8.0 +
        turns * 6.0 +
        braking * 7.0 +
        (speeding_sec / 30.0) * 20.0
    )
    risk_scores = np.clip(risk_scores, 5.0, 100.0)

    return pd.DataFrame({
        "speed_kmh": speeds,
        "acceleration_mps2": accels,
        "sharp_turn_count": turns,
        "rapid_braking_count": braking,
        "speeding_violation_duration_sec": speeding_sec,
        "risk_score": np.round(risk_scores, 2)
    })


def train_risk_model(output_path: str = "models/vehicle_risk_model.joblib"):
    """Fits and exports vehicle risk model."""
    print("Generating telemetry dataset...")
    df = generate_synthetic_telemetry()
    X = df[RISK_FEATURE_COLUMNS]
    y = df["risk_score"]

    X_train, X_test, y_train, y_test = train_test_split(X, y, test_size=0.2, random_state=42)

    model = GradientBoostingRegressor(n_estimators=100, max_depth=4, random_state=42)
    model.fit(X_train, y_train)

    os.makedirs(os.path.dirname(output_path), exist_ok=True)
    joblib.dump(model, output_path)
    print(f"Vehicle risk model saved to: {output_path}")


if __name__ == "__main__":
    train_risk_model()

