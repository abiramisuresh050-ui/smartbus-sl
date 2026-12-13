# SmartBus SL - Database Persistence & Schema Management

This directory manages the relational database schema, Entity Framework Core migrations, and initial seed scripts for the SmartBus SL transit management system.

---

## 🗄️ Database Technology & Engine

- **Database Engine**: Microsoft SQL Server 2022 (Express or Developer edition, installed on your computer).
- **Default Database Name**: `SmartBusDb`
- **Default Connection Port**: `1433`
- **Object-Relational Mapping (ORM)**: Entity Framework Core 10.0 (Code-First with Migrations).

---

## 📁 Directory Structure

```text
database/
├── scripts/
│   └── init_db.sql        # Idempotent T-SQL script for 8 core tables (the API creates all 15)
│
├── seed/
│   ├── seed_data.sql      # Seed fixtures: Route 750 (Colombo Fort to Athurugiriya), Stops, Bus, Driver, Admin
│   └── data/jaffna_routes.geojson
│
├── migrations/            # EF Core migration snapshots (applied via dotnet-ef)
└── README.md
```

---

## 🏛️ Implemented Relational Schema (15 Entities)

The database schema models the entire public transport ecosystem across 15 tables:

| Entity / Table | Primary Key | Description & Key Invariants | Foreign Key & Cascade Policy |
| :--- | :--- | :--- | :--- |
| **`Admins`** | `Id` (INT) | System fleet administrators; unique username/email, BCrypt password hash. | None |
| **`Routes`** | `RouteId` (NVARCHAR) | Transit corridors (e.g. `ROUTE-750`); distance (km) and estimated duration. | None |
| **`Stops`** | `StopId` (NVARCHAR) | Geocoded transit stops with latitude, longitude, and sequence order. | `FK_Stops_Routes` $\rightarrow$ `ON DELETE CASCADE` |
| **`Buses`** | `BusId` (NVARCHAR) | Vehicle fleet assets with registration number, seating capacity, active status. | `FK_Buses_Routes` $\rightarrow$ `ON DELETE SET NULL` |
| **`Drivers`** | `Id` (INT) | Licensed transit drivers; unique NIC, license number, `MustChangePassword` flag. | `FK_Drivers_Buses` $\rightarrow$ `ON DELETE SET NULL` |
| **`Passengers`** | `Id` (INT) | Commuter accounts; unique phone number and email, current wallet balance. | None |
| **`Schedules`** | `Id` (INT) | Daily timetables; departure time, calculated arrival, status (`Scheduled`, `InTransit`, `Completed`). | `FK_Schedules_Routes`, `FK_Schedules_Buses` |
| **`OccupancyLogs`** | `LogId` (BIGINT) | Time-series edge crowd counts (`InCount`, `OutCount`, `CurrentOccupancy`, `CrowdLevel`). | `FK_OccupancyLogs_Buses` $\rightarrow$ `ON DELETE CASCADE` |
| **`GpsLocations`** | `LocationId` (BIGINT) | High-frequency GPS breadcrumbs (`Latitude`, `Longitude`, `SpeedKmh`, timestamp). | `FK_GpsLocations_Buses` $\rightarrow$ `ON DELETE CASCADE` |
| **`Tickets`** | `Id` (BIGINT) | Passenger digital transit passes; origin/dest stops, fare, HMAC QR token, `Status`. | `FK_Tickets_Passengers` $\rightarrow$ `ON DELETE CASCADE` |
| **`WalletTransactions`**| `Id` (BIGINT)| Financial ledger entries for commuter wallet credits, debits, and balance audits. | `FK_WalletTransactions_Passengers` $\rightarrow$ `CASCADE` |
| **`PassengerFavorites`**| `Id` (INT) | Commuter pinned corridors for quick timetable lookups. | `FK_PassengerFavorites_Passengers` $\rightarrow$ `CASCADE` |
| **`TransitIncidents`** | `IncidentId` (NVARCHAR) | Emergency SOS alerts and road incident reports with GPS coordinates. | `FK_TransitIncidents_Buses` |
| **`DriverAttendances`** | `Id` (BIGINT)| Shift check-in and check-out timestamps for driver roster compliance. | `FK_DriverAttendances_Drivers` |
| **`PassengerReviews`** | `Id` (INT) | Passenger ratings (1 to 5) and comments; one review per passenger. | `FK_PassengerReviews_Passengers_PassengerId` $\rightarrow$ `CASCADE` |

---

## ⚙️ Database Setup Options

