# SmartBus SL - Backend Service (ASP.NET Core Web API)

The central RESTful API, business logic, and telemetry processing engine powering the SmartBus SL platform. Built with **.NET 10 (ASP.NET Core)** following **Clean Architecture** principles and modern Minimal API patterns.

---

## 🏛️ Architecture & Project Structure

```text
backend/
├── SmartBus.API/            # Minimal API endpoints, middlewares, Swagger UI, hosted services
│   ├── Endpoints/           # 22 Modular endpoint definitions (Admin, Driver, Passenger, Telemetry)
│   ├── Services/            # FleetSimulationHostedService (background simulation runner)
│   ├── Program.cs           # Web application bootstrap, CORS, JWT authentication, DI pipeline
│   └── appsettings.json     # Connection strings, JWT settings, seed credentials
│
├── SmartBus.Application/    # Enterprise transit domain logic & use cases
│   ├── Features/            # DTOs, helpers, and request models per functional domain
│   ├── Common/              # Service interfaces (IApplicationDbContext, IJwtTokenGenerator)
│   └── Simulation/          # Fleet simulation state management engine
│
├── SmartBus.Domain/         # Core domain models (zero external dependencies)
│   └── Entities/            # 14 Relational entities (Bus, Route, Stop, Schedule, Ticket, etc.)
│
├── SmartBus.Infrastructure/ # Data access, database persistence & security
│   ├── Data/                # SmartBusDbContext, EF Core migrations, DatabaseSeeder, RouteGeoJsonSeeder
│   └── Authentication/      # JwtTokenGenerator (HMAC-SHA256), password policies
│
├── SmartBus.Tests/          # Automated test harness (313 unit & integration tests)
│   └── *.cs                 # 22 Test suites executed via xUnit and InMemory EF Core
│
└── SmartBus.sln             # Solution file
```

---

## ⚙️ Prerequisites & Environment Setup

