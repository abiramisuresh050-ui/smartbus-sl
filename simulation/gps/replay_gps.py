"""
GPS Replay Simulator: Reads route waypoint CSV and periodically transmits coordinates.
"""
import time
import csv
import os
import requests

API_URL = os.getenv("API_URL", "http://localhost:5000/api/buses/BUS-750-01/location")
CSV_PATH = os.path.join(os.path.dirname(__file__), "route_750.csv")
INTERVAL_SEC = 3.0
# Edge device key expected by the backend (EdgeDevices:ApiKey / EDGE_API_KEY)
HEADERS = {"X-API-KEY": os.getenv("API_KEY", "")}


def replay():
    print(f"Starting GPS replay along Route 750 from {CSV_PATH}...")
    with open(CSV_PATH, mode="r", encoding="utf-8") as f:
        reader = csv.DictReader(f)
        waypoints = list(reader)

    step = 0
    while True:
        wp = waypoints[step % len(waypoints)]
        payload = {
            "busId": "BUS-750-01",
            "latitude": float(wp["latitude"]),
            "longitude": float(wp["longitude"]),
            "speedKmh": float(wp["speed_kmh"]),
            "stopName": wp["stop_name"] if wp["stop_name"] else None
        }

        try:
            res = requests.post(API_URL, json=payload, headers=HEADERS, timeout=2.0)
            status = res.status_code
        except Exception as e:
            status = f"Err ({e})"

        print(f"Step {step + 1}: Sent Lat={payload['latitude']}, Lon={payload['longitude']}, Speed={payload['speedKmh']} km/h -> Status: {status}")
        step += 1
        time.sleep(INTERVAL_SEC)


if __name__ == "__main__":
    replay()

