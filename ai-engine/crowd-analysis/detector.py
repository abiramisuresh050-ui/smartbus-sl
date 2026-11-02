"""
Pre-trained YOLOv8 person detection module for SmartBus SL.
Detects human silhouettes (COCO class 0) from video frames.
"""
import logging
from typing import List, Dict, Any, Optional
import os

logger = logging.getLogger(__name__)


class PersonDetector:
    """Wrapper around pre-trained YOLOv8 model for person detection."""

    def __init__(self, model_path: str = "models/yolov8n.pt", confidence: float = 0.45):
        self.model_path = model_path
        self.confidence = confidence
        self.model = None
        self.is_synthetic = False
        self._load_model()

    def _load_model(self) -> None:
        """Loads Ultralytics YOLOv8 model, or falls back to synthetic mode."""
        try:
            from ultralytics import YOLO  # type: ignore
            # If path doesn't exist, YOLO will download to default or model_path
            logger.info(f"Loading YOLOv8 weights from {self.model_path}")
            self.model = YOLO(self.model_path)
            self.is_synthetic = False
        except ImportError:
            logger.warning(
                "Ultralytics package not installed. Running PersonDetector in synthetic/fallback mode."
            )
            self.is_synthetic = True
        except Exception as e:
            logger.warning(
                f"Could not load YOLO model from '{self.model_path}': {e}. Running in synthetic mode."
            )
            self.is_synthetic = True

    def detect(self, frame: Any) -> List[Dict[str, Any]]:
        """
        Run person detection on a single frame.

        Args:
            frame: NumPy ndarray image matrix (BGR) or synthetic frame.

        Returns:
            List of detected bounding boxes:
            [{'bbox': [x1, y1, x2, y2], 'conf': float, 'class_id': 0, 'label': 'person'}]
        """
        if self.model is None or self.is_synthetic:
            # Synthetic / fallback detection if frame provides mock annotations or return empty
            if hasattr(frame, "mock_detections"):
                return getattr(frame, "mock_detections")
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