1. **.NET 10 SDK**: Install the [.NET 10 SDK](https://dotnet.microsoft.com/download) (v10.0.114 or newer).
2. **Microsoft SQL Server**: SQL Server 2022 Express or Developer installed on your computer (see the [Setup Guide](../SETUP.md#24-sql-server-database)).
3. **EF Core CLI Tools** (optional for migrations):
   ```bash
   dotnet tool install --global dotnet-ef
   ```

### Configuration (`appsettings.json`)

> Using your own SQL Server password or port? Put **your password** in the connection string (it must match the `sa` password you set). Leave the committed files unchanged and set the environment variable `ConnectionStrings__DefaultConnection` before `dotnet run` (PowerShell: `$env:ConnectionStrings__DefaultConnection = "..."`). Environment variables override both appsettings files. See the [Setup Guide](../SETUP.md#42-tell-the-api-where-the-database-is).

Configure your database connection string and JWT token signing key in `SmartBus.API/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=SmartBusDb;User Id=sa;Password=StrongPass123!;TrustServerCertificate=True;"
  },
  "AdminSeed": {
    "Username": "admin",
    "Email": "admin@smartbus.lk",
    "Password": "Admin@1234!",
    "FullName": "System Administrator"
  },
  "Jwt": {
    "SecretKey": "SmartBusSLSuperSecretKey2026SecureTokenSigningKey!",
    "Issuer": "SmartBusAPI",
    "Audience": "SmartBusClient",
    "ExpiryMinutes": 60
  }
}
```

---

## 🗄️ Database Initialization & Migrations

The database schema can be applied using either Entity Framework Core migrations or the native T-SQL script:

### Option A: Using EF Core Migrations (Recommended)
```bash
cd backend
dotnet ef database update --project SmartBus.Infrastructure --startup-project SmartBus.API
```

### Option B: Using Direct T-SQL Script
```bash
sqlcmd -S localhost,1433 -U sa -P "StrongPass123!" -i ../database/scripts/init_db.sql
```

> **Note on Initial Seeding**: Upon server startup, `DatabaseSeeder.SeedAdminAsync` automatically verifies that the initial administrator account exists in the database. If absent, it is provisioned with BCrypt password hashing.

---

## 🚀 Building & Running the API

### Build Solution
```bash
cd backend
dotnet build SmartBus.sln
```

### Run Web API Server
```bash
dotnet run --project SmartBus.API
```

- **API Base URL**: `http://localhost:5000`
- **Interactive Swagger Documentation**: `http://localhost:5000/swagger`
- **System Health Check**: `http://localhost:5000/api/admin/status`

### Arrival time (ETA) sources
Passenger endpoints (journey results, bus live detail, station arrivals) return an `etaSource` next to each ETA: `model` or `timetable`.
- `model`: route `ROUTE-654` (Kandy → Digana) only. `EtaTableModel` reads the lookup tables in `SmartBus.API/EtaModels/*.json` (exported from the trained model by `ai-engine/ml/eta/export_table.py`) and sums the remaining segments. It is used only when the database stops for that route match the table's stops, in order.
- `timetable`: every other route, and the fallback whenever the table is missing, invalid or does not match. It is the original formula, `PassengerTransitHelpers.CalculateDynamicEta`.
- Set `EtaModel:Enabled` to `false` (or the environment variable `EtaModel__Enabled`) to use the formula everywhere. `EtaModel:Folder` changes the table folder. No Python is needed at run time.

### Seed Extra Routes (optional)
Loads routes, stops and demo buses from a GeoJSON file (Jaffna 750, 769 and 782 by default), then exits without starting the server. Safe to run again; it creates missing tables itself and needs no Python.
```bash
cd SmartBus.API
dotnet run -- seed-routes                    # Jaffna file
dotnet run -- seed-routes --update           # also correct distance and duration of existing routes
dotnet run -- seed-routes --file my.geojson  # another region
dotnet run -- seed-routes --dry-run          # preview only, no database needed
```
Details: [`database/README.md`](../database/README.md).

---

## 🧪 Automated Testing (xUnit)

The backend features an automated test suite with **313 integration and unit tests** verifying minimal API endpoints, transactional database mutations, cascading deletes, JWT token security, and simulation algorithms. Tests run against an isolated **In-Memory EF Core database** requiring no external network dependencies.

### Run All Backend Tests
```bash
cd backend
dotnet test SmartBus.sln
```

### Test Suite Execution Output
```text
Starting test execution, please wait...
A total of 1 test files matched the specified pattern.
Passed!  - Failed: 0, Passed: 313, Skipped: 0, Total: 313, Duration: 14 s - SmartBus.Tests.dll (net10.0)
```

### Key Tested Areas
- **Authentication & Security**: Admin, Driver, and Passenger JWT issuance, password hashing verification via BCrypt.
- **Corridor & Fleet CRUD**: Route creation, waypoint stop sequencing, bus registration, capacity constraints.
- **Timetables & Roster**: Schedule creation with auto-arrival calculations, driver shift attendance.
- **Digital Ticketing & Wallet**: Balance credits/debits, single-use contactless QR validation, HMAC anti-tamper verification.
  - Ticket QR (`SMARTBUS:TKT:...`) and commuter-pass QR (`SMARTBUS:PASS:<passengerId>:<signature>`) carry an HMAC-SHA256 signature made with `Ticketing:HmacSecret`. The driver scan endpoint (`POST /api/driver/validator/scan`) recomputes it and answers `INVALID_QR` when it does not match (altered fare, other passenger's id, forged code).
  - A pass is only an id plus a signature, so an unsigned pass code (including the old `SL-PASS-xxxx` format) is always refused. The signed pass QR is created by the server and returned as `commuterPassQr` in `GET /api/passenger/wallet`.
  - A plain ticket number (`TKT-...`, typed or scanned from a barcode) is still accepted. It is looked up in the database, so it must exist, belong to the route and be unused.
  - Ticket signatures are 8 hex characters and pass signatures 16. These are short on purpose to keep the QR small, which is enough for a pilot, not for production.
  - To try a valid scan by hand: in the passenger app open a ticket or the commuter pass, press **Copy Payload**, then paste it into the driver validator.
- **IoT Telemetry & Edge Clamping**: Vehicle location pings, crowd level categorization (`Low`, `Moderate`, `Crowded`), and negative delta clamping.

---

## 🔒 Security & Authorization Policies

The backend enforces Role-Based Access Control (RBAC) across three distinct JWT bearer policy schemes:

| Policy Name | Target Role | Protected Endpoint Groups |
| :--- | :--- | :--- |
| `RequireAdminRole` | `Admin` | `/api/admin/*` (Buses, Routes, Schedules, Tracking, Analytics, Simulation, Roster, Incidents) |
| `RequireDriverRole` | `Driver` | `/api/driver/*` (Active Trips, Attendance Check-In, QR Ticket Validator, SOS Emergency) |
| `RequirePassengerRole` | `Passenger` | `/api/passenger/*` (Ticket Purchases, QR Codes, Wallet Top-Ups, Favorites, Profile) |
| *Public / Shared* | Anonymous / Client | `/api/passenger/transit/*` (Stop Search, Arrivals) |
| *Edge Device Key* | `X-API-KEY` header = `EdgeDevices:ApiKey` (env `EDGE_API_KEY`) | `POST /api/buses/{id}/occupancy`, `/location`, `/reset-occupancy` (reset also accepts an Admin/Driver JWT) |
| *Any Signed-In User* | Admin, Driver or Passenger | `GET /api/buses/{id}/occupancy` |

Secrets are read from configuration only: `Jwt:SecretKey`, `Ticketing:HmacSecret` (QR ticket signing) and `EdgeDevices:ApiKey`. Development values live in `appsettings.Development.json`; the API refuses to start if `Jwt:SecretKey` or `Ticketing:HmacSecret` is missing.
