"""
Main executable entry point for SmartBus SL Edge Vision Engine.
Runs real-time camera stream ingestion (including Android IP Webcam integration),
YOLOv8 person detection, ByteTrack trajectory tracking, doorway line-crossing counting,
GPS hardware sensor extraction from /sensors.json, and asynchronous telemetry dispatching.
"""
import argparse
import sys
import os
import time
import threading
import logging
from typing import Optional, Dict, Any

# Ensure parent path is in sys.path so sibling packages import cleanly
current_dir = os.path.dirname(os.path.abspath(__file__))
parent_dir = os.path.dirname(current_dir)
if parent_dir not in sys.path:
    sys.path.insert(0, parent_dir)

from crowd_analysis.config import CrowdAnalysisConfig
from crowd_analysis.camera import CameraStream
from crowd_analysis.detector import PersonDetector
from crowd_analysis.tracker import ByteTrackWrapper
from crowd_analysis.counter import LineCrossingCounter
from crowd_analysis.ip_webcam import IPWebcamClient
from api_client.backend_client import BackendApiClient

logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s [%(levelname)s] %(name)s: %(message)s"
)
logger = logging.getLogger("SmartBus.EdgeVision")


class EdgeVisionEngine:
    """Orchestrates video capture, inference, tracking, counting, GPS sensor polling, and backend syncing."""

    def __init__(self, config: CrowdAnalysisConfig):
        self.config = config

        # Initialize IP Webcam client if configured
        self.ip_client: Optional[IPWebcamClient] = None
        if config.ip_webcam_url:
            self.ip_client = IPWebcamClient(config.ip_webcam_url)
            self.config.video_source = self.ip_client.get_video_url()
        elif isinstance(config.video_source, str) and (
            config.video_source.startswith("http://") or config.video_source.startswith("https://")
        ):
            self.ip_client = IPWebcamClient(config.video_source)

        self.camera = CameraStream(self.config.video_source, target_fps=config.target_fps)
        self.detector = PersonDetector(config.model_path, config.confidence_threshold)
        self.tracker = ByteTrackWrapper(track_thresh=config.confidence_threshold)
        self.counter = LineCrossingCounter(
            line_y=config.line_y,
            total_capacity=config.bus_capacity,
            max_capacity=config.max_capacity,
            min_displacement_px=config.min_displacement_px,
            hysteresis_percent=config.hysteresis_percent,
            orientation=config.line_orientation,
            in_direction=config.in_direction,
        )
        self.api_client = BackendApiClient(config.backend_api_url, config.api_key)

        self._is_running = False
        self._sync_thread: Optional[threading.Thread] = None
        self._sensor_thread: Optional[threading.Thread] = None
        self._last_telemetry: Dict[str, Any] = {
            "in_count": 0,
            "out_count": 0,
            "current_occupancy": 0,
            "occupancy_rate": 0.0,
            "crowd_level": "Low"
        }
        self._last_sensors: Dict[str, Any] = {
            "has_gps": False,
            "latitude": 0.0,
            "longitude": 0.0,
            "speed_kmh": 0.0,
            "battery_level": 100
        }
        self._sync_status = "Standby"
        self._gps_sync_status = "No GPS"
        self._cv2 = None
        self._init_cv2()

    def _init_cv2(self) -> None:
        try:
            import cv2  # type: ignore
            self._cv2 = cv2
        except ImportError:
            self._cv2 = None

    def start_sync_workers(self) -> None:
        """Starts background worker threads for crowd telemetry and phone GPS sensor ingestion."""
        # 1. Crowd Occupancy Sync Worker
        def occupancy_sync_loop():
            while self._is_running:
                time.sleep(self.config.sync_interval_seconds)
                if not self._is_running:
                    break
                try:
                    payload = dict(self._last_telemetry)
                    success = self.api_client.send_occupancy_update(self.config.bus_id, payload)
                    self._sync_status = "Synced (200 OK)" if success else "Sync Failed"
                except Exception as e:
                    self._sync_status = f"Sync Error ({e})"

        self._sync_thread = threading.Thread(target=occupancy_sync_loop, daemon=True, name="OccupancySyncWorker")
        self._sync_thread.start()
        logger.info(f"Occupancy sync worker started (Interval: {self.config.sync_interval_seconds}s)")

        # 2. IP Webcam GPS Sensors Worker
        if self.ip_client and self.config.poll_gps_sensors:
            def sensor_poll_loop():
                while self._is_running:
                    time.sleep(self.config.sensor_poll_interval_seconds)
                    if not self._is_running or not self.ip_client:
                        break
                    try:
                        sensors = self.ip_client.fetch_sensors()
                        self._last_sensors = sensors
                        if sensors.get("has_gps"):
                            lat = sensors["latitude"]
                            lng = sensors["longitude"]
                            speed = sensors.get("speed_kmh", 0.0)
                            success = self.api_client.send_gps_telemetry(self.config.bus_id, lat, lng, speed)
                            if success:
                                self._gps_sync_status = f"GPS Lock ({lat:.4f}, {lng:.4f})"
                            else:
                                self._gps_sync_status = "GPS Sync Failed"
                        else:
                            self._gps_sync_status = "Waiting for Satellite Lock"
                    except Exception as e:
                        self._gps_sync_status = f"Sensor Error ({e})"

            self._sensor_thread = threading.Thread(target=sensor_poll_loop, daemon=True, name="GpsSensorWorker")
            self._sensor_thread.start()
            logger.info("IP Webcam hardware GPS sensor polling worker started.")

    def run(self, max_frames: Optional[int] = None) -> None:
        """Main execution loop."""
        self._is_running = True
        logger.info(f"Starting Edge Vision Engine for Bus: {self.config.bus_id} on source: {self.config.video_source}")

        if not self.camera.start():
            logger.error("Failed to start camera capture stream. Aborting.")
            return

        self.start_sync_workers()

        frame_count = 0
        fps_start_time = time.time()
        fps = 0.0

        try:
            for frame in self.camera.frames():
                if not self._is_running:
                    break

                frame_count += 1

                # 1. Detection
                detections = self.detector.detect(frame)

                # 2. Tracking
                frame_h = getattr(frame, "shape", (480, 640, 3))[0]
                frame_w = getattr(frame, "shape", (480, 640, 3))[1]
                tracks = self.tracker.update(detections, frame_shape=(frame_h, frame_w))

                # 3. Line-Crossing & Occupancy
                telemetry = self.counter.update(tracks, frame_h, frame_w)
                self._last_telemetry = telemetry

                # Calculate instantaneous FPS
                if frame_count % 10 == 0:
                    fps = 10.0 / max(0.001, (time.time() - fps_start_time))
                    fps_start_time = time.time()

                # 4. Rendering / Display
                if self.config.display_gui and self._cv2 is not None and not self.camera.is_synthetic_mode:
                    key = self._render_gui(frame, tracks, telemetry, fps, frame_w, frame_h)
                    if key == ord('q') or key == 27:  # 'q' or Esc to exit
                        logger.info("Exit key pressed. Stopping engine...")
                        break
                    elif key == ord('r'):  # 'r' to reset
                        self.counter.reset()
                        self.tracker.reset()
                        logger.info("Occupancy counter reset to zero.")
                    elif key == ord('t') and self.ip_client:
                        # 't' toggles phone torch
                        self.ip_client.enable_torch()
                    elif key == ord('+') or key == ord('='):
                        self.config.line_y = min(0.9, self.config.line_y + 0.05)
                        self.counter.line_y = self.config.line_y
                    elif key == ord('-'):
                        self.config.line_y = max(0.1, self.config.line_y - 0.05)
                        self.counter.line_y = self.config.line_y
                else:
                    # Headless or Synthetic console telemetry output
                    if frame_count % 15 == 0:
                        crowd = telemetry["crowd_level"]
                        pax = telemetry["current_occupancy"]
                        cap = telemetry["capacity"]
                        rate = telemetry["occupancy_rate"]
                        in_c = telemetry["in_count"]
                        out_c = telemetry["out_count"]
                        battery = self._last_sensors.get("battery_level", 100)
                        logger.info(
                            f"[{self.config.bus_id}] Occupancy: {pax}/{cap} ({rate}%) | "
                            f"Crowd: {crowd.upper()} | IN: {in_c}, OUT: {out_c} | "
                            f"FPS: {fps:.1f} | Sync: {self._sync_status} | "
                            f"Phone: {battery}% | {self._gps_sync_status}"
                        )

                if max_frames and frame_count >= max_frames:
                    logger.info(f"Reached requested max frames ({max_frames}). Stopping engine.")
                    break

        except KeyboardInterrupt:
            logger.info("Interrupt received. Shutting down Edge Vision Engine...")
        finally:
            self.stop()

    def _render_gui(self, frame: Any, tracks: list, telemetry: dict, fps: float, w: int, h: int) -> int:
        """Render HUD telemetry, line overlays, and bounding boxes onto frame."""
        cv2 = self._cv2
        is_vertical = self.config.line_orientation == "vertical"

        if is_vertical:
            line_x_px = int(self.config.line_y * w)
            cv2.line(frame, (line_x_px, 0), (line_x_px, h), (0, 255, 255), 2)
            label = "DOORWAY (IN > / OUT <)" if self.counter.in_direction == "left_to_right" else "DOORWAY (IN < / OUT >)"
            cv2.putText(
                frame, label, (max(10, line_x_px - 140), 90),
                cv2.FONT_HERSHEY_SIMPLEX, 0.45, (0, 255, 255), 1, cv2.LINE_AA
            )
        else:
            line_y_px = int(self.config.line_y * h)
            # Draw virtual door line
            cv2.line(frame, (0, line_y_px), (w, line_y_px), (0, 255, 255), 2)
            is_forward_in = self.counter.in_direction in ("top_to_bottom", "left_to_right")
            label = "DOORWAY THRESHOLD (IN v / OUT ^)" if is_forward_in else "DOORWAY THRESHOLD (IN ^ / OUT v)"
            cv2.putText(
                frame, label, (15, line_y_px - 8),
                cv2.FONT_HERSHEY_SIMPLEX, 0.5, (0, 255, 255), 1, cv2.LINE_AA
            )

        # Draw tracked bounding boxes and trajectory trails
        for trk in tracks:
            bbox = trk["bbox"]
            tid = trk["track_id"]
            cx, cy = int(trk["centroid"][0]), int(trk["centroid"][1])

            x1, y1, x2, y2 = [int(v) for v in bbox]
            if is_vertical:
                color = (0, 255, 0) if cx < line_x_px else (255, 120, 0)
            else:
                color = (0, 255, 0) if cy < line_y_px else (255, 120, 0)
            cv2.rectangle(frame, (x1, y1), (x2, y2), color, 2)
            cv2.circle(frame, (cx, cy), 4, (0, 0, 255), -1)

            # Draw trajectory path
            history = trk.get("history", [])
            for i in range(1, len(history)):
                pt1 = (int(history[i - 1][0]), int(history[i - 1][1]))
                pt2 = (int(history[i][0]), int(history[i][1]))
                cv2.line(frame, pt1, pt2, (200, 200, 0), 1)

            cv2.putText(
                frame, f"#{tid}", (x1, max(15, y1 - 6)),
                cv2.FONT_HERSHEY_SIMPLEX, 0.5, color, 1, cv2.LINE_AA
            )

        # Draw HUD status overlay bar
        overlay = frame.copy()
        cv2.rectangle(overlay, (0, 0), (w, 65), (15, 23, 42), -1)
        cv2.addWeighted(overlay, 0.85, frame, 0.15, 0, frame)

        crowd_color = (0, 220, 0) if telemetry["crowd_level"] == "Low" else (
            (0, 200, 255) if telemetry["crowd_level"] == "Moderate" else (0, 0, 255)
        )

        battery = self._last_sensors.get("battery_level", 100)
        hud_text_1 = f"SmartBus SL | {self.config.bus_id} | PAX: {telemetry['current_occupancy']}/{telemetry['capacity']} ({telemetry['occupancy_rate']}%) | Phone: {battery}%"
        hud_text_2 = f"CROWD: {telemetry['crowd_level'].upper()} | IN: {telemetry['in_count']} | OUT: {telemetry['out_count']} | {fps:.1f} FPS | {self._gps_sync_status}"

        cv2.putText(frame, hud_text_1, (15, 25), cv2.FONT_HERSHEY_SIMPLEX, 0.60, (255, 255, 255), 2, cv2.LINE_AA)
        cv2.putText(frame, hud_text_2, (15, 52), cv2.FONT_HERSHEY_SIMPLEX, 0.50, crowd_color, 2, cv2.LINE_AA)

        # Recent crossing alert flash
        if telemetry.get("recent_event"):
            event_text = f"EVENT: PASSENGER {telemetry['recent_event']} (ID: #{telemetry['recent_event_track_id']})"
            cv2.putText(frame, event_text, (w - 320, 45), cv2.FONT_HERSHEY_SIMPLEX, 0.55, (0, 255, 255), 2, cv2.LINE_AA)

        cv2.imshow("SmartBus SL - Edge Crowd Analysis", frame)
        return cv2.waitKey(1) & 0xFF

    def stop(self) -> None:
        """Clean resource release."""
        self._is_running = False
        self.camera.stop()
        if self._cv2 is not None:
            try:
                self._cv2.destroyAllWindows()
            except Exception:
                pass
        logger.info("Edge Vision Engine stopped.")


