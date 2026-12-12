# Final Test Results

- Date: 2026-12-12, 16:59 to 17:01 (UTC+05:30)
- Branch: dev
- Commit: `2f766e26c9b62a03834f71e5c1ec4b3375122789`
- Uncommitted changes: **none in source or test code**. Files under `docs/` (wireframes, screenshots, report drafts) had uncommitted changes, which do not affect these results.
- Machine: Intel Core i3-1115G4, Linux, CPU only
- Result: **all suites passed, no failures**

## Summary

| Group | Command | Total | Passed | Failed | Suite time | Wall time |
|---|---|---|---|---|---|---|
| Backend (xUnit) | `dotnet test backend/SmartBus.sln` | 310 | 310 | 0 | 13 s | 38.17 s (with build) |
| Edge AI (unittest) | `venv/bin/python -m unittest discover -s tests` (from `ai-engine/`) | 18 | 18 | 0 | 1.880 s | 2.37 s |
| Scripted counting scenarios | `venv/bin/python crowd-analysis/evaluate_accuracy.py` (from `ai-engine/`) | 6 | 6 | 0 | not reported | 0.06 s |
| Frontend build | `npm run build` (from `frontend/`) | n/a | Success | n/a | 6.52 s (Vite) | 8.75 s (with PWA step) |

All four commands returned exit code 0. The three test groups are different kinds of evidence and should not be added together.

## Backend tests per class

.NET SDK 10.0.115. 25 classes, 310 tests, 0 skipped. Each `[InlineData]` row counts as one test.

| Test class | Passed |
|---|---|
| AdminAnalyticsTests | 6 |
| AdminAuthTests | 3 |
| AdminPassengerManagementTests | 8 |
| AdminProfileTests | 7 |
| AdminSeedingTests | 3 |
| BusManagementTests | 19 |
| BusOccupancyTelemetryTests | 9 |
| CrowdLevelTests | 10 |
| DigitalTicketingTests | 26 |
| DriverAuthTests | 11 |
| DriverManagementTests | 15 |
| DriverProfileTests | 7 |
| DriverRosterTests | 9 |
| DriverTripManagementTests | 17 |
| EdgeApiKeyFilterTests | 15 |
| FleetSimulationTests | 11 |
| MultiModalAndReceiptTests | 5 |
| PassengerProfileTests | 7 |
| PassengerRegistrationTests | 19 |
| PassengerTransitTests | 20 |
| RouteEtaModelTests | 22 |
| RouteManagementTests | 22 |
| ScheduleManagementTests | 21 |
| TrackingManagementTests | 10 |
| TransitIncidentTests | 8 |
| **Total** | **310** |

Build warnings: 13 × CS8602 (possible null dereference), 6 × NU1902 and 6 × NU1903 (known advisories for `System.Security.Cryptography.Pkcs` 9.0.4).

These tests use the EF Core InMemory provider. They do not prove role policies, token expiry, foreign keys or unique indexes in SQL Server.

## Edge AI tests

Python 3.12.3, `ultralytics` 8.4.233, `torch` 2.15.0 (CPU). All 18 tests `ok`.

`ultralytics` is now installed and the detector loads the real YOLOv8n weights. However, the only detector test passes in a mock frame that carries its own detections, so **no unit test runs YOLO inference on an image**.

## Scripted counting scenarios

| Scenario | True in | Counted in | True out | Counted out | Accuracy |
|---|---|---|---|---|---|
| Single Passenger Entry | 1 | 1 | 0 | 0 | 100.0% |
| Single Passenger Exit | 0 | 0 | 1 | 1 | 100.0% |
| Simultaneous Entry and Exit | 1 | 1 | 1 | 1 | 100.0% |
| Sequential Group Boarding (3) | 3 | 3 | 0 | 0 | 100.0% |
| Doorway Loitering (no crossing) | 0 | 0 | 0 | 0 | 100.0% |
| Approaching and Turnback | 0 | 0 | 0 | 0 | 100.0% |

Overall accuracy 100.0%, mean absolute error 0.00 passengers, macro precision 1.0, macro recall 1.0.

This checks the tracking and line-crossing logic on scripted boxes. No camera image or detector is involved. The FPS values the script prints are counter logic only and are not a system frame rate, so they are not recorded here.

## Frontend build

Node.js 22.24.0, Vite 6.4.5, 1,766 modules.

| Output | Size | Gzipped |
|---|---|---|
| Main JavaScript bundle | 1,327.88 kB | 347.99 kB |
| CSS | 86.96 kB | 18.71 kB |
| PWA precache (7 entries) | 1,382.64 KiB | n/a |

Vite warns that the main bundle is larger than 500 kB. This does not fail the build.

## HTTP authorisation checks

Real requests to the running API (`http://localhost:5000`, Development profile) connected to the local SQL Server. Tokens came from the three real login endpoints, using the seeded demo accounts. All three logins returned 200.

| Request | No token | Admin token | Driver token | Passenger token |
|---|---|---|---|---|
| `GET /api/admin/drivers` | 401 | **200** | 403 | 403 |
| `GET /api/driver/trips/current` | 401 | 403 | **200** | 403 |
| `GET /api/passenger/wallet` | 401 | 403 | 403 | **200** |

| Request | No key | Wrong key | Right key |
|---|---|---|---|
| `POST /api/buses/BUS-750-01/occupancy` (`X-API-KEY`) | 401 | 401 | **200** |

Scope: one endpoint per role and one telemetry endpoint. The other endpoints, and expired tokens, were not checked over HTTP.

Side effect: the request with the right key added one row to `OccupancyLogs` in each of two runs that day (two rows in total). Each repeated the bus's latest occupancy (34) and timestamp. The logins updated the last-login times.

## Repeatability

The same checks were first run at 16:43 on the same day, before the crowd-level change was committed. Every test count and status code was the same. Only the timings differed (for example, the Vite build took 5.09 s and the backend suite 12 s).

## Retest after three corrections (2026-12-12, later the same day)

The results above were recorded at commit `2f766e2`. Manual testing then found three faults, corrected in the working tree (not committed when this was written):

1. After registration, the passenger was sent back to the sign-in page until a reload (`PassengerRegisterPage.jsx`).
2. Edge timestamps sent with `+00:00` were saved as local time instead of UTC (`BusTelemetryEndpoints.cs`).
3. The counting-line text always showed the default direction (`ai-engine/crowd-analysis/main.py`).

| Check | Result |
|---|---|
| Backend (xUnit), run three times | 312 of 312 passed; 11 to 14 s |
| `BusOccupancyTelemetryTests` | 11 (was 9); both new timestamp tests failed before the fix |
| Edge AI (unittest) | 18 of 18 passed |
| Frontend build | Success |
| E2E-01 and E2E-03 against a separate test database | Passed |

In the E2E-03 run, a crossing counted about 3 seconds before the program stopped at its frame limit was not sent to the server.
