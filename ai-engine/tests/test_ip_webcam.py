"""
Unit tests for IP Webcam Client and Hardware Sensor Ingestion in SmartBus SL.
Verifies URL normalization, sensor telemetry extraction (GPS coordinates, speed, battery),
and graceful fallback handling.
"""
import unittest
import sys
import os

current_dir = os.path.dirname(os.path.abspath(__file__))
ai_engine_dir = os.path.dirname(current_dir)
if ai_engine_dir not in sys.path:
    sys.path.insert(0, ai_engine_dir)

from crowd_analysis.ip_webcam import IPWebcamClient


class TestIPWebcamClient(unittest.TestCase):
    def test_url_normalization(self):
        c1 = IPWebcamClient("192.168.1.50")
        self.assertEqual(c1.base_url, "http://192.168.1.50:8080")
        self.assertEqual(c1.get_video_url(), "http://192.168.1.50:8080/video")
        self.assertEqual(c1.get_sensors_url(), "http://192.168.1.50:8080/sensors.json")

        c2 = IPWebcamClient("http://10.0.0.5:9000/")
        self.assertEqual(c2.base_url, "http://10.0.0.5:9000")
        self.assertEqual(c2.get_video_url(), "http://10.0.0.5:9000/video")

    def test_parse_sensors_payload_with_valid_gps(self):
        client = IPWebcamClient("192.168.1.50:8080")
        mock_raw = {
            "gps": {
                "data": [
                    [1730540000, [9.6615, 80.0255, 12.0, 10.0, 4.0]]
                ]
            },
            "battery_level": 82,
            "light": {
                "data": [
                    [1730540000, [180.5]]
                ]
            }
        }

        parsed = client.parse_sensors_payload(mock_raw)
        self.assertTrue(parsed["has_gps"])
        self.assertEqual(parsed["latitude"], 9.6615)
        self.assertEqual(parsed["longitude"], 80.0255)
        # 10.0 m/s * 3.6 = 36.0 km/h
        self.assertEqual(parsed["speed_kmh"], 36.0)
        self.assertEqual(parsed["accuracy_m"], 4.0)
        self.assertEqual(parsed["altitude_m"], 12.0)
        self.assertEqual(parsed["battery_level"], 82)
        self.assertEqual(parsed["ambient_light_lux"], 180.5)

    def test_parse_sensors_payload_without_gps_lock(self):
        client = IPWebcamClient("192.168.1.50:8080")
        mock_raw = {
            "gps": {
                "data": []
            },
            "battery": {
                "data": [
                    [1730540000, [65]]
                ]
            }
        }

        parsed = client.parse_sensors_payload(mock_raw)
        self.assertFalse(parsed["has_gps"])
        self.assertEqual(parsed["latitude"], 0.0)
        self.assertEqual(parsed["longitude"], 0.0)
        self.assertEqual(parsed["speed_kmh"], 0.0)
        self.assertEqual(parsed["battery_level"], 65)

    def test_parse_empty_or_malformed_payload(self):
        client = IPWebcamClient("192.168.1.50:8080")
        parsed = client.parse_sensors_payload({})
        self.assertFalse(parsed["has_gps"])
        self.assertEqual(parsed["battery_level"], 100)

        parsed_none = client.parse_sensors_payload(None)
        self.assertFalse(parsed_none["has_gps"])

    def test_test_connection_unreachable_fails_gracefully(self):
        # 127.0.0.1 on a high unused port with fast timeout
        client = IPWebcamClient("http://127.0.0.1:59999", timeout_sec=0.5)
        diag = client.test_connection()
        self.assertFalse(diag["connected"])
        self.assertIsNotNone(diag["error"])


if __name__ == "__main__":
    unittest.main()