def main():
    parser = argparse.ArgumentParser(description="SmartBus SL - Real-time Edge Vision Crowd Analysis Engine")
    parser.add_argument("--source", type=str, default="mock", help="Video source: '0' for webcam, HTTP stream URL, video path, or 'mock'")
    parser.add_argument("--ip-webcam", type=str, default=None, help="Android IP Webcam base URL (e.g. http://192.168.1.50:8080)")
    parser.add_argument("--bus-id", type=str, default="BUS-750-01", help="Transit Bus Identifier (e.g. BUS-750-01)")
    parser.add_argument("--capacity", type=int, default=54, help="Bus seating capacity")
    parser.add_argument("--max-capacity", type=int, default=69, help="Total capacity including standees")
    parser.add_argument("--line-y", type=float, default=0.5, help="Doorway crossing threshold ratio (0.1 to 0.9)")
    parser.add_argument("--orientation", type=str, default="horizontal", choices=["horizontal", "vertical"], help="Threshold line orientation ('horizontal' or 'vertical')")
    parser.add_argument("--in-direction", type=str, default=None, choices=["top_to_bottom", "bottom_to_top", "left_to_right", "right_to_left"], help="Crossing direction that counts as boarding (IN)")
    parser.add_argument("--conf", type=float, default=0.45, help="YOLO confidence detection threshold")
    parser.add_argument("--headless", action="store_true", help="Run in headless console mode without GUI window")
    parser.add_argument("--api-url", type=str, default="http://localhost:5000/api", help="Backend API base URL")
    parser.add_argument("--sync-interval", type=int, default=5, help="Telemetry sync interval in seconds")
    parser.add_argument("--max-frames", type=int, default=None, help="Stop execution after N frames (for benchmarks/testing)")

    args = parser.parse_args()

    cfg = CrowdAnalysisConfig(
        video_source=args.source,
        ip_webcam_url=args.ip_webcam,
        bus_id=args.bus_id,
        bus_capacity=args.capacity,
        max_capacity=args.max_capacity,
        line_y=args.line_y,
        line_orientation=args.orientation,
        in_direction=args.in_direction,
        confidence_threshold=args.conf,
        display_gui=not args.headless,
        backend_api_url=args.api_url,
        sync_interval_seconds=args.sync_interval
    )

    engine = EdgeVisionEngine(cfg)
    engine.run(max_frames=args.max_frames)


if __name__ == "__main__":
    main()
