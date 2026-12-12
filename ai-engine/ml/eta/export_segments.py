"""
Builds one row per stop-to-stop segment traversal from the simulator's GPS pings.

Usage (from ai-engine/):
    export SMARTBUS_DB_CONNECTION="DRIVER={ODBC Driver 18 for SQL Server};SERVER=localhost,1433;DATABASE=SmartBusDb;UID=sa;PWD=<password>;TrustServerCertificate=yes"
    python -m ml.eta.export_segments

A segment runs from the arrival at one stop to the arrival at the neighbouring stop,
so its duration includes the dwell at the first stop.
"""
import math
import os
import sys
from datetime import timedelta
from itertools import groupby
from pathlib import Path

import pandas as pd

from ml.eta.preprocessing import is_peak_hour

OUTPUT_PATH = Path(__file__).resolve().parents[3] / "data" / "processed" / "eta_segments.csv"

# The simulator places an arriving bus exactly on the stop; its smallest move is just over 2 m.
AT_STOP_METRES = 2.0
# Simulator ticks are 1-30 s apart. A longer silence means it was stopped part-way.
MAX_GAP_SECONDS = 35.0
# Sri Lanka time; the database stores UTC.
LOCAL_OFFSET = timedelta(hours=5, minutes=30)


def distance_km(lat1: float, lon1: float, lat2: float, lon2: float) -> float:
    """Haversine distance, same as PassengerTransitHelpers.CalculateDistanceKm."""
    d_lat = math.radians(lat2 - lat1)
    d_lon = math.radians(lon2 - lon1)
    a = (math.sin(d_lat / 2) ** 2
         + math.cos(math.radians(lat1)) * math.cos(math.radians(lat2)) * math.sin(d_lon / 2) ** 2)
    return 6371.0 * 2 * math.atan2(math.sqrt(a), math.sqrt(1 - a))


def stop_arrivals(pings, stops):
    """
    Yields (previous_arrival, arrival) pairs, each arrival being (stop_index, time, speed).
    pings: (time, lat, lon, speed) for one bus in time order. stops: in sequence order.
    """
    previous = None       # last arrival still usable as a segment start
    at_index = None       # stop the bus is currently standing at
    last_time = None
    for time, lat, lon, speed in pings:
        if last_time is not None and (time - last_time).total_seconds() > MAX_GAP_SECONDS:
            previous, at_index = None, None
        last_time = time

        index = next((i for i, s in enumerate(stops)
                      if distance_km(lat, lon, s["lat"], s["lon"]) * 1000 <= AT_STOP_METRES), None)
        if index is not None and index != at_index:
            arrival = (index, time, speed)
            if previous is not None and abs(index - previous[0]) == 1:
                yield previous, arrival
            previous = arrival
        at_index = index


def mean_occupancy(logs, start, end):
    """Mean occupancy rate during the segment, else the last reading before it."""
    inside = [rate for time, rate in logs if start <= time < end]
    if inside:
        return sum(inside) / len(inside)
    return next((rate for time, rate in reversed(logs) if time < start), None)


def read_database(connection_string):
    import pyodbc

    connection = pyodbc.connect(connection_string, readonly=True)
    try:
        cursor = connection.cursor()

        routes = {r.RouteId: r.EstimatedDurationMin for r in cursor.execute(
            "SELECT RouteId, EstimatedDurationMin FROM Routes")}

        stops = {}
        for s in cursor.execute("SELECT RouteId, StopId, SequenceOrder, Latitude, Longitude "
                                "FROM Stops ORDER BY RouteId, SequenceOrder"):
            stops.setdefault(s.RouteId, []).append(
                {"id": s.StopId, "lat": float(s.Latitude), "lon": float(s.Longitude)})

        bus_routes = {b.BusId: b.CurrentRouteId for b in cursor.execute(
            "SELECT BusId, CurrentRouteId FROM Buses WHERE CurrentRouteId IS NOT NULL")}

        occupancy = {}
        for o in cursor.execute("SELECT BusId, RecordedAtUtc, OccupancyRate "
                                "FROM OccupancyLogs ORDER BY BusId, RecordedAtUtc"):
            occupancy.setdefault(o.BusId, []).append((o.RecordedAtUtc, float(o.OccupancyRate)))

        pings = cursor.execute(
            "SELECT BusId, RecordedAtUtc, Latitude, Longitude, SpeedKmh FROM GpsLocations "
            "WHERE Source = 'Simulator' ORDER BY BusId, RecordedAtUtc, LocationId").fetchall()
    finally:
        connection.close()
    return routes, stops, bus_routes, occupancy, pings


def build_segments(routes, stops, bus_routes, occupancy, pings) -> pd.DataFrame:
    rows = []
    for bus_id, bus_pings in groupby(pings, key=lambda p: p[0]):
        route_id = bus_routes.get(bus_id)
        route_stops = stops.get(route_id, [])
        track = ((p[1], float(p[2]), float(p[3]), float(p[4])) for p in bus_pings)
        for (a, start, speed), (b, end, _) in stop_arrivals(track, route_stops):
            origin, target = route_stops[a], route_stops[b]
            local = start + LOCAL_OFFSET
            rate = mean_occupancy(occupancy.get(bus_id, []), start, end)
            rows.append({
                "start_utc": start.isoformat(),
                "bus_id": bus_id,
                "route_id": route_id,
                "from_stop_id": origin["id"],
                "to_stop_id": target["id"],
                "distance_km": round(distance_km(origin["lat"], origin["lon"],
                                                 target["lat"], target["lon"]), 4),
                "hour": local.hour,
                "day_of_week": local.weekday(),  # Monday = 0
                "is_peak": is_peak_hour(local.hour),
                "occupancy_rate": None if rate is None else round(rate, 2),
                "scenario": "unknown",  # the simulator does not store it
                "duration_min": round((end - start).total_seconds() / 60.0, 4),
                # Inputs of the backend formula, used only to score the baseline
                "speed_kmh_at_start": speed,
                "total_stops": len(route_stops),
                "route_duration_min": routes[route_id],
            })
    return pd.DataFrame(rows).sort_values("start_utc") if rows else pd.DataFrame(rows)


def main():
    connection_string = os.getenv("SMARTBUS_DB_CONNECTION")
    if not connection_string:
        sys.exit("Set SMARTBUS_DB_CONNECTION to an ODBC connection string (see ai-engine/README.md).")

    df = build_segments(*read_database(connection_string))
    if df.empty:
        sys.exit("No segments found. Check that the route has stops and that the fleet simulator has run.")

    OUTPUT_PATH.parent.mkdir(parents=True, exist_ok=True)
    df.to_csv(OUTPUT_PATH, index=False)
    print(f"Wrote {len(df)} segments to {OUTPUT_PATH}")


if __name__ == "__main__":
    main()
