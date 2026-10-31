# Database Management

This directory maintains the SQL Server database schema, migrations, and seed scripts for SmartBus SL.

## Directory Structure

```text
database/
├── migrations/    # EF Core code-first migration snapshots
├── scripts/       # Idempotent DDL initialization scripts (init_db.sql)
├── seed/          # Initial seed data for routes, stops, and vehicles (seed_data.sql)
└── README.md
```

## Setup Instructions

### 1. Apply Schema via SQL Server CLI or Management Studio (SSMS)

```bash
sqlcmd -S localhost -U sa -P YourPassword123! -i database/scripts/init_db.sql
sqlcmd -S localhost -U sa -P YourPassword123! -i database/seed/seed_data.sql
```

### 2. Apply via Entity Framework Core Migrations

Alternatively, run migrations directly from the ASP.NET Core project:

```bash
cd backend
dotnet ef database update --project SmartBus.Infrastructure --startup-project SmartBus.API
```

