"""
Data preprocessing and feature engineering pipeline for bus segment ETA prediction.
"""
from typing import Tuple
import pandas as pd
from sklearn.compose import ColumnTransformer
from sklearn.preprocessing import OneHotEncoder, StandardScaler


FEATURE_COLUMNS = [
    "segment_distance_km",
    "hour_of_day",
    "day_of_week",
    "is_peak_hour",
    "occupancy_rate",
    "weather_condition",
    "historical_speed_kmh"
]


def build_preprocessor() -> ColumnTransformer:
    """Creates a scikit-learn ColumnTransformer for ETA feature preprocessing."""
    numeric_features = [
        "segment_distance_km",
        "hour_of_day",
        "day_of_week",
        "is_peak_hour",
        "occupancy_rate",
        "historical_speed_kmh"
    ]
    categorical_features = ["weather_condition"]

    preprocessor = ColumnTransformer(
        transformers=[
            ("num", StandardScaler(), numeric_features),
            ("cat", OneHotEncoder(handle_unknown="ignore"), categorical_features)
        ]
    )
    return preprocessor


def extract_features(df: pd.DataFrame) -> Tuple[pd.DataFrame, pd.Series]:
    """Extracts features (X) and target ETA in minutes (y) from input trip records."""
    X = df[FEATURE_COLUMNS].copy()
    y = df["actual_duration_minutes"] if "actual_duration_minutes" in df.columns else None
    return X, y

