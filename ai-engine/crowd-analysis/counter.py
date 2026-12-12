"""
Line-crossing passenger counter and occupancy estimator for SmartBus SL.
Calculates boarding (IN) and alighting (OUT) events at vehicle doorways,
applies hysteresis crowd density classification, and bounds net occupancy.
"""
import logging
from typing import Dict, Any, Set, Tuple, List, Optional

logger = logging.getLogger(__name__)


class LineCrossingCounter:
    """
    Detects when passenger centroids cross a defined door threshold line (IN/OUT),
    tracks vehicle occupancy, and computes crowd density classifications.
    """

    def __init__(
        self,
        line_y: float = 0.5,
        total_capacity: int = 54,
        max_capacity: int = 69,
        min_displacement_px: float = 15.0,
        hysteresis_percent: float = 3.0,
        orientation: str = "horizontal",
        in_direction: Optional[str] = None
    ):
        self.orientation = orientation.lower()
        self.line_y = line_y
        self.line_pos = line_y
        self.total_capacity = max(1, total_capacity)
        self.max_capacity = max(self.total_capacity, max_capacity)
        self.min_displacement_px = min_displacement_px
        self.hysteresis_percent = hysteresis_percent

        if in_direction:
            self.in_direction = in_direction.lower()
        else:
            self.in_direction = "left_to_right" if self.orientation == "vertical" else "top_to_bottom"

        self.in_count = 0
        self.out_count = 0
        self.current_occupancy = 0
        self.crowd_level = "Low"

        # Previous centroid coordinates per track ID: {track_id: position}
        self.tracked_positions: Dict[int, float] = {}

        # Trajectory history for displacement validation: {track_id: origin_pos}
        self.track_origins: Dict[int, float] = {}

        # Track IDs that have triggered crossing events: prevents multi-counting on jitter
        self.counted_in_ids: Set[int] = set()
        self.counted_out_ids: Set[int] = set()

        # Telemetry event notification for active frame
        self.latest_event: Optional[str] = None
        self.latest_event_track_id: Optional[int] = None

    def update(
        self,
        tracks: List[Dict[str, Any]],
        frame_height: int,
        frame_width: int = 640
    ) -> Dict[str, Any]:
        """
        Process tracks, calculate line transitions, and update total occupancy.

        Args:
            tracks: List of tracked objects from tracker (with 'track_id', 'centroid', etc.)
            frame_height: Height of video frame in pixels.
            frame_width: Width of video frame in pixels.

        Returns:
            Dictionary with counts, net occupancy, occupancy rate, and crowd level.
        """
        dim = frame_width if self.orientation == "vertical" else frame_height
        threshold = self.line_pos * dim if self.line_pos <= 1.0 else self.line_pos
        coord_idx = 0 if self.orientation == "vertical" else 1

        self.latest_event = None
        self.latest_event_track_id = None

        active_ids = set()

        for track in tracks:
            track_id = track["track_id"]
            pos = track["centroid"][coord_idx]
            active_ids.add(track_id)

            if track_id not in self.track_origins:
                self.track_origins[track_id] = pos

            if track_id in self.tracked_positions:
                prev_pos = self.tracked_positions[track_id]
                origin_pos = self.track_origins[track_id]
                displacement = pos - origin_pos

                # Determine whether positive displacement corresponds to IN or OUT
                is_forward_in = self.in_direction in ("top_to_bottom", "left_to_right")

                if is_forward_in:
                    crossed_in = (prev_pos < threshold <= pos) and (displacement >= self.min_displacement_px)
                    crossed_out = (prev_pos > threshold >= pos) and (displacement <= -self.min_displacement_px)
                else:
                    crossed_in = (prev_pos > threshold >= pos) and (displacement <= -self.min_displacement_px)
                    crossed_out = (prev_pos < threshold <= pos) and (displacement >= self.min_displacement_px)

                # Boarding Event (IN)
                if crossed_in and track_id not in self.counted_in_ids:
                    self.in_count += 1
                    self.counted_in_ids.add(track_id)
                    # If this ID was previously counted as out, clear that state
                    self.counted_out_ids.discard(track_id)
                    self.latest_event = "IN"
                    self.latest_event_track_id = track_id
                    logger.info(f"Passenger #{track_id} BOARDED (IN) - Total In: {self.in_count}")

                # Alighting Event (OUT)
                elif crossed_out and track_id not in self.counted_out_ids:
                    self.out_count += 1
                    self.counted_out_ids.add(track_id)
                    self.counted_in_ids.discard(track_id)
                    self.latest_event = "OUT"
                    self.latest_event_track_id = track_id
                    logger.info(f"Passenger #{track_id} ALIGHTED (OUT) - Total Out: {self.out_count}")

            self.tracked_positions[track_id] = pos

        # Clean up stale memory for IDs that have permanently left the frame
        all_tracked_ids = list(self.tracked_positions.keys())
        for tid in all_tracked_ids:
            if tid not in active_ids:
                # If lost for a while, can gradually clean up counted sets if needed
                pass

        # Calculate Net Occupancy clamped safely between 0 and max_capacity
        raw_occupancy = self.in_count - self.out_count
        self.current_occupancy = max(0, min(self.max_capacity, raw_occupancy))

        occupancy_rate = min(100.0, (self.current_occupancy / self.total_capacity) * 100.0)
        self.crowd_level = self._classify_with_hysteresis(occupancy_rate)

        seats_available = max(0, self.total_capacity - self.current_occupancy)

        return {
            "in_count": self.in_count,
            "out_count": self.out_count,
            "current_occupancy": self.current_occupancy,
            "occupancy_rate": round(occupancy_rate, 1),
            "crowd_level": self.crowd_level,
            "capacity": self.total_capacity,
            "seats_available": seats_available,
            "recent_event": self.latest_event,
            "recent_event_track_id": self.latest_event_track_id
        }

    def _classify_with_hysteresis(self, rate: float) -> str:
        """
        Classifies crowd level with a hysteresis buffer (e.g. 3%)
        to prevent label flapping around 50% and 85% boundaries.
        """
        margin = self.hysteresis_percent

        if self.crowd_level == "Low":
            # Must strictly cross 50% to transition to Moderate, or 85% for direct jump to Crowded
            if rate >= 85.0:
                return "Crowded"
            elif rate >= 50.0:
                return "Moderate"
            return "Low"

        elif self.crowd_level == "Moderate":
            # Drops to Low only if falling below (50 - margin)
            if rate < (50.0 - margin):
                return "Low"
            # Escalates to Crowded only if crossing 85%
            elif rate >= 85.0:
                return "Crowded"
            return "Moderate"

        elif self.crowd_level == "Crowded":
            # Drops to Low if plummeting below (50 - margin)
            if rate < (50.0 - margin):
                return "Low"
            # De-escalates to Moderate only if falling below (85 - margin)
            elif rate < (85.0 - margin):
                return "Moderate"
            return "Crowded"

        # Default fallback
        if rate < 50.0:
            return "Low"
        elif rate < 85.0:
            return "Moderate"
        return "Crowded"

    def reset(self) -> None:
        """
        Reset counter to 0 (e.g., when reaching route terminal or on driver reset).
        Eliminates accumulated sensor drift.
        """
        self.in_count = 0
        self.out_count = 0
        self.current_occupancy = 0
        self.crowd_level = "Low"
        self.tracked_positions.clear()
        self.track_origins.clear()
        self.counted_in_ids.clear()
        self.counted_out_ids.clear()
        self.latest_event = None
        self.latest_event_track_id = None
        logger.info("LineCrossingCounter reset to 0 (Terminal Turnaround Calibration).")

    def calibrate(self, verified_occupancy: int) -> None:
        """
        Calibrate counter to a verified physical passenger count.
        """
        verified = max(0, min(self.max_capacity, verified_occupancy))
        self.current_occupancy = verified
        self.in_count = verified
        self.out_count = 0
        self.counted_in_ids.clear()
        self.counted_out_ids.clear()
        occupancy_rate = min(100.0, (self.current_occupancy / self.total_capacity) * 100.0)
        self.crowd_level = self._classify_with_hysteresis(occupancy_rate)
        logger.info(f"LineCrossingCounter calibrated manually to {verified} passengers.")
