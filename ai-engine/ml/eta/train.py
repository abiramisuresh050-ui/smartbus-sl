"""
Training pipeline for Random Forest Regressor ETA model.
"""
import os
import joblib
import numpy as np
import pandas as pd
from sklearn.ensemble import RandomForestRegressor
from sklearn.metrics import mean_absolute_error, root_mean_squared_error
from sklearn.model_selection import train_test_split
from sklearn.pipeline import Pipeline

from ml.eta.preprocessing import build_preprocessor, FEATURE_COLUMNS


def generate_synthetic_training_data(n_samples: int = 1000) -> pd.DataFrame:
    """Generates synthetic historical bus trip observations for initial training."""
    np.random.seed(42)
    distances = np.random.uniform(0.5, 5.0, n_samples)
    hours = np.random.randint(6, 22, n_samples)
    days = np.random.randint(0, 7, n_samples)
    is_peak = ((hours >= 7) & (hours <= 9)) | ((hours >= 16) & (hours <= 19))
    occupancies = np.random.uniform(10.0, 100.0, n_samples)
    weather = np.random.choice(["Clear", "Rainy", "Overcast"], n_samples)
    base_speed = np.random.uniform(15.0, 35.0, n_samples)

    # Base travel duration calculation
    durations = (distances / base_speed) * 60.0
    # Add peak hour and crowd boarding delay penalties
    durations += is_peak * np.random.uniform(3.0, 8.0, n_samples)
    durations += (occupancies / 100.0) * np.random.uniform(1.0, 4.0, n_samples)

    df = pd.DataFrame({
        "segment_distance_km": distances,
        "hour_of_day": hours,
        "day_of_week": days,
        "is_peak_hour": is_peak.astype(int),
        "occupancy_rate": occupancies,
        "weather_condition": weather,
        "historical_speed_kmh": base_speed,
        "actual_duration_minutes": np.round(durations, 2)
    })
    return df


def train_eta_model(output_path: str = "models/eta_model.joblib"):
    """Trains and serializes the ETA regressor pipeline."""
    print("Generating/loading ETA training dataset...")
    df = generate_synthetic_training_data(1500)
    X = df[FEATURE_COLUMNS]
    y = df["actual_duration_minutes"]

    X_train, X_test, y_train, y_test = train_test_split(X, y, test_size=0.2, random_state=42)

    pipeline = Pipeline([
        ("preprocessor", build_preprocessor()),
        ("regressor", RandomForestRegressor(n_estimators=100, max_depth=10, random_state=42))
    ])

    print("Fitting Random Forest Regressor...")
    pipeline.fit(X_train, y_train)

    preds = pipeline.predict(X_test)
    mae = mean_absolute_error(y_test, preds)
    rmse = root_mean_squared_error(y_test, preds)
    print(f"Model Evaluation -> MAE: {mae:.2f} min, RMSE: {rmse:.2f} min")

    os.makedirs(os.path.dirname(output_path), exist_ok=True)
    joblib.dump(pipeline, output_path)
    print(f"Trained model exported successfully to: {output_path}")


if __name__ == "__main__":
    train_eta_model()

