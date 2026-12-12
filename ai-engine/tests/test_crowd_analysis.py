"""
Unit Tests for SmartBus SL Edge Vision Crowd Analysis Module.
Verifies person detection fallback, ByteTrack tracking, line-crossing counting,
hysteresis crowd classification, and occupancy boundary clamping.
"""
import unittest
import sys
import os

# Include parent ai-engine directory in path
current_dir = os.path.dirname(os.path.abspath(__file__))
ai_engine_dir = os.path.dirname(current_dir)
if ai_engine_dir not in sys.path:
    sys.path.insert(0, ai_engine_dir)

from crowd_analysis.config import CrowdAnalysisConfig
from crowd_analysis.counter import LineCrossingCounter
from crowd_analysis.tracker import ByteTrackWrapper, TrackItem, compute_iou
from crowd_analysis.detector import PersonDetector
from crowd_analysis.camera import CameraStream, SyntheticFrame


class TestLineCrossingCounter(unittest.TestCase):
    def setUp(self):
        # 50 seat bus with 0.5 doorway line (y=240 on 480h frame)
        self.counter = LineCrossingCounter(
            line_y=0.5,
            total_capacity=50,
            max_capacity=65,
            min_displacement_px=10.0,
            hysteresis_percent=3.0
        )
        self.frame_h = 480

    def test_initial_state(self):
        self.assertEqual(self.counter.in_count, 0)
        self.assertEqual(self.counter.out_count, 0)
        self.assertEqual(self.counter.current_occupancy, 0)
        self.assertEqual(self.counter.crowd_level, "Low")

    def test_single_boarding_event(self):
        # Frame 1: Passenger #1 above door line (y=200 < 240)
        tracks_f1 = [{
            "track_id": 1,
            "centroid": (320.0, 200.0),
            "bbox": [290, 150, 350, 250]
        }]
        res1 = self.counter.update(tracks_f1, self.frame_h)
        self.assertEqual(res1["in_count"], 0)
        self.assertEqual(res1["current_occupancy"], 0)

        # Frame 2: Passenger #1 crosses below door line (y=260 > 240, displacement +60px)
        tracks_f2 = [{
            "track_id": 1,
            "centroid": (320.0, 260.0),
            "bbox": [290, 210, 350, 310]
        }]
        res2 = self.counter.update(tracks_f2, self.frame_h)
        self.assertEqual(res2["in_count"], 1)
        self.assertEqual(res2["out_count"], 0)
        self.assertEqual(res2["current_occupancy"], 1)
        self.assertEqual(res2["recent_event"], "IN")
        self.assertEqual(res2["recent_event_track_id"], 1)

    def test_single_alighting_event_clamping(self):
        # Frame 1: Passenger #2 below door line (y=260 > 240)
        tracks_f1 = [{
            "track_id": 2,
            "centroid": (320.0, 260.0),
            "bbox": [290, 210, 350, 310]
        }]
        self.counter.update(tracks_f1, self.frame_h)

        # Frame 2: Passenger #2 moves above door line (y=200 < 240, displacement -60px)
        tracks_f2 = [{
            "track_id": 2,
            "centroid": (320.0, 200.0),
            "bbox": [290, 150, 350, 250]
        }]
        res = self.counter.update(tracks_f2, self.frame_h)
        self.assertEqual(res["out_count"], 1)
        # Net occupancy must NEVER fall below 0
        self.assertEqual(res["current_occupancy"], 0)
        self.assertEqual(res["recent_event"], "OUT")

    def test_deduplication_does_not_double_count(self):
        # Frame 1: Above
        self.counter.update([{"track_id": 1, "centroid": (320.0, 200.0), "bbox": [0,0,0,0]}], self.frame_h)
        # Frame 2: Below (Crossed IN)
        self.counter.update([{"track_id": 1, "centroid": (320.0, 255.0), "bbox": [0,0,0,0]}], self.frame_h)
        self.assertEqual(self.counter.in_count, 1)

        # Frame 3: Still below (continuing walking inside bus)
        res = self.counter.update([{"track_id": 1, "centroid": (320.0, 290.0), "bbox": [0,0,0,0]}], self.frame_h)
        # Must still be 1, NOT 2!
        self.assertEqual(res["in_count"], 1)
        self.assertEqual(res["current_occupancy"], 1)

    def test_stationary_loitering_filtered(self):
        # Commuter at doorway moving 2px (less than min_displacement_px=10)
        self.counter.update([{"track_id": 5, "centroid": (320.0, 239.0), "bbox": [0,0,0,0]}], self.frame_h)
        res = self.counter.update([{"track_id": 5, "centroid": (320.0, 241.0), "bbox": [0,0,0,0]}], self.frame_h)
        # Displacement was only 2px, so crossing should be filtered out
        self.assertEqual(res["in_count"], 0)

    def test_hysteresis_crowd_classification(self):
        # Capacity is 50.
        # 1. 20 passengers -> 40% -> "Low"
        self.counter.calibrate(20)
        self.assertEqual(self.counter.crowd_level, "Low")
        self.assertEqual(self.counter.current_occupancy, 20)

        # 2. 25 passengers -> 50% -> transitions to "Moderate"
        self.counter.calibrate(25)
        self.assertEqual(self.counter.crowd_level, "Moderate")

        # 3. Fluctuation: drops to 24 passengers (48%).
        # Due to 3% hysteresis, Moderate requires dropping below (50 - 3) = 47% to become Low.
        # At 48%, it must STAY "Moderate" to prevent UI flickering!
        self.counter.calibrate(24)
        self.assertEqual(self.counter.crowd_level, "Moderate")

        # 4. Drops to 23 passengers (46%). 46% < 47%, so it transitions down to "Low".
        self.counter.calibrate(23)
        self.assertEqual(self.counter.crowd_level, "Low")

        # 5. Escalation: rises to 43 passengers (86%). 86% >= 85%, so it transitions to "Crowded".
        self.counter.calibrate(43)
        self.assertEqual(self.counter.crowd_level, "Crowded")

        # 6. Fluctuation: drops to 42 passengers (84%).
        # Crowded requires dropping below (85 - 3) = 82% to return to Moderate.
        # At 84%, it must STAY "Crowded"!
        self.counter.calibrate(42)
        self.assertEqual(self.counter.crowd_level, "Crowded")

        # 7. Drops to 40 passengers (80%). 80% < 82%, transitions down to "Moderate".
        self.counter.calibrate(40)
        self.assertEqual(self.counter.crowd_level, "Moderate")

    def test_terminal_reset(self):
        self.counter.calibrate(35)
        self.assertEqual(self.counter.current_occupancy, 35)

        self.counter.reset()
        self.assertEqual(self.counter.in_count, 0)
        self.assertEqual(self.counter.out_count, 0)
        self.assertEqual(self.counter.current_occupancy, 0)
        self.assertEqual(self.counter.crowd_level, "Low")

    def test_vertical_line_crossing_left_to_right(self):
        # Vertical counter: x threshold at 0.5 * 640 = 320px
        vertical_counter = LineCrossingCounter(
            line_y=0.5,
            total_capacity=50,
            orientation="vertical",
            in_direction="left_to_right",
            min_displacement_px=15.0
        )
        frame_w = 640
        frame_h = 480

        # Frame 1: Person #10 on the left (x=280 < 320)
        vertical_counter.update([{"track_id": 10, "centroid": (280.0, 240.0), "bbox": [0,0,0,0]}], frame_h, frame_w)
        self.assertEqual(vertical_counter.in_count, 0)

        # Frame 2: Person #10 walks to the RIGHT side (x=350 > 320, +70px displacement)
        res = vertical_counter.update([{"track_id": 10, "centroid": (350.0, 240.0), "bbox": [0,0,0,0]}], frame_h, frame_w)
        self.assertEqual(res["in_count"], 1)
        self.assertEqual(res["out_count"], 0)
        self.assertEqual(res["current_occupancy"], 1)
        self.assertEqual(res["recent_event"], "IN")

        # Frame 3: Person #20 on the right (x=360 > 320)
        vertical_counter.update([{"track_id": 20, "centroid": (360.0, 240.0), "bbox": [0,0,0,0]}], frame_h, frame_w)
        # Frame 4: Person #20 walks to the LEFT side (x=270 < 320, -90px displacement)
        res2 = vertical_counter.update([{"track_id": 20, "centroid": (270.0, 240.0), "bbox": [0,0,0,0]}], frame_h, frame_w)
        self.assertEqual(res2["out_count"], 1)
        self.assertEqual(res2["current_occupancy"], 0)
        self.assertEqual(res2["recent_event"], "OUT")


