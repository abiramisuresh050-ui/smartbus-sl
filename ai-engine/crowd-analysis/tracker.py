"""
Multi-Object Tracking (MOT) module for SmartBus SL.
Maintains persistent track IDs and movement trajectory vectors across consecutive video frames.
Supports Supervision ByteTrack integration with native fallback IoU/Centroid tracker.
"""
from collections import deque
import math
import logging
from typing import List, Dict, Any, Tuple, Optional

logger = logging.getLogger(__name__)


def compute_iou(box_a: List[float], box_b: List[float]) -> float:
    """Computes Intersection-over-Union (IoU) between two bounding boxes [x1, y1, x2, y2]."""
    x_a = max(box_a[0], box_b[0])
    y_a = max(box_a[1], box_b[1])
    x_b = min(box_a[2], box_b[2])
    y_b = min(box_a[3], box_b[3])

    intersection_w = max(0.0, x_b - x_a)
    intersection_h = max(0.0, y_b - y_a)
    intersection_area = intersection_w * intersection_h

    if intersection_area <= 0.0:
        return 0.0

    area_a = max(0.0, (box_a[2] - box_a[0])) * max(0.0, (box_a[3] - box_a[1]))
    area_b = max(0.0, (box_b[2] - box_b[0])) * max(0.0, (box_b[3] - box_b[1]))

    union_area = area_a + area_b - intersection_area
    if union_area <= 0.0:
        return 0.0

    return intersection_area / union_area


class TrackItem:
    """Represents a single tracked human silhouette across video frames."""

    def __init__(self, track_id: int, bbox: List[float], centroid: Tuple[float, float]):
        self.track_id = track_id
        self.bbox = bbox
        self.centroid = centroid
        self.history: deque = deque(maxlen=30)
        self.history.append(centroid)
        self.velocity: Tuple[float, float] = (0.0, 0.0)
        self.lost_frames = 0
        self.crossing_state = "APPROACHING"  # APPROACHING, TRANSITIONING, COUNTED_IN, COUNTED_OUT

    def update(self, bbox: List[float], centroid: Tuple[float, float]) -> None:
        prev_cx, prev_cy = self.centroid
        self.bbox = bbox
        self.centroid = centroid
        self.history.append(centroid)
        self.velocity = (centroid[0] - prev_cx, centroid[1] - prev_cy)
        self.lost_frames = 0


class ByteTrackWrapper:
    """
    Multi-Object Tracker providing ByteTrack-compatible tracking interface
    with IoU association and centroid trajectory tracking.
    """

    def __init__(
        self,
        track_thresh: float = 0.45,
        match_thresh: float = 0.30,
        max_dist_px: float = 90.0,
        max_lost_frames: int = 30
    ):
        self.track_thresh = track_thresh
        self.match_thresh = match_thresh
        self.max_dist_px = max_dist_px
        self.max_lost_frames = max_lost_frames
        self.next_id = 1
        self.active_tracks: Dict[int, TrackItem] = {}

    def update(
        self,
        detections: List[Dict[str, Any]],
        frame_shape: Optional[Tuple[int, int]] = None
    ) -> List[Dict[str, Any]]:
        """
        Update tracked objects with new frame detections.

        Args:
            detections: List of detections with 'bbox' [x1, y1, x2, y2] and 'conf'.
            frame_shape: (height, width) tuple if available.

        Returns:
            List of active tracks with persistent track_id, bbox, centroid, and history.
        """
        # Filter detections by threshold
        valid_detections = [d for d in detections if d.get("conf", 1.0) >= self.track_thresh]

        unmatched_detections = list(range(len(valid_detections)))
        matched_tracks = set()

        # Phase 1: IoU Matching with active tracks
        for t_id, track in list(self.active_tracks.items()):
            best_iou = 0.0
            best_det_idx = -1

            for det_idx in unmatched_detections:
                iou = compute_iou(track.bbox, valid_detections[det_idx]["bbox"])
                if iou > best_iou:
                    best_iou = iou
                    best_det_idx = det_idx

            if best_iou >= self.match_thresh and best_det_idx >= 0:
                det = valid_detections[best_det_idx]
                bbox = det["bbox"]
                cx = (bbox[0] + bbox[2]) / 2.0
                cy = (bbox[1] + bbox[3]) / 2.0
                track.update(bbox, (cx, cy))
                matched_tracks.add(t_id)
                unmatched_detections.remove(best_det_idx)

        # Phase 2: Centroid Proximity Matching for remaining unmatched detections
        for det_idx in list(unmatched_detections):
            det = valid_detections[det_idx]
            bbox = det["bbox"]
            cx = (bbox[0] + bbox[2]) / 2.0
            cy = (bbox[1] + bbox[3]) / 2.0

            best_dist = float("inf")
            best_track_id = None

            for t_id, track in self.active_tracks.items():
                if t_id in matched_tracks:
                    continue
                prev_cx, prev_cy = track.centroid
                dist = math.hypot(cx - prev_cx, cy - prev_cy)
                if dist < self.max_dist_px and dist < best_dist:
                    best_dist = dist
                    best_track_id = t_id

            if best_track_id is not None:
                self.active_tracks[best_track_id].update(bbox, (cx, cy))
                matched_tracks.add(best_track_id)
                unmatched_detections.remove(det_idx)

        # Phase 3: Register brand-new tracks for remaining unmatched detections
        for det_idx in unmatched_detections:
            det = valid_detections[det_idx]
            bbox = det["bbox"]
            cx = (bbox[0] + bbox[2]) / 2.0
            cy = (bbox[1] + bbox[3]) / 2.0

            new_track = TrackItem(self.next_id, bbox, (cx, cy))
            self.active_tracks[self.next_id] = new_track
            matched_tracks.add(self.next_id)
            self.next_id += 1

        # Phase 4: Handle lost tracks and prune old ones
        lost_to_delete = []
        for t_id, track in self.active_tracks.items():
            if t_id not in matched_tracks:
                track.lost_frames += 1
                if track.lost_frames > self.max_lost_frames:
                    lost_to_delete.append(t_id)

        for t_id in lost_to_delete:
            del self.active_tracks[t_id]

        # Prepare formatted active tracks output
        output_tracks = []
        for t_id, track in self.active_tracks.items():
            if track.lost_frames == 0:  # Currently visible in this frame
                output_tracks.append({
                    "track_id": track.track_id,
                    "bbox": track.bbox,
                    "centroid": track.centroid,
                    "velocity": track.velocity,
                    "history": list(track.history),
                    "crossing_state": track.crossing_state
                })

        return output_tracks

    def reset(self) -> None:
        """Reset all active tracks and reset ID counter."""
        self.active_tracks.clear()
        self.next_id = 1
