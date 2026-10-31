"""
Video stream capture handler supporting IP Webcam streams, RTSP feeds, and video files.
"""
import time
import logging
from typing import Generator, Optional
import cv2
import numpy as np

logger = logging.getLogger(__name__)


class CameraStream:
    """Manages OpenCV VideoCapture connection with automatic reconnect logic."""

    def __init__(self, source: str):
        # Convert numeric string to integer for local webcams
        self.source = int(source) if str(source).isdigit() else source
        self.cap: Optional[cv2.VideoCapture] = None
        self._is_running = False

    def start(self) -> bool:
        """Initialize the video capture device or remote stream."""
        logger.info(f"Opening video capture stream from: {self.source}")
        self.cap = cv2.VideoCapture(self.source)
        if not self.cap.isOpened():
            logger.error(f"Failed to open video source: {self.source}")
            return False
        self._is_running = True
        return True

    def frames(self) -> Generator[np.ndarray, None, None]:
        """Yield frames sequentially from the capture stream."""
        if self.cap is None or not self._is_running:
            if not self.start():
                return

        while self._is_running and self.cap.isOpened():
            ret, frame = self.cap.read()
            if not ret or frame is None:
                logger.warning("Frame read failed. Attempting reconnection...")
                time.sleep(1.0)
                self.cap.release()
                self.cap = cv2.VideoCapture(self.source)
                continue
            yield frame

    def stop(self) -> None:
        """Release video capture resources."""
        self._is_running = False
        if self.cap is not None:
            self.cap.release()
            self.cap = None
            logger.info("Camera stream closed.")

