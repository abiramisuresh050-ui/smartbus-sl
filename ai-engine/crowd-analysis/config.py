"""
Configuration settings for crowd analysis and video stream processing in SmartBus SL.
"""
import os
from dataclasses import dataclass
from typing import Tuple, Optional

# Absolute, so the weights are found whatever directory the engine is started from
DEFAULT_MODEL_PATH = os.path.join(
    os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "models", "yolov8n.pt"
)


@dataclass
class CrowdAnalysisConfig:
    # Camera / Stream source: "0" for webcam, RTSP url, IP webcam HTTP stream, or video file path
    video_source: str = os.getenv("VIDEO_SOURCE", "0")

    # Pre-trained YOLO model weight path
    model_path: str = os.getenv("YOLO_MODEL_PATH", DEFAULT_MODEL_PATH)

    # Detection confidence threshold (0.0 to 1.0)
    confidence_threshold: float = float(os.getenv("CONFIDENCE_THRESHOLD", "0.45"))

    # Person class index in standard COCO dataset (0 = Person)
    target_class_id: int = 0

    # Doorway virtual line crossing ratio (normalized vertical or horizontal position 0.0 - 1.0)
    line_y: float = float(os.getenv("LINE_Y", "0.5"))
    line_orientation: str = os.getenv("LINE_ORIENTATION", "horizontal").lower()  # "horizontal" or "vertical"
    in_direction: Optional[str] = os.getenv("IN_DIRECTION", None)  # "top_to_bottom", "bottom_to_top", "left_to_right", "right_to_left"

    # Minimum vertical displacement in pixels to register a valid crossing (stationary filter)
    min_displacement_px: float = float(os.getenv("MIN_DISPLACEMENT_PX", "15.0"))

    # Maximum frames a lost track is kept in memory before cleanup
    max_lost_frames: int = int(os.getenv("MAX_LOST_FRAMES", "30"))

    # Seating capacity of the transit vehicle
    bus_capacity: int = int(os.getenv("BUS_CAPACITY", "54"))

    # Maximum total capacity including licensed standees
    max_capacity: int = int(os.getenv("MAX_CAPACITY", "69"))

    # Hysteresis buffer percentage to avoid UI badge flickering around boundaries
    hysteresis_percent: float = float(os.getenv("HYSTERESIS_PERCENT", "3.0"))

    # Target transit vehicle identifier
    bus_id: str = os.getenv("BUS_ID", "BUS-750-01")

    # Android IP Webcam connection & sensor telemetry polling
    ip_webcam_url: Optional[str] = os.getenv("IP_WEBCAM_URL", None)
    poll_gps_sensors: bool = os.getenv("POLL_GPS_SENSORS", "true").lower() in ("1", "true", "yes")
    sensor_poll_interval_seconds: float = float(os.getenv("SENSOR_POLL_INTERVAL", "5.0"))

    # Backend API synchronization
    backend_api_url: str = os.getenv("BACKEND_API_URL", "http://localhost:5000/api")
    sync_interval_seconds: int = int(os.getenv("SYNC_INTERVAL_SECONDS", "5"))
    api_key: Optional[str] = os.getenv("API_KEY", None)

    # Display GUI window (can be disabled with --headless or env var)
    display_gui: bool = os.getenv("DISPLAY_GUI", "true").lower() in ("1", "true", "yes")

    # Target processing FPS (used for synthetic feed or video replay rate pacing)
    target_fps: int = int(os.getenv("TARGET_FPS", "30"))


config = CrowdAnalysisConfig()
