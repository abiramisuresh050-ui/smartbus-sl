"""
Generates synthetic passenger boarding / alighting stream events.
"""
import random
from typing import Dict, Any


def generate_occupancy_event(capacity: int = 54, prev_passengers: int = 15) -> Dict[str, Any]:
    in_delta = random.randint(1, 6)
    out_delta = random.randint(0, min(prev_passengers, 4))
    new_occupancy = max(0, min(capacity, prev_passengers + in_delta - out_delta))
    rate = round((new_occupancy / capacity) * 100.0, 2)

    level = "Low" if rate < 40.0 else ("Moderate" if rate < 80.0 else "Crowded")

    return {
        "inCountDelta": in_delta,
        "outCountDelta": out_delta,
        "currentOccupancy": new_occupancy,
        "occupancyRate": rate,
        "crowdLevel": level
    }


if __name__ == "__main__":
    current = 10
    for _ in range(5):
        event = generate_occupancy_event(54, current)
        current = event["currentOccupancy"]
        print(event)

