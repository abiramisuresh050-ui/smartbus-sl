"""
Adds Route 654 (Kandy to Digana), its 16 stops, two demo buses and a demo driver for each. Safe to run again.

The stop coordinates come from the Kandy dataset, whose licence is not open, so they are
read from your own download instead of being committed here:
https://www.kaggle.com/datasets/shiveswarranr/bus-travel-time-data
Extract it into data/raw/kandy/, start the backend once so the tables exist, then run
from the repository root:

    export SMARTBUS_DB_CONNECTION="DRIVER={ODBC Driver 18 for SQL Server};SERVER=localhost,1433;DATABASE=SmartBusDb;UID=sa;PWD=<password>;TrustServerCertificate=yes"
    ai-engine/venv/bin/python database/seed/seed_route_654.py
"""
import csv
import os
import sys
from pathlib import Path

import pyodbc

STOPS_CSV = Path(__file__).resolve().parents[2] / "data" / "raw" / "kandy" / "bus_stops_and_terminals_654.csv"

ROUTE_ID = "ROUTE-654"
# Outbound direction: start terminal, 14 stops, end terminal
STOP_IDS = ["BT01"] + [str(n) for n in range(101, 115)] + ["BT02"]
# Road length of the 15 segments, and the median trip time, both from the dataset
DISTANCE_KM = 16.64
DURATION_MIN = 53
# Registration numbers are made up for the demo
BUSES = [("BUS-654-01", "DEMO-6541"), ("BUS-654-02", "DEMO-6542")]
# BCrypt hash of the documented demo driver password, "Driver@123"
DEMO_DRIVER_PASSWORD_HASH = "$2a$11$7Y.N.hd9N3COlgS1YnTIpeiuiLrKeHmMQ3hxvb1K38xpsgMWmr7wC"


def read_stops() -> list:
    """(name, latitude, longitude) in travel order."""
    if not STOPS_CSV.exists():
        sys.exit(f"Missing {STOPS_CSV}. Download the Kandy dataset and extract it there.")
    with STOPS_CSV.open(encoding="utf-8-sig", newline="") as file:
        rows = {row["stop_id"]: row for row in csv.DictReader(file)}
    return [(rows[i]["address"].strip(), round(float(rows[i]["latitude"]), 6),
             round(float(rows[i]["longitude"]), 6)) for i in STOP_IDS]


def main():
    connection_string = os.getenv("SMARTBUS_DB_CONNECTION")
    if not connection_string:
        sys.exit("Set SMARTBUS_DB_CONNECTION (see the top of this file).")
    stops = read_stops()

    # One transaction: the block commits on success and rolls back on any error
    with pyodbc.connect(connection_string) as connection:
        cursor = connection.cursor()

        def exists(table, column, value):
            return cursor.execute(f"SELECT 1 FROM {table} WHERE {column} = ?", value).fetchone()

        if not exists("Routes", "RouteId", ROUTE_ID):
            cursor.execute(
                "INSERT INTO Routes (RouteId, RouteNumber, Origin, Destination, TotalDistanceKm, "
                "EstimatedDurationMin, CreatedAtUtc) VALUES (?, '654', 'Kandy', 'Digana', ?, ?, SYSUTCDATETIME())",
                ROUTE_ID, DISTANCE_KM, DURATION_MIN)
            print(f"Added {ROUTE_ID}")

        if not exists("Stops", "RouteId", ROUTE_ID):
            for order, (name, latitude, longitude) in enumerate(stops, start=1):
                cursor.execute(
                    "INSERT INTO Stops (StopId, Name, Latitude, Longitude, SequenceOrder, RouteId) "
                    "VALUES (?, ?, ?, ?, ?, ?)",
                    f"STOP-654-{order:02d}", name, latitude, longitude, order, ROUTE_ID)
            print(f"Added {len(stops)} stops")

        for bus_id, registration in BUSES:
            if not exists("Buses", "BusId", bus_id):
                cursor.execute(
                    "INSERT INTO Buses (BusId, RegistrationNumber, Capacity, IsActive, CurrentRouteId, "
                    "CreatedAtUtc) VALUES (?, ?, 54, 1, ?, SYSUTCDATETIME())",
                    bus_id, registration, ROUTE_ID)
                print(f"Added {bus_id}")

            # Only for a bus with no driver, so an admin's own assignments are never changed
            suffix = bus_id.removeprefix("BUS-")  # 654-01
            number = f"DRV-{suffix}"
            if not exists("Drivers", "DriverNumber", number) and not exists("Drivers", "AssignedBusId", bus_id):
                cursor.execute(
                    "INSERT INTO Drivers (DriverNumber, FullName, NicNumber, LicenseNumber, ContactNumber, Email, "
                    "PasswordHash, MustChangePassword, IsActive, AssignedBusId, CreatedAtUtc) "
                    "VALUES (?, ?, ?, ?, '0000000000', ?, ?, 0, 1, ?, SYSUTCDATETIME())",
                    number, f"Demo Driver {registration.removeprefix('DEMO-')}", f"DEMO-{suffix}", f"DEMO-DL-{suffix}",
                    f"driver.{suffix}@example.com", DEMO_DRIVER_PASSWORD_HASH, bus_id)
                print(f"Added driver {number} for {bus_id}")

    print("Done.")


if __name__ == "__main__":
    main()
