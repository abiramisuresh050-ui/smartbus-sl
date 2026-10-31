"""
Preprocessing module for vehicle driving behavior and risk telemetry.
"""
from typing import Tuple
import pandas as pd
from sklearn.preprocessing import StandardScaler


RISK_FEATURE_COLUMNS = [
    "speed_kmh",
    "acceleration_mps2",
    "sharp_turn_count",
    "rapid_braking_count",
    "speeding_violation_duration_sec"
]


def extract_risk_features(df: pd.DataFrame) -> Tuple[pd.DataFrame, pd.Series]:
    """Extracts features and target safety score from vehicle telemetry logs."""
    X = df[RISK_FEATURE_COLUMNS].copy()
    y = df["risk_score"] if "risk_score" in df.columns else None
    return X, y

