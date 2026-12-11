"""
Python port of PassengerTransitHelpers.CalculateDynamicEta, the formula the backend
uses at runtime (backend/SmartBus.Application/Features/PassengerTransit/).
Keep the two in step. Python's round() and C#'s Math.Round both round half to even.
"""
from typing import Optional


def calculate_dynamic_eta(
    bus_stop_sequence: int,
    target_stop_sequence: int,
    total_stops: int,
    route_duration_min: int,
    current_speed_kmh: Optional[float] = None,
    distance_remaining_km: Optional[float] = None,
) -> Optional[int]:
    """ETA in whole minutes, or None if the bus has already passed the target stop."""
    if bus_stop_sequence > target_stop_sequence:
        return None
    if bus_stop_sequence == target_stop_sequence:
        return 0

    stops_remaining = target_stop_sequence - bus_stop_sequence
    safe_total_stops = max(1, total_stops)
    progress_ratio = stops_remaining / safe_total_stops
    estimated = round(progress_ratio * max(route_duration_min, safe_total_stops * 3))

    if (current_speed_kmh is not None and current_speed_kmh > 10
            and distance_remaining_km is not None and distance_remaining_km > 0):
        speed_minutes = round(distance_remaining_km / current_speed_kmh * 60.0)
        live_estimate = speed_minutes + stops_remaining  # ~1 min dwell per stop
        estimated = round(live_estimate * 0.6 + estimated * 0.4)

    return max(1, estimated)
