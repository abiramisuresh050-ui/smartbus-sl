"""
Adds demo activity through the running API: trips, roster, incidents, wallet, tickets and
passenger counts. Run it after the backend has seeded the database, from the repository root:

    python3 database/seed/seed_demo_activity.py

For Route 654 trips, run seed_route_654.py first. Safe to run again: parts that already
have data are skipped. Uses the seeded demo accounts and only the Python standard library.
"""
import json
import os
import sys
import urllib.error
import urllib.request
from datetime import date

API = os.getenv("SMARTBUS_API", "http://localhost:5000/api")


def call(path, token=None, body=None, method=None):
    """Returns the JSON response, or None (after printing why) if the API refuses."""
    headers = {"Content-Type": "application/json"}
    if token:
        headers["Authorization"] = f"Bearer {token}"
    request = urllib.request.Request(
        API + path, headers=headers, method=method or ("POST" if body is not None else "GET"),
        data=json.dumps(body).encode() if body is not None else None)
    try:
        with urllib.request.urlopen(request, timeout=30) as response:
            return json.loads(response.read() or "{}")
    except urllib.error.HTTPError as error:
        print(f"  {error.code} {path}: {error.read().decode()[:160]}")
        return None
    except urllib.error.URLError as error:
        sys.exit(f"Cannot reach {API} ({error.reason}). Start the backend first.")


def login(path, body):
    response = call(path, body=body)
    if not response:
        sys.exit(f"Login failed: {path}")
    return response


def main():
    admin = login("/admin/auth/login", {"usernameOrEmail": "admin", "password": "Admin@1234!"})["token"]
    drivers = [login("/driver/auth/login", {"identifier": n, "password": "Driver@123"})
               for n in ("DRV-750-01", "DRV-750-02")]
    passenger = login("/passenger/auth/login",
                      {"identifier": "abiramisuresh050@gmail.com", "password": "Passenger@123"})["token"]
    kamal, nimal = drivers[0]["driver"]["id"], drivers[1]["driver"]["id"]
    routes = {route["routeId"] for route in call("/admin/routes", admin)}

    # Roster for the coming week (existing shifts are left alone)
    call("/admin/roster/bulk-generate", admin,
         {"startDate": date.today().isoformat(), "daysCount": 7, "overwriteExisting": False})
    for driver in drivers:
        shift = call("/driver/attendance/today", driver["token"])
        if shift and not shift.get("clockInAtUtc"):
            call("/driver/attendance/clock-in", driver["token"], {})
    print("Roster ready")

    # Timetable, with one running trip per driver so buses show on the passenger map
    if call("/admin/schedules", admin):
        print("Trips already exist, skipped")
    else:
        second = ("ROUTE-654", "BUS-654-01") if "ROUTE-654" in routes else ("ROUTE-750", "BUS-750-02")
        trips = [("ROUTE-750", "BUS-750-01", kamal, "06:30", "Outbound"),
                 (*second, nimal, "07:15", "Outbound"),
                 ("ROUTE-750", "BUS-750-01", kamal, "12:00", "Inbound"),
                 ("ROUTE-750", "BUS-750-02", nimal, "16:45", "Inbound"),
                 ("ROUTE-750", "BUS-750-01", kamal, "18:00", "Outbound")]
        created = [call("/admin/schedules", admin,
                        {"routeId": route, "busId": bus, "driverId": driver,
                         "departureTime": time, "direction": direction})
                   for route, bus, driver, time, direction in trips]
        for trip, driver, boarded in zip(created[:2], drivers, (31, 18)):
            if trip and call(f"/driver/trips/{trip['id']}/start", driver["token"], {}) is not None:
                call(f"/driver/trips/{trip['id']}/passenger-count", driver["token"],
                     {"inCount": boarded, "outCount": 0})
        print("Trips added")

    # One active public incident and one resolved incident
    if call("/admin/incidents", admin):
        print("Incidents already exist, skipped")
    else:
        call("/admin/incidents", admin, {
            "title": "Road work near Rajagiriya", "description": "Lane closure causing slow traffic.",
            "incidentType": "RoadWork", "severity": "Medium", "affectedRouteId": "ROUTE-750",
            "latitude": 6.9082, "longitude": 79.8943, "expectedDelayMinutes": 10,
            "isPublicBroadcast": True, "broadcastHeadline": "Route 750: expect 10 min delays near Rajagiriya"})
        closed = call("/admin/incidents", admin, {
            "title": "Flat tyre on BUS-750-02", "description": "Tyre replaced at Borella.",
            "incidentType": "Breakdown", "severity": "Low", "affectedRouteId": "ROUTE-750",
            "affectedBusId": "BUS-750-02"})
        if closed:
            call(f"/admin/incidents/{closed['incidentId']}", admin,
                 {"status": "Resolved", "resolutionNotes": "Spare wheel fitted."}, method="PUT")
        print("Incidents added")

    # Wallet top-up and three tickets, one of them scanned by the first driver
    wallet = call("/passenger/wallet", passenger)
    if wallet is None or wallet["recentTransactions"]:
        print("Wallet already used, skipped")
    else:
        call("/passenger/wallet/topup", passenger, {"amount": 2000})
        tickets = [call("/passenger/tickets/purchase", passenger,
                        {"routeId": "ROUTE-750", "originStopId": "STOP-750-01", "destinationStopId": stop})
                   for stop in ("STOP-750-05", "STOP-750-07", "STOP-750-06")]
        if tickets[0]:
            call("/driver/validator/scan", drivers[0]["token"],
                 {"qrPayload": tickets[0]["qrPayload"], "busId": "BUS-750-01", "stopId": "STOP-750-01"})
        print("Wallet and tickets added")


if __name__ == "__main__":
    main()
