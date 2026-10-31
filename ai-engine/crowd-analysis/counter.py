"""
Line-crossing passenger counter and occupancy estimator.
"""
from typing import Dict, Tuple, Set


class LineCrossingCounter:
    """Detects when passenger centroids cross a defined door threshold line (IN/OUT)."""

    def __init__(self, line_y: float = 0.5, total_capacity: int = 54):
        self.line_y = line_y
        self.total_capacity = total_capacity
        self.in_count = 0
        self.out_count = 0
        self.tracked_positions: Dict[int, float] = {}
        self.counted_ids: Set[int] = set()

    def update(self, tracks, frame_height: int) -> Dict[str, any]:
        """
        Process tracks, calculate line transitions, and update total occupancy.
        """
        threshold_y = self.line_y * frame_height if self.line_y <= 1.0 else self.line_y

        for track in tracks:
            track_id = track["track_id"]
            cy = track["centroid"][1]

            if track_id in self.tracked_positions:
                prev_y = self.tracked_positions[track_id]

                # Crossed from above threshold to below threshold -> Boarding (IN)
                if prev_y < threshold_y and cy >= threshold_y and track_id not in self.counted_ids:
                    self.in_count += 1
                    self.counted_ids.add(track_id)

                # Crossed from below threshold to above threshold -> Alighting (OUT)
                elif prev_y > threshold_y and cy <= threshold_y and track_id not in self.counted_ids:
                    self.out_count += 1
                    self.counted_ids.add(track_id)

            self.tracked_positions[track_id] = cy

        current_occupancy = max(0, self.in_count - self.out_count)
        occupancy_rate = min(100.0, (current_occupancy / max(1, self.total_capacity)) * 100.0)

        # Categorize crowd status
        if occupancy_rate < 40.0:
            crowd_level = "Low"
        elif occupancy_rate < 80.0:
            crowd_level = "Moderate"
        else:
            crowd_level = "Crowded"

        return {
            "in_count": self.in_count,
            "out_count": self.out_count,
            "current_occupancy": current_occupancy,
            "occupancy_rate": round(occupancy_rate, 2),
            "crowd_level": crowd_level
        }

