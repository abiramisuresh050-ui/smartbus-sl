"""
Inference script for predicting bus segment arrival ETA.
"""
import os
import joblib
import pandas as pd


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
        occupancy_rate: float,
        weather: str = "Clear",
        historical_speed: float = 25.0
    ) -> float:
        """Predicts estimated time of arrival (in minutes) for a route segment."""
        if self.pipeline is None:
            # Fallback heuristic calculation if model file is missing
            speed = max(10.0, historical_speed * (1.0 - (occupancy_rate / 250.0)))
            return round((distance_km / speed) * 60.0, 2)

        is_peak = 1 if ((7 <= hour <= 9) or (16 <= hour <= 19)) else 0
        input_data = pd.DataFrame([{
            "segment_distance_km": distance_km,
            "hour_of_day": hour,
            "day_of_week": day_of_week,
            "is_peak_hour": is_peak,
            "occupancy_rate": occupancy_rate,
            "weather_condition": weather,
            "historical_speed_kmh": historical_speed
        }])

        predicted_minutes = self.pipeline.predict(input_data)[0]
        return round(float(predicted_minutes), 2)


if __name__ == "__main__":
    predictor = ETAPredictor()
    sample_eta = predictor.predict_segment_eta(
        distance_km=2.4,
        hour=8,
        day_of_week=2,
        occupancy_rate=75.0,
        weather="Rainy"
    )
    print(f"Estimated segment ETA: {sample_eta} minutes")

