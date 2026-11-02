"""
IP Webcam Client & Hardware Sensor Ingestion Module for SmartBus SL.
Interfaces with the Android "IP Webcam" app running on the driver's smartphone.
Handles video stream normalization, asynchronous GPS/sensor polling,
battery monitoring, and remote flashlight (torch) control for doorway illumination.
"""
import urllib.parse
import logging
import argparse
import time
from typing import Dict, Any, Optional, Tuple

logger = logging.getLogger(__name__)


class IPWebcamClient:
    """
    Client interface for Android IP Webcam endpoints:
    - /video (MJPEG video stream)
    - /shot.jpg (Instant snapshot frame)
    - /sensors.json (Hardware telemetry: GPS coordinates, speed, battery, light)
    - /enabletorch & /disabletorch (Hardware LED flash for night boarding)
    """

    def __init__(self, base_url: str = "http://192.168.1.100:8080", timeout_sec: float = 3.0):
        self.base_url = self._normalize_url(base_url)
        self.timeout_sec = timeout_sec
        self._requests = None
        self._init_requests()

    def _init_requests(self) -> None:
        try:
            import requests  # type: ignore
            self._requests = requests
        except ImportError:
            self._requests = None

    def _normalize_url(self, raw_url: str) -> str:
        """Normalizes IP/host string into valid http://<ip>:<port> base URL."""
        url = raw_url.strip()
        if not url.startswith("http://") and not url.startswith("https://"):
            url = f"http://{url}"

        parsed = urllib.parse.urlparse(url)
        netloc = parsed.netloc or parsed.path
        if ":" not in netloc:
            netloc = f"{netloc}:8080"

        return f"http://{netloc}".rstrip("/")

    def get_video_url(self) -> str:
        """Returns the high-performance MJPEG live stream URL."""
        return f"{self.base_url}/video"

    def get_snapshot_url(self) -> str:
        """Returns single high-resolution JPEG snapshot URL."""
        return f"{self.base_url}/shot.jpg"

    def get_sensors_url(self) -> str:
        """Returns hardware sensor telemetry endpoint URL."""
        return f"{self.base_url}/sensors.json"

    def test_connection(self) -> Dict[str, Any]:
        """
        Tests connectivity to the mobile phone's IP Webcam instance.
        Returns connection latency and accessible endpoints.
        """
        start_t = time.time()
        result = {
            "connected": False,
            "base_url": self.base_url,
            "video_url": self.get_video_url(),
            "sensors_url": self.get_sensors_url(),
            "latency_ms": 0.0,
            "has_sensors": False,
            "battery_percent": None,
            "gps_available": False,
            "error": None
        }

        if self._requests is None:
            # Fallback using standard library urllib
            import urllib.request
            try:
                with urllib.request.urlopen(f"{self.base_url}/status.json", timeout=self.timeout_sec) as resp:
                    result["connected"] = resp.status == 200
                    result["latency_ms"] = round((time.time() - start_t) * 1000, 1)
                    return result
            except Exception as e:
                result["error"] = str(e)
                return result

        try:
            # Check basic status / ping
            resp = self._requests.get(f"{self.base_url}/status.json", timeout=self.timeout_sec)
            result["latency_ms"] = round((time.time() - start_t) * 1000, 1)
            result["connected"] = resp.status_code == 200

            # Check sensors
            sensors_resp = self._requests.get(self.get_sensors_url(), timeout=self.timeout_sec)
            if sensors_resp.status_code == 200:
                result["has_sensors"] = True
                sensor_data = self.parse_sensors_payload(sensors_resp.json())
                result["battery_percent"] = sensor_data.get("battery_level")
                result["gps_available"] = sensor_data.get("has_gps", False)

        except Exception as e:
            result["error"] = str(e)
            result["connected"] = False

        return result

    def fetch_sensors(self) -> Dict[str, Any]:
        """
        Queries /sensors.json and extracts normalized GPS and device metrics.

        Returns:
            {
                "has_gps": bool,
                "latitude": float,
                "longitude": float,
                "speed_kmh": float,
                "accuracy_m": float,
                "altitude_m": float,
                "battery_level": int,
                "is_charging": bool,
                "ambient_light_lux": Optional[float]
            }
        """
        if self._requests is None:
            import urllib.request
            import json
            try:
                with urllib.request.urlopen(self.get_sensors_url(), timeout=self.timeout_sec) as resp:
                    data = json.loads(resp.read().decode())
                    return self.parse_sensors_payload(data)
            except Exception as e:
                logger.warning(f"Failed to fetch sensors from IP Webcam: {e}")
                return self._empty_sensor_payload()

        try:
            resp = self._requests.get(self.get_sensors_url(), timeout=self.timeout_sec)
            if resp.status_code == 200:
                return self.parse_sensors_payload(resp.json())
            return self._empty_sensor_payload()
        except Exception as e:
            logger.warning(f"Could not reach IP Webcam sensor endpoint ({self.get_sensors_url()}): {e}")
            return self._empty_sensor_payload()

    def parse_sensors_payload(self, raw_json: Dict[str, Any]) -> Dict[str, Any]:
        """Parses IP Webcam raw sensors dictionary into clean transit telemetry."""
        payload = self._empty_sensor_payload()

        if not isinstance(raw_json, dict):
            return payload

        # 1. Parse GPS Sensor (IP Webcam formats gps as {"gps": {"data": [[timestamp, [lat, lng, alt, speed, ...]]]}})
        gps_section = raw_json.get("gps", {})
        gps_data = gps_section.get("data", [])

        if gps_data and len(gps_data) > 0:
            latest_gps_entry = gps_data[-1]
            # Format varies: entry is usually [timestamp, [lat, lon, alt, speed, accuracy, ...]]
            # or entry is a direct dict
            if isinstance(latest_gps_entry, list) and len(latest_gps_entry) > 1:
                vals = latest_gps_entry[1]
                if isinstance(vals, list) and len(vals) >= 2:
                    lat = float(vals[0])
                    lng = float(vals[1])
                    alt = float(vals[2]) if len(vals) > 2 else 0.0
                    speed_ms = float(vals[3]) if len(vals) > 3 else 0.0
                    accuracy = float(vals[4]) if len(vals) > 4 else 0.0

                    payload["has_gps"] = True
                    payload["latitude"] = round(lat, 6)
                    payload["longitude"] = round(lng, 6)
                    payload["altitude_m"] = round(alt, 1)
                    # Convert m/s to km/h
                    payload["speed_kmh"] = round(max(0.0, speed_ms * 3.6), 1)
                    payload["accuracy_m"] = round(accuracy, 1)
            elif isinstance(latest_gps_entry, dict):
                payload["has_gps"] = True
                payload["latitude"] = round(float(latest_gps_entry.get("latitude", 0.0)), 6)
                payload["longitude"] = round(float(latest_gps_entry.get("longitude", 0.0)), 6)
                speed_ms = float(latest_gps_entry.get("speed", 0.0))
                payload["speed_kmh"] = round(max(0.0, speed_ms * 3.6), 1)
                payload["accuracy_m"] = round(float(latest_gps_entry.get("accuracy", 0.0)), 1)

        # 2. Parse Battery Level
        battery_section = raw_json.get("battery_level", raw_json.get("battery", {}))
        if isinstance(battery_section, dict):
            b_data = battery_section.get("data", [])
            if b_data:
                payload["battery_level"] = int(b_data[-1][1][0]) if isinstance(b_data[-1], list) else int(b_data[-1])
        elif isinstance(battery_section, (int, float)):
            payload["battery_level"] = int(battery_section)

        # 3. Parse Ambient Light (for night-doorway illumination trigger)
        light_section = raw_json.get("light", {})
        if isinstance(light_section, dict):
            l_data = light_section.get("data", [])
            if l_data and isinstance(l_data[-1], list) and len(l_data[-1]) > 1:
                payload["ambient_light_lux"] = round(float(l_data[-1][1][0]), 1)

        return payload

    def _empty_sensor_payload(self) -> Dict[str, Any]:
        return {
            "has_gps": False,
            "latitude": 0.0,
            "longitude": 0.0,
            "speed_kmh": 0.0,
            "accuracy_m": 0.0,
            "altitude_m": 0.0,
            "battery_level": 100,
            "is_charging": False,
            "ambient_light_lux": None
        }

    def toggle_torch(self, enable: bool) -> bool:
        """Turns the smartphone LED flashlight on or off for dark doorway steps."""
        endpoint = "/enabletorch" if enable else "/disabletorch"
        url = f"{self.base_url}{endpoint}"
        try:
            if self._requests:
                resp = self._requests.get(url, timeout=2.0)
                return resp.status_code == 200
            else:
                import urllib.request
                with urllib.request.urlopen(url, timeout=2.0) as resp:
                    return resp.status == 200
        except Exception as e:
            logger.warning(f"Could not toggle smartphone torch ({url}): {e}")
            return False

    def enable_torch(self) -> bool:
        return self.toggle_torch(True)

    def disable_torch(self) -> bool:
        return self.toggle_torch(False)


