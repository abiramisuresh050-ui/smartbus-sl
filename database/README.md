# SmartBus SL - Database Persistence & Schema Management

This directory manages the relational database schema, Entity Framework Core migrations, and initial seed scripts for the SmartBus SL transit management system.

---

## 🗄️ Database Technology & Engine

- **Database Engine**: Microsoft SQL Server 2022 (Developer Edition, Express, or Docker container).
- **Default Database Name**: `SmartBusDb`
- **Default Connection Port**: `1433`
- **Object-Relational Mapping (ORM)**: Entity Framework Core 10.0 (Code-First with Migrations).

---

## 📁 Directory Structure

```text
database/
├── scripts/
│   └── init_db.sql        # Idempotent T-SQL schema creation script (all 14 tables & constraints)
│
├── seed/
│   └── seed_data.sql      # Seed fixtures: Route 750 (Colombo Fort to Athurugiriya), Stops, Bus, Driver, Admin
│
├── migrations/            # EF Core migration snapshots (applied via dotnet-ef)
└── README.md
```

---

## 🏛️ Implemented Relational Schema (14 Entities)

The database schema models the entire public transport ecosystem across 14 tables:

| Entity / Table | Primary Key | Description & Key Invariants | Foreign Key & Cascade Policy |
| :--- | :--- | :--- | :--- |
| **`Admins`** | `Id` (INT) | System fleet administrators; unique username/email, BCrypt password hash. | None |
| **`Routes`** | `RouteId` (NVARCHAR) | Transit corridors (e.g. `ROUTE-750`); distance (km) and estimated duration. | None |
| **`Stops`** | `StopId` (NVARCHAR) | Geocoded transit stops with latitude, longitude, and sequence order. | `FK_Stops_Routes` $\rightarrow$ `ON DELETE CASCADE` |
| **`Buses`** | `BusId` (NVARCHAR) | Vehicle fleet assets with registration number, seating capacity, active status. | `FK_Buses_Routes` $\rightarrow$ `ON DELETE SET NULL` |
| **`Drivers`** | `Id` (INT) | Licensed transit drivers; unique NIC, license number, `MustChangePassword` flag. | `FK_Drivers_Buses` $\rightarrow$ `ON DELETE SET NULL` |
| **`Passengers`** | `Id` (INT) | Commuter accounts; unique phone number and email, current wallet balance. | None |
| **`Schedules`** | `ScheduleId` (INT) | Daily timetables; departure time, calculated arrival, status (`Scheduled`, `InTransit`, `Completed`). | `FK_Schedules_Routes`, `FK_Schedules_Buses` |
| **`OccupancyLogs`** | `LogId` (BIGINT) | Time-series edge crowd counts (`InCount`, `OutCount`, `CurrentOccupancy`, `CrowdLevel`). | `FK_OccupancyLogs_Buses` $\rightarrow$ `ON DELETE CASCADE` |
| **`GpsLocations`** | `LocationId` (BIGINT) | High-frequency GPS breadcrumbs (`Latitude`, `Longitude`, `SpeedKmh`, timestamp). | `FK_GpsLocations_Buses` $\rightarrow$ `ON DELETE CASCADE` |
| **`Tickets`** | `TicketId` (INT) | Passenger digital transit passes; origin/dest stops, fare, HMAC QR token, `Status`. | `FK_Tickets_Passengers` $\rightarrow$ `ON DELETE CASCADE` |
| **`WalletTransactions`**| `TransactionId` (INT)| Financial ledger entries for commuter wallet credits, debits, and balance audits. | `FK_WalletTransactions_Passengers` $\rightarrow$ `CASCADE` |
| **`PassengerFavorites`**| `FavoriteId` (INT) | Commuter pinned corridors for quick timetable lookups. | `FK_PassengerFavorites_Passengers` $\rightarrow$ `CASCADE` |
| **`TransitIncidents`** | `IncidentId` (INT) | Emergency SOS alerts and road incident reports with GPS coordinates. | `FK_TransitIncidents_Buses` |
| **`DriverAttendances`** | `AttendanceId` (INT)| Shift check-in and check-out timestamps for driver roster compliance. | `FK_DriverAttendances_Drivers` |

---

## ⚙️ Database Setup Options

### Option 1: Running SQL Server in Docker (Fastest)

```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=StrongPass123!" \
   -p 1433:1433 --name smartbus-sql -d mcr.microsoft.com/mssql/server:2022-latest
```

### Option 2: Apply via EF Core Migrations (Recommended)

From the project root:
```bash
cd backend
dotnet ef database update --project SmartBus.Infrastructure --startup-project SmartBus.API
```

### Option 3: Manual T-SQL Execution (via `sqlcmd` or Azure Data Studio)

```bash
# 1. Initialize schema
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
| **Transit Driver** | `DRV-750-01` | `Driver@1234!` | `Driver` | Assigned to Bus `BUS-750-01` |
| **Public Passenger** | Self-register via UI | User chosen | `Passenger` | Wallet initialized at 0.00 LKR |

---

## 🚌 Optional: Route 654 (Kandy to Digana)

[`seed/seed_route_654.py`](seed/seed_route_654.py) adds the route, 16 stops and two demo buses, matching the data used in the ETA experiment. It can be run more than once.

It needs the [Kandy dataset](https://www.kaggle.com/datasets/shiveswarranr/bus-travel-time-data) extracted into `data/raw/kandy/` (not committed, because its licence is not open), `pip install pyodbc`, and Microsoft ODBC Driver 18. Start the backend once first so the tables exist, then follow the command at the top of the script.

