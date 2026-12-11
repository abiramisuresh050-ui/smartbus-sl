# Baseline Results (before v1 completion work)

- Date: 2026-12-11
- Branch: feature/v1-completion (created from dev, no commits made)

## Test suites

| Suite | Command | Total | Passed | Failed | Notes |
|---|---|---|---|---|---|
| Backend (xUnit) | `dotnet test backend/SmartBus.sln` | 251 | 251 | 0 | About 14 s |
| Edge AI (unittest) | `venv/bin/python -m unittest discover -s tests` | 18 | 18 | 0 | Run from `ai-engine/` |
| Frontend build | `npm run build` | — | Success | — | Vite 6.4.5, 1708 modules |

## Warnings worth noting

- **.NET compiler:** 26 × CS8602 (possible null dereference), all in `SmartBus.Tests/BusOccupancyTelemetryTests.cs`.
- **.NET packages:** 12 × NU1902 and 12 × NU1903 for `System.Security.Cryptography.Pkcs` 9.0.4 (moderate and high severity advisories). Fix by updating the package; relevant to the security chapter.
- **npm packages:** `npm audit` reports 2 vulnerabilities (1 moderate, 1 high). Not fixed in this baseline.
- **Frontend bundle:** main JS chunk is 905.58 kB (219.49 kB gzipped). Vite warns it exceeds 500 kB. Not a functional error.
- **Edge AI:** `ultralytics` is not installed, so the detector runs in synthetic mode. The 18 tests do not exercise real YOLO inference.
