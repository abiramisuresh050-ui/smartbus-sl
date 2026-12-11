"""
Feature definitions shared by the ETA export, training and inference scripts.
"""

FEATURE_COLUMNS = ["distance_km", "hour", "day_of_week", "is_peak", "occupancy_rate"]
TARGET_COLUMN = "duration_min"


def is_peak_hour(hour: int) -> int:
    """1 for the 07:00-09:59 and 16:00-19:59 peaks (local time), else 0."""
    return int(7 <= hour <= 9 or 16 <= hour <= 19)
