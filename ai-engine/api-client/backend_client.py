"""
HTTP Client for communicating crowd telemetry and GPS coordinates to the ASP.NET Core API.
"""
import logging
from datetime import datetime, timezone
from typing import Dict, Any, Optional
import requests

logger = logging.getLogger(__name__)


class BackendApiClient:
    """Dispatches occupancy updates and vehicle telemetry to SmartBus backend endpoints."""

    def __init__(self, base_url: str = "http://localhost:5000/api", api_key: Optional[str] = None):
        self.base_url = base_url.rstrip("/")
        self.session = requests.Session()
        if api_key:
            self.session.headers.update({"X-API-KEY": api_key})
        self.session.headers.update({"Content-Type": "application/json"})

    def send_occupancy_update(self, bus_id: str, occupancy_data: Dict[str, Any]) -> bool:
        """
        POST occupancy payload to /api/buses/{busId}/occupancy
        """
        url = f"{self.base_url}/buses/{bus_id}/occupancy"
        payload = {
            "busId": bus_id,
            "inCount": occupancy_data.get("in_count", 0),
            "outCount": occupancy_data.get("out_count", 0),
            "currentOccupancy": occupancy_data.get("current_occupancy", 0),
            "occupancyRate": occupancy_data.get("occupancy_rate", 0.0),
            "crowdLevel": occupancy_data.get("crowd_level", "Low"),
            "timestampUtc": datetime.now(timezone.utc).isoformat()
        }
        try:
            response = self.session.post(url, json=payload, timeout=3.0)
            if response.status_code in (200, 201, 204):
                return True
            logger.warning(f"Backend rejected occupancy update ({response.status_code}): {response.text}")
            return False
        except requests.RequestException as e:
            logger.error(f"Failed to transmit occupancy telemetry: {e}")
            return False

    def send_gps_telemetry(self, bus_id: str, latitude: float, longitude: float, speed_kmh: float) -> bool:
        """
        POST GPS telemetry payload to /api/buses/{busId}/location
        """
        url = f"{self.base_url}/buses/{bus_id}/location"
        payload = {
            "busId": bus_id,
            "latitude": latitude,
            "longitude": longitude,
            "speedKmh": speed_kmh
        }
        try:
            response = self.session.post(url, json=payload, timeout=3.0)
            return response.status_code in (200, 201, 204)
        except requests.RequestException as e:
            logger.error(f"Failed to transmit GPS telemetry: {e}")
            return False

