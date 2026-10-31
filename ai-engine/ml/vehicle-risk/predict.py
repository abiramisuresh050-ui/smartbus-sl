"""
Inference script for predicting bus driving safety / risk score.
"""
import os
import joblib
import pandas as pd


class VehicleRiskPredictor:
    """Evaluates telemetry feeds to output real-time driver risk rating."""

    def __init__(self, model_path: str = "models/vehicle_risk_model.joblib"):
        self.model_path = model_path
        self.model = None
        self._load_model()

    def _load_model(self):
        if os.path.exists(self.model_path):
            self.model = joblib.load(self.model_path)

    def evaluate_risk(
        self,
        speed_kmh: float,
        acceleration_mps2: float,
        sharp_turn_count: int,
        rapid_braking_count: int,
        speeding_duration_sec: float
    ) -> float:
        """Returns risk score between 0.0 (safe) and 100.0 (hazardous)."""
        if self.model is None:
            # Fallback heuristic calculation
            heuristic = (speed_kmh * 0.4) + (abs(acceleration_mps2) * 5) + (sharp_turn_count * 5)
            return round(min(100.0, max(0.0, heuristic)), 2)

        data = pd.DataFrame([{
            "speed_kmh": speed_kmh,
            "acceleration_mps2": acceleration_mps2,
            "sharp_turn_count": sharp_turn_count,
            "rapid_braking_count": rapid_braking_count,
            "speeding_violation_duration_sec": speeding_duration_sec
        }])

        score = self.model.predict(data)[0]
        return round(float(min(100.0, max(0.0, score))), 2)


if __name__ == "__main__":
    predictor = VehicleRiskPredictor()
    score = predictor.evaluate_risk(62.0, -2.8, 1, 2, 8.0)
    print(f"Vehicle Risk Score: {score}/100")