def main():
    parser = argparse.ArgumentParser(description="SmartBus SL - Android IP Webcam Diagnostic & Sensor Test Utility")
    parser.add_argument("--url", type=str, default="http://192.168.1.100:8080", help="IP Webcam host or URL")
    parser.add_argument("--test", action="store_true", help="Run connection test and diagnostic report")
    parser.add_argument("--gps", action="store_true", help="Poll and stream live GPS coordinates from smartphone")
    parser.add_argument("--torch", type=str, choices=["on", "off"], help="Toggle phone LED torch flashlight")

    args = parser.parse_args()
    client = IPWebcamClient(args.url)

    if args.torch:
        success = client.toggle_torch(args.torch == "on")
        print(f"Torch {'ENABLED' if args.torch == 'on' else 'DISABLED'} on {args.url}: {'Success' if success else 'Failed'}")
        return

    if args.gps:
        print(f"Polling GPS hardware sensors from {client.get_sensors_url()} (Press Ctrl+C to exit)...")
        try:
            while True:
                sensors = client.fetch_sensors()
                if sensors["has_gps"]:
                    print(
                        f"GPS Lock: Lat={sensors['latitude']}, Lng={sensors['longitude']} | "
                        f"Speed={sensors['speed_kmh']} km/h | Acc={sensors['accuracy_m']}m | "
                        f"Battery={sensors['battery_level']}%"
                    )
                else:
                    print(f"Waiting for GPS lock on phone... Battery: {sensors['battery_level']}%")
                time.sleep(2.0)
        except KeyboardInterrupt:
            print("\nStopped GPS polling.")
        return

    # Default / --test Diagnostic Report
    print("=" * 75)
    print(" SmartBus SL - Android IP Webcam Connectivity Test")
    print("=" * 75)
    print(f"Target Device:  {client.base_url}")
    print(f"Video Stream:   {client.get_video_url()}")
    print(f"Sensors URL:    {client.get_sensors_url()}")
    print("-" * 75)

    diag = client.test_connection()
    if diag["connected"]:
        print(f"Status:         ONLINE (HTTP 200 OK)")
        print(f"Network Ping:   {diag['latency_ms']} ms")
        print(f"Sensors Active: {'YES' if diag['has_sensors'] else 'NO'}")
        print(f"Battery:        {diag['battery_percent']}%")
        print(f"GPS Available:  {'LOCKED' if diag['gps_available'] else 'NO SATELLITE LOCK'}")
        print("-" * 75)
        print("Ready for real-time crowd analysis and telemetry streaming.")
    else:
        print(f"Status:         OFFLINE / UNREACHABLE")
        print(f"Error:          {diag['error']}")
        print("-" * 75)
        print("Troubleshooting Tips:")
        print("1. Ensure your smartphone and laptop are connected to the SAME Wi-Fi or mobile hotspot.")
        print("2. Open the 'IP Webcam' app on Android, scroll to bottom and tap 'Start Server'.")
        print("3. Verify the IP address shown on your phone screen matches --url (e.g. http://192.168.x.x:8080).")
    print("=" * 75)


if __name__ == "__main__":
    main()

