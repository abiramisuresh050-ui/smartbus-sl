"""
Offline inference demo for the ETA experiment. The application does not call this.
"""
import os
import joblib
import pandas as pd

from ml.eta.preprocessing import FEATURE_COLUMNS, is_peak_hour


class ETAPredictor:
    """Loads trained ETA pipeline and performs live arrival predictions."""

    def __init__(self, model_path: str = "models/eta_model.joblib"):
        self.model_path = model_path
        self.pipeline = None
        self._load_model()

    def _load_model(self):
        if os.path.exists(self.model_path):
            self.pipeline = joblib.load(self.model_path)
        else:
            print(f"Warning: ETA model at {self.model_path} not found. Please train model first.")

    def predict_segment_eta(
        self,
        distance_km: float,
        hour: int,
        day_of_week: int,
        occupancy_rate: float
    ) -> float:
        """Predicts the travel time (in minutes) for a stop-to-stop segment."""
        if self.pipeline is None:
            # Fallback heuristic calculation if model file is missing
            speed = max(10.0, 25.0 * (1.0 - (occupancy_rate / 250.0)))
            return round((distance_km / speed) * 60.0, 2)

        input_data = pd.DataFrame([{
            "distance_km": distance_km,
            "hour": hour,
            "day_of_week": day_of_week,
            "is_peak": is_peak_hour(hour),
            "occupancy_rate": occupancy_rate
        }])[FEATURE_COLUMNS]

        predicted_minutes = self.pipeline.predict(input_data)[0]
        return round(float(predicted_minutes), 2)


if __name__ == "__main__":
    predictor = ETAPredictor()
    sample_eta = predictor.predict_segment_eta(
        distance_km=2.4,
        hour=8,
        day_of_week=2,
        occupancy_rate=75.0
    )
    print(f"Estimated segment ETA: {sample_eta} minutes")