class TestMultiObjectTracker(unittest.TestCase):
    def setUp(self):
        self.tracker = ByteTrackWrapper(track_thresh=0.4, match_thresh=0.3, max_lost_frames=5)

    def test_compute_iou(self):
        box1 = [10.0, 10.0, 50.0, 50.0]
        box2 = [10.0, 10.0, 50.0, 50.0]
        self.assertAlmostEqual(compute_iou(box1, box2), 1.0)

        # Disjoint boxes
        box3 = [100.0, 100.0, 150.0, 150.0]
        self.assertEqual(compute_iou(box1, box3), 0.0)

        # 50% overlap box
        box4 = [10.0, 10.0, 30.0, 50.0]
        self.assertGreater(compute_iou(box1, box4), 0.0)

    def test_track_continuity(self):
        # Frame 1: Detection at (100, 100) -> (150, 200)
        dets_f1 = [{"bbox": [100.0, 100.0, 150.0, 200.0], "conf": 0.9}]
        tracks_f1 = self.tracker.update(dets_f1)
        self.assertEqual(len(tracks_f1), 1)
        assigned_id = tracks_f1[0]["track_id"]

        # Frame 2: Slightly shifted detection (104, 108) -> (154, 208)
        dets_f2 = [{"bbox": [104.0, 108.0, 154.0, 208.0], "conf": 0.88}]
        tracks_f2 = self.tracker.update(dets_f2)
        self.assertEqual(len(tracks_f2), 1)
        # Must maintain the same track ID
        self.assertEqual(tracks_f2[0]["track_id"], assigned_id)

    def test_pruning_lost_tracks(self):
        # Frame 1: Track created
        self.tracker.update([{"bbox": [50.0, 50.0, 90.0, 120.0], "conf": 0.85}])
        self.assertEqual(len(self.tracker.active_tracks), 1)

        # Advance 6 frames without detections (max_lost_frames = 5)
        for _ in range(6):
            self.tracker.update([])

        # Active tracks dictionary should now be empty
        self.assertEqual(len(self.tracker.active_tracks), 0)


class TestCameraStreamAndSynthetic(unittest.TestCase):
    def test_synthetic_stream_generates_frames(self):
        cam = CameraStream(source="mock", target_fps=60)
        self.assertTrue(cam.start())
        self.assertTrue(cam.is_synthetic_mode)

        frames_gen = cam.frames()
        frame1 = next(frames_gen)
        self.assertIsNotNone(frame1)
        self.assertEqual(frame1.width, 640)
        self.assertEqual(frame1.height, 480)
        cam.stop()

    def test_person_detector_handles_synthetic_frames(self):
        detector = PersonDetector(model_path="models/yolov8n.pt", confidence=0.45)
        mock_frame = SyntheticFrame(640, 480, 10)
        mock_frame.mock_detections = [{
            "bbox": [100, 100, 200, 300],
            "conf": 0.89,
            "class_id": 0,
            "label": "person"
        }]
        dets = detector.detect(mock_frame)
        self.assertEqual(len(dets), 1)
        self.assertEqual(dets[0]["class_id"], 0)


if __name__ == "__main__":
    unittest.main()