### Option 1: Let the API create it (Easiest)

Install SQL Server Express (steps in the [Setup Guide](../SETUP.md#24-sql-server-database)), set the connection string, and start the API. It creates the database and tables on first start.

### Option 2: Apply via EF Core Migrations

From the project root:
```bash
cd backend
dotnet ef database update --project SmartBus.Infrastructure --startup-project SmartBus.API
```

### Option 3: Manual T-SQL Execution (via `sqlcmd` or Azure Data Studio)

```bash
# 1. Initialize the 8 core tables (the other 7 are not in this script)
sqlcmd -S localhost,1433 -U sa -P "StrongPass123!" -i database/scripts/init_db.sql

# 2. Insert initial seed data
sqlcmd -S localhost,1433 -U sa -P "StrongPass123!" -i database/seed/seed_data.sql
```

---

## 🔑 Default Seeded Credentials

When seeded via `seed_data.sql` or `DatabaseSeeder.cs`, the initial accounts are provisioned:

| User Persona | Username / Identifier | Password | Default Role | Notes |
| :--- | :--- | :--- | :--- | :--- |
| **System Admin** | `admin` (or `admin@smartbus.lk`) | `Admin@1234!` | `Admin` | Full fleet & corridor control |
| **Transit Driver** | `DRV-750-01` | `Driver@123` | `Driver` | Assigned to Bus `BUS-750-01` |
| **Public Passenger** | Self-register via UI | User chosen | `Passenger` | Wallet initialized at 0.00 LKR |

---

## 🚌 Optional: Route 654 (Kandy to Digana)

[`seed/seed_route_654.py`](seed/seed_route_654.py) adds the route, 16 stops and two demo buses with a demo driver each (`DRV-654-01` and `-02`, password `Driver@123`), matching the data used in the ETA experiment. It can be run more than once.

It needs the [Kandy dataset](https://www.kaggle.com/datasets/shiveswarranr/bus-travel-time-data) extracted into `data/raw/kandy/` (not committed, because its licence is not open), `pip install pyodbc`, and Microsoft ODBC Driver 18. Start the backend once first so the tables exist, then follow the command at the top of the script.

---

## 🗺️ Optional: Jaffna routes (750, 769, 782)

The .NET loader [`RouteGeoJsonSeeder`](../backend/SmartBus.Infrastructure/Data/RouteGeoJsonSeeder.cs) loads routes and stops from a GeoJSON file, by default [`seed/data/jaffna_routes.geojson`](seed/data/jaffna_routes.geojson): Jaffna to Point Pedro (750), to Kankesanthurai (769) and to Karainagar (782), 36 stops and two demo buses per route, each with a demo driver (`DRV-JAF-750-01` and so on, password `Driver@123`). It never changes or deletes existing rows, so it can be run more than once.

- **Ids** carry the region so they cannot clash with Colombo's route 750: `ROUTE-JAF-750`, `STOP-JAF750-01`, `BUS-JAF-750-01`. Passengers still see the real route number, 750, with the route name (Jaffna → Point Pedro).
- **Distance and duration** are written per route in the GeoJSON (`distance_km`, `duration_min`: 31 km / 90 min, 16.5 km / 45 min, 28 km / 60 min for a typical stopping bus). A route without them gets a distance of straight lines x 1.3 and a duration estimated at 20 km/h. Existing routes are left alone; run with `--update` to correct their distance and duration. Demo bus registrations are made up (`DEMO-J7501`).
- **Road paths** are not stored. The backend asks OSRM for them from the stops at runtime, as for every other route.
- The file lists a route's first stop only once; routes 769 and 782 start at the same Jaffna Central Bus Stand as 750, so the loader copies it to them.
- **Add another region** by writing a GeoJSON file in the same shape, with a `"smartbus": {"region": "...", "region_code": "..."}` block, and passing `--file`. Use `--dry-run` to preview without a database.

No Python or ODBC driver is needed: it runs inside the backend project and creates any missing tables itself. From `backend/SmartBus.API`:

```bash
dotnet run -- seed-routes                       # Jaffna file, then exits (the web server is not started)
dotnet run -- seed-routes --update              # also correct distance and duration of existing routes
dotnet run -- seed-routes --file my.geojson     # another region
dotnet run -- seed-routes --dry-run             # preview only, no database needed
```

The optional Kandy 654 script (`seed_route_654.py`) is run separately, only when its dataset is present.

> The stop coordinates were supplied by the project team and are approximate. Check them on the map before relying on them.
