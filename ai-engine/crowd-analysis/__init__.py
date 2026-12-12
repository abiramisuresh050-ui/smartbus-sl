"""
Crowd Analysis Package for SmartBus SL.
Provides edge computer vision person detection, ByteTrack tracking,
door threshold line-crossing crowd occupancy estimation,
and Android IP Webcam hardware sensor integration.
"""
from crowd_analysis.config import CrowdAnalysisConfig, config
from crowd_analysis.detector import PersonDetector
from crowd_analysis.tracker import ByteTrackWrapper, TrackItem, compute_iou
from crowd_analysis.counter import LineCrossingCounter
from crowd_analysis.camera import CameraStream, SyntheticFrame
from crowd_analysis.ip_webcam import IPWebcamClient

__all__ = [
    "CrowdAnalysisConfig",
    "config",
    "PersonDetector",
    "ByteTrackWrapper",
    "TrackItem",
    "compute_iou",
    "LineCrossingCounter",
    "CameraStream",
    "SyntheticFrame",
    "IPWebcamClient",
]
