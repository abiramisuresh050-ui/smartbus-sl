"""
Multi-object tracking using ByteTrack integration for consistent person identity across frames.
"""
from typing import List, Dict, Any
import numpy as np


class ByteTrackWrapper:
    """Manages object tracking IDs across consecutive video frames."""

    def __init__(self, track_thresh: float = 0.5, match_thresh: float = 0.8):
        self.track_thresh = track_thresh
        self.match_thresh = match_thresh
        self.next_id = 1
        self.active_tracks: Dict[int, Dict[str, Any]] = {}

    def update(self, detections: List[Dict[str, Any]], frame_shape: tuple) -> List[Dict[str, Any]]:
        """
        Update tracked objects with new frame detections.

        Returns:
            List of active tracks: [{'track_id': int, 'bbox': [x1, y1, x2, y2], 'centroid': (cx, cy)}]
        """
        tracked_objects = []

        for det in detections:
            bbox = det["bbox"]
            cx = (bbox[0] + bbox[2]) / 2.0
            cy = (bbox[1] + bbox[3]) / 2.0

            # Match with closest existing track within distance threshold
            matched_id = None
            min_dist = float("inf")

            for t_id, t_info in self.active_tracks.items():
                prev_cx, prev_cy = t_info["centroid"]
                dist = np.hypot(cx - prev_cx, cy - prev_cy)
                if dist < 60 and dist < min_dist:
                    min_dist = dist
                    matched_id = t_id

            if matched_id is None:
                matched_id = self.next_id
                self.next_id += 1

            self.active_tracks[matched_id] = {
                "bbox": bbox,
                "centroid": (cx, cy),
                "last_seen_centroid": (cx, cy)
            }

            tracked_objects.append({
                "track_id": matched_id,
                "bbox": bbox,
                "centroid": (cx, cy)
            })

        return tracked_objects

