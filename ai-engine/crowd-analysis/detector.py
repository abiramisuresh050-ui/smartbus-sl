"""
Pre-trained YOLOv8 person detection module for SmartBus SL.
Detects human silhouettes (COCO class 0) from video frames.
"""
import logging
from typing import List, Dict, Any, Optional

from crowd_analysis.config import DEFAULT_MODEL_PATH

logger = logging.getLogger(__name__)


class PersonDetector:
    """Wrapper around pre-trained YOLOv8 model for person detection."""

    def __init__(self, model_path: str = DEFAULT_MODEL_PATH, confidence: float = 0.45):
        self.model_path = model_path
        self.confidence = confidence
        self.model = None
        self.is_synthetic = False
        self._load_model()

    def _load_model(self) -> None:
        """Loads Ultralytics YOLOv8 model, or falls back to synthetic mode."""
        try:
            from ultralytics import YOLO  # type: ignore
            # If the file is missing, Ultralytics downloads it to model_path
            logger.info(f"Loading YOLOv8 weights from {self.model_path}")
            self.model = YOLO(self.model_path)
            self.is_synthetic = False
        except ImportError as e:
            self._enter_synthetic_mode(f"Ultralytics could not be imported: {e}")
        except Exception as e:
            self._enter_synthetic_mode(f"Could not load YOLO model from '{self.model_path}': {e}")

    def _enter_synthetic_mode(self, reason: str) -> None:
        """Switch to synthetic mode and say so loudly."""
        self.is_synthetic = True
        bar = "!" * 72
        logger.warning(
            f"\n{bar}\n"
            "!!  SYNTHETIC MODE - NO REAL PERSON DETECTION IS RUNNING\n"
            "!!  Real video frames will report ZERO people.\n"
            f"!!  Reason: {reason}\n"
            "!!  Setup steps: ai-engine/README.md\n"
            f"{bar}"
        )

    def detect(self, frame: Any) -> List[Dict[str, Any]]:
        """
        Run person detection on a single frame.

        Args:
            frame: NumPy ndarray image matrix (BGR) or synthetic frame.

        Returns:
            List of detected bounding boxes:
            [{'bbox': [x1, y1, x2, y2], 'conf': float, 'class_id': 0, 'label': 'person'}]
        """
        # Mock frames carry their own annotations and are not images YOLO can read
        if hasattr(frame, "mock_detections"):
            return frame.mock_detections

        if self.model is None or self.is_synthetic:
            return []

        try:
            # Class 0 corresponds to 'person' in standard COCO dataset
            results = self.model(frame, classes=[0], conf=self.confidence, verbose=False)
            detections = []

            for r in results:
                boxes = r.boxes
                for box in boxes:
                    xyxy = box.xyxy[0].tolist()
                    conf = float(box.conf[0])
                    cls_id = int(box.cls[0])
                    detections.append({
                        "bbox": [round(float(v), 2) for v in xyxy],
                        "conf": round(conf, 4),
                        "class_id": cls_id,
                        "label": "person"
                    })

            return detections
        except Exception as e:
            logger.error(f"Inference error during person detection: {e}")
            return []
