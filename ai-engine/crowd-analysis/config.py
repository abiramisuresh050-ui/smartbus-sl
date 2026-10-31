"""
Configuration settings for crowd analysis and video stream processing.
"""
import os
from dataclasses import dataclass, field
from typing import Tuple


@dataclass
class CrowdAnalysisConfig:
    # Camera / Stream source: 0 for webcam, RTSP url, or IP webcam HTTP stream
    video_source: str = os.getenv("VIDEO_SOURCE", "0")

    # Pre-trained YOLO model weight path
    model_path: str = os.getenv("YOLO_MODEL_PATH", "models/yolov8n.pt")

    # Detection confidence threshold
    confidence_threshold: float = float(os.getenv("CONFIDENCE_THRESHOLD", "0.45"))

    # Person class index in COCO dataset
    target_class_id: int = 0

    # Line-crossing coordinates (normalized (x1, y1) -> (x2, y2))
    crossing_line: Tuple[Tuple[float, float], Tuple[float, float]] = (
        (0.1, 0.5),
        (0.9, 0.5),
    )

    # Bus seating/standing capacity for occupancy percentage
    bus_capacity: int = int(os.getenv("BUS_CAPACITY", "54"))

    # Backend API synchronization
    backend_api_url: str = os.getenv("BACKEND_API_URL", "http://localhost:5000/api")
    bus_id: str = os.getenv("BUS_ID", "BUS-750-01")
    sync_interval_seconds: int = int(os.getenv("SYNC_INTERVAL_SECONDS", "5"))


config = CrowdAnalysisConfig()

