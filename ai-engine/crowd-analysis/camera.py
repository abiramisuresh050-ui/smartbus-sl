"""
Video stream capture handler supporting IP Webcam streams, RTSP feeds,
local webcams, pre-recorded video files, and synthetic test generators for SmartBus SL.
Includes zero-lag threaded buffer draining for network streams.
"""
import time
import threading
import logging
from typing import Generator, Optional, Tuple, Any

logger = logging.getLogger(__name__)


class SyntheticFrame:
    """Simulated video frame for testing without hardware camera or OpenCV."""

    def __init__(self, width: int = 640, height: int = 480, frame_idx: int = 0):
        self.shape = (height, width, 3)
        self.width = width
        self.height = height
        self.frame_idx = frame_idx
        self.mock_detections = []


class CameraStream:
    """
    Manages video stream capture from local webcams, IP Webcam URLs,
    recorded video files, or synthetic frame generators.
    Uses non-blocking threaded frame extraction for IP Webcam to eliminate buffer lag.
    """

    def __init__(self, source: str = "0", target_fps: int = 30):
        self.raw_source = str(source).strip()
        self.is_synthetic_mode = self.raw_source.lower() in ("mock", "synthetic", "test")
        self.target_fps = target_fps

        # If source is a digit string, convert to integer (e.g. "0" -> 0 for default webcam)
        self.source = int(self.raw_source) if self.raw_source.isdigit() else self.raw_source
        self.is_network_stream = isinstance(self.source, str) and (
            self.source.startswith("http://")
            or self.source.startswith("https://")
            or self.source.startswith("rtsp://")
        )

        self.cap: Optional[Any] = None
        self._is_running = False
        self.frame_width = 640
        self.frame_height = 480
        self._cv2_available = False

        # Threaded buffer draining for IP Webcam / RTSP
        self._latest_frame: Optional[Any] = None
        self._frame_lock = threading.Lock()
        self._worker_thread: Optional[threading.Thread] = None

        self._check_cv2()

    def _check_cv2(self) -> None:
        try:
            import cv2  # type: ignore
            self._cv2_available = True
        except ImportError:
            self._cv2_available = False
            logger.info("OpenCV (cv2) not installed. Using synthetic stream generator.")
            self.is_synthetic_mode = True

    def start(self) -> bool:
        """Initialize the video capture device or remote stream."""
        if self.is_synthetic_mode:
            logger.info(f"Initialized Synthetic/Mock Video Stream (FPS: {self.target_fps})")
            self._is_running = True
            return True

        try:
            import cv2  # type: ignore
            logger.info(f"Opening video capture stream from: {self.source}")
            self.cap = cv2.VideoCapture(self.source)

            # For network streams, minimize OpenCV internal buffer queue to prevent lag
            if self.is_network_stream:
                try:
                    self.cap.set(cv2.CAP_PROP_BUFFERSIZE, 1)
                except Exception:
                    pass

            if not self.cap.isOpened():
                logger.warning(f"Could not open source '{self.source}'. Falling back to synthetic stream.")
                self.is_synthetic_mode = True
                self._is_running = True
                return True

            self.frame_width = int(self.cap.get(cv2.CAP_PROP_FRAME_WIDTH) or 640)
            self.frame_height = int(self.cap.get(cv2.CAP_PROP_FRAME_HEIGHT) or 480)
            self._is_running = True

            # If network stream, start dedicated thread to continuously drain OpenCV buffer
            if self.is_network_stream:
                self._worker_thread = threading.Thread(
                    target=self._network_drain_worker,
                    daemon=True,
                    name="IPWebcamFrameDrainer"
                )
                self._worker_thread.start()
                logger.info("Zero-latency threaded frame grabber started for IP Webcam.")

            return True
        except Exception as e:
            logger.warning(f"Failed to open video source '{self.source}': {e}. Falling back to synthetic stream.")
            self.is_synthetic_mode = True
            self._is_running = True
            return True

    def _network_drain_worker(self) -> None:
        """Continuously pulls latest frame from network stream to prevent queue buildup."""
        import cv2  # type: ignore
        while self._is_running and self.cap is not None and self.cap.isOpened():
            ret, frame = self.cap.read()
            if not ret or frame is None:
                time.sleep(0.05)
                continue
            with self._frame_lock:
                self._latest_frame = frame
            time.sleep(0.005)

    def frames(self) -> Generator[Any, None, None]:
        """Yield frames sequentially with rate pacing and auto-reconnect logic."""
        if not self._is_running:
            if not self.start():
                return

        frame_duration = 1.0 / max(1, self.target_fps)
        frame_idx = 0

        if self.is_synthetic_mode:
            while self._is_running:
                start_t = time.time()
                frame_idx += 1
                synthetic_frame = SyntheticFrame(self.frame_width, self.frame_height, frame_idx)

                # Simulate a passenger moving across the doorway threshold every 120 frames
                cycle = frame_idx % 120
                if cycle < 50:
                    y_center = 100 + (cycle * 5.6)
                    x_center = 320
                    synthetic_frame.mock_detections = [{
                        "bbox": [x_center - 40, y_center - 80, x_center + 40, y_center + 80],
                        "conf": 0.88,
                        "class_id": 0,
                        "label": "person"
                    }]
                elif 60 <= cycle < 110:
                    sub_cycle = cycle - 60
                    y_center = 380 - (sub_cycle * 5.6)
                    x_center = 340
                    synthetic_frame.mock_detections = [{
                        "bbox": [x_center - 40, y_center - 80, x_center + 40, y_center + 80],
                        "conf": 0.91,
                        "class_id": 0,
                        "label": "person"
                    }]
                else:
                    synthetic_frame.mock_detections = []

                yield synthetic_frame

                elapsed = time.time() - start_t
                sleep_t = frame_duration - elapsed
                if sleep_t > 0:
                    time.sleep(sleep_t)
            return

        # Real Network Stream (reads from zero-lag threaded buffer)
        if self.is_network_stream:
            while self._is_running:
                start_t = time.time()
                frame = None
                with self._frame_lock:
                    if self._latest_frame is not None:
                        frame = self._latest_frame.copy()

                if frame is not None:
                    yield frame
                else:
                    time.sleep(0.01)

                elapsed = time.time() - start_t
                sleep_t = frame_duration - elapsed
                if sleep_t > 0:
                    time.sleep(sleep_t)
            return

        # Local Webcam or Video File Loop
        import cv2  # type: ignore
        while self._is_running and self.cap is not None and self.cap.isOpened():
            start_t = time.time()
            ret, frame = self.cap.read()

            if not ret or frame is None:
                logger.warning("Frame read failed or video ended. Attempting reconnect or loop...")
                time.sleep(1.0)
                if isinstance(self.source, str):
                    self.cap.set(cv2.CAP_PROP_POS_FRAMES, 0)
                    continue
                else:
                    self.cap.release()
                    self.cap = cv2.VideoCapture(self.source)
                    continue

            yield frame

            elapsed = time.time() - start_t
            sleep_t = frame_duration - elapsed
            if sleep_t > 0:
                time.sleep(sleep_t)

    def stop(self) -> None:
        """Release video capture resources."""
        self._is_running = False
        if self.cap is not None:
            try:
                self.cap.release()
            except Exception:
                pass
            self.cap = None
        logger.info("Video stream stopped.")
