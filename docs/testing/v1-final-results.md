# V1 Final Regression Results

- Date: 2026-12-11
- Branch: feature/v1-completion
- Compared against: [baseline-results.md](baseline-results.md) (before v1 completion work)
- Result: **all suites passed, no failures**

## Test suites

| Suite | Command | Total | Passed | Failed | Duration (suite) | Wall time | Baseline |
|---|---|---|---|---|---|---|---|
| Backend (xUnit) | `dotnet test backend/SmartBus.sln` | 270 | 270 | 0 | 13 s | 25 s (incl. restore and build) | 251 / 251 / 0, about 14 s |
| Edge AI (unittest) | `venv/bin/python -m unittest discover -s tests` (from `ai-engine/`) | 18 | 18 | 0 | 1.42 s | 1.9 s | 18 / 18 / 0 (no duration recorded) |
| Crowd-analysis accuracy | `venv/bin/python crowd-analysis/evaluate_accuracy.py` (from `ai-engine/`) | 6 scenarios | 6 | 0 | not timed (about 0.06 s) | 0.06 s | Not in baseline |
| Frontend build | `npm run build` (from `frontend/`) | — | Success | — | 6.08 s (Vite) | 8.2 s (incl. PWA step) | Success, 1708 modules |

Command exit codes: all four commands returned 0.

## Backend detail

- Total went from 251 to 270 tests (19 more). All 270 passed, 0 skipped.
- Build warnings: 6 × NU1902 and 6 × NU1903 for `System.Security.Cryptography.Pkcs` 9.0.4 (one set per project that references it). The baseline recorded 12 of each. The counting method may differ, so treat this as the same advisory, not a fixed one. The package still needs updating (see [Known issues](#known-issues)).
- CS8602 (possible null dereference): the baseline recorded 26 in `SmartBus.Tests/BusOccupancyTelemetryTests.cs`. None appeared in this run. The build may have been incremental and skipped recompiling those files. I did not verify this.

## Edge AI detail

- `unittest` ran 18 tests, all `ok`. Same count as the baseline.
- Still running in synthetic detector mode: `ultralytics` is not installed, so no real YOLO inference is tested. This matches the baseline note.

## Crowd-analysis accuracy (`evaluate_accuracy.py`)

| Scenario | GT In | Pred In | GT Out | Pred Out | Accuracy |
|---|---|---|---|---|---|
| Single Passenger Entry (IN) | 1 | 1 | 0 | 0 | 100.0% |
| Single Passenger Exit (OUT) | 0 | 0 | 1 | 1 | 100.0% |
| Simultaneous Entry & Exit | 1 | 1 | 1 | 1 | 100.0% |
| Sequential Group Boarding (3 Pax) | 3 | 3 | 0 | 0 | 100.0% |
| Doorway Loitering (No Crossing) | 0 | 0 | 0 | 0 | 100.0% |
| Approaching & Turnback (Retreat) | 0 | 0 | 0 | 0 | 100.0% |

- Overall accuracy: 100.0%
- Mean absolute error: 0.00 passengers
- Macro precision: 1.0, macro recall: 1.0

This is a scripted scenario set, not a field measurement. It checks the line-crossing logic only.

## Frontend build detail

- Vite 6.4.5, build succeeded, PWA precache of 7 entries (1310.12 KiB).
- Main JS chunk: 1,263.98 kB (330.32 kB gzipped). The baseline recorded 905.58 kB (219.49 kB gzipped). **The bundle grew by about 358 kB (about 40%).** Vite still warns that the chunk exceeds 500 kB. This is not a build failure, but the increase should be checked before the report.
- CSS: 76.68 kB (16.60 kB gzipped).

## Failures

None. No suite failed, so no failure output is recorded.

## Known issues

These were present at baseline and are still open. They do not block v1 as tested.

1. `System.Security.Cryptography.Pkcs` 9.0.4 has moderate and high advisories (NU1902, NU1903). Update the package.
2. `npm audit` reported 2 vulnerabilities at baseline (1 moderate, 1 high). Not re-checked in this run.
3. The edge AI tests do not exercise real YOLO inference (`ultralytics` not installed).
4. The main frontend chunk is over 500 kB, and it is now larger than at baseline.

## Raw logs

Kept outside the repository (session scratch folder):

- `/tmp/claude-1000/s/439832917753/scratchpad/dotnet.log`
- `/tmp/claude-1000/s/439832917753/scratchpad/pytest_unit.log`
- `/tmp/claude-1000/s/439832917753/scratchpad/evaluate.log`
- `/tmp/claude-1000/s/439832917753/scratchpad/npm_build.log`
