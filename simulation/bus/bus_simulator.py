"""
Bus Lifecycle and Fleet Telemetry Simulator.
"""
import time
import random


class BusFleetSimulator:
    """Simulates multi-bus fleet operations, passenger dynamics, and stop boarding."""

    def __init__(self, bus_id: str = "BUS-750-01", capacity: int = 54):
        self.bus_id = bus_id
        self.capacity = capacity
        self.passengers = 0

    def simulate_stop(self, stop_name: str):
        boarded = random.randint(2, 10)
        alighted = random.randint(0, min(self.passengers, 8))
        self.passengers = max(0, min(self.capacity, self.passengers + boarded - alighted))

        occupancy_rate = (self.passengers / self.capacity) * 100.0
        print(f"[{self.bus_id}] Arrived at {stop_name}: +{boarded} in, -{alighted} out | Total: {self.passengers}/{self.capacity} ({occupancy_rate:.1f}%)")


if __name__ == "__main__":
    sim = BusFleetSimulator()
    stops = ["Colombo Fort", "Maradana", "Borella", "Rajagiriya", "Battaramulla", "Malabe", "Athurugiriya"]
    for s in stops:
        sim.simulate_stop(s)
        time.sleep(1.0)

