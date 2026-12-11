"""
Telemetry Dispatcher: Periodically emits generated crowd metrics to the backend API.
"""
import time
import os
import requests
from generate_occupancy import generate_occupancy_event

API_URL = os.getenv("API_URL", "http://localhost:5000/api/buses/BUS-750-01/occupancy")
INTERVAL_SEC = 5.0
# Edge device key expected by the backend (EdgeDevices:ApiKey / EDGE_API_KEY)
HEADERS = {"X-API-KEY": os.getenv("API_KEY", "")}


def run():
    print(f"Emitting occupancy telemetry stream to {API_URL}...")
    current_pax = 12
    while True:
        event = generate_occupancy_event(54, current_pax)
        current_pax = event["currentOccupancy"]

        payload = {
            "busId": "BUS-750-01",
            "inCount": event["inCountDelta"],
            "outCount": event["outCountDelta"],
            "currentOccupancy": event["currentOccupancy"],
            "occupancyRate": event["occupancyRate"],
            "crowdLevel": event["crowdLevel"]
        }

        try:
            res = requests.post(API_URL, json=payload, headers=HEADERS, timeout=2.0)
            status = res.status_code
        except Exception as e:
            status = f"Failed ({e})"

        print(f"Dispatched Telemetry: Pax={payload['currentOccupancy']} ({payload['occupancyRate']}%) | Status: {status}")
        time.sleep(INTERVAL_SEC)


if __name__ == "__main__":
    run()

