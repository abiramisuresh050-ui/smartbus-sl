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
├── SmartBus.Tests/          # Automated test harness (251 unit & integration tests)
│   └── *.cs                 # 22 Test suites executed via xUnit and InMemory EF Core
│
└── SmartBus.sln             # Solution file
```

---

## ⚙️ Prerequisites & Environment Setup

1. **.NET 10 SDK**: Install the [.NET 10 SDK](https://dotnet.microsoft.com/download) (v10.0.114 or newer).
2. **Microsoft SQL Server**: Local SQL Server 2022 instance, SQL Server Express, or containerized SQL Server running on port `1433`.
3. **EF Core CLI Tools** (optional for migrations):
   ```bash
   dotnet tool install --global dotnet-ef
   ```

### Configuration (`appsettings.json`)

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

The backend features an automated test suite with **251 integration and unit tests** verifying minimal API endpoints, transactional database mutations, cascading deletes, JWT token security, and simulation algorithms. Tests run against an isolated **In-Memory EF Core database** requiring no external network dependencies.

### Run All Backend Tests
```bash
cd backend
dotnet test SmartBus.sln
```

### Test Suite Execution Output
```text
Starting test execution, please wait...
A total of 1 test files matched the specified pattern.
Passed!  - Failed: 0, Passed: 251, Skipped: 0, Total: 251, Duration: 9 s - SmartBus.Tests.dll (net10.0)
```

### Key Tested Areas
- **Authentication & Security**: Admin, Driver, and Passenger JWT issuance, password hashing verification via BCrypt.
- **Corridor & Fleet CRUD**: Route creation, waypoint stop sequencing, bus registration, capacity constraints.
- **Timetables & Roster**: Schedule creation with auto-arrival calculations, driver shift attendance.
- **Digital Ticketing & Wallet**: Balance credits/debits, single-use contactless QR validation, HMAC anti-tamper verification.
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
