"""
Pre-trained YOLOv8 person detection module.
"""
import logging
from typing import List, Dict, Any
import numpy as np

logger = logging.getLogger(__name__)


class PersonDetector:
    """Wrapper around pre-trained YOLOv8 model for person detection."""

    def __init__(self, model_path: str = "models/yolov8n.pt", confidence: float = 0.45):
        self.model_path = model_path
        self.confidence = confidence
        self.model = None
        self._load_model()

    def _load_model(self) -> None:
        """Loads Ultralytics YOLOv8 model."""
        try:
            from ultralytics import YOLO
            logger.info(f"Loading YOLOv8 weights from {self.model_path}")
            self.model = YOLO(self.model_path)
        except Exception as e:
            logger.warning(f"Could not load YOLO model directly ({e}). Ensure ultralytics is installed.")

    def detect(self, frame: np.ndarray) -> List[Dict[str, Any]]:
        """
        Run person detection on a single frame.

        Returns:
            List of detected bounding boxes: [{'bbox': [x1, y1, x2, y2], 'conf': float, 'class_id': 0}]
        """
        if self.model is None:
            return []

        # Class 0 corresponds to person in the standard COCO dataset
        results = self.model(frame, classes=[0], conf=self.confidence, verbose=False)
        detections = []

        for r in results:
            boxes = r.boxes
            for box in boxes:
                xyxy = box.xyxy[0].tolist()
                conf = float(box.conf[0])
                cls_id = int(box.cls[0])
                detections.append({
                    "bbox": xyxy,
                    "conf": conf,
                    "class_id": cls_id
                })

        return detections

