#!/usr/bin/env bash
# Adds the optional demo routes to the database. Safe to run again. Usage, from the repository root:
#
#   database/seed/seed_all.sh
#
# Jaffna runs inside the backend (dotnet only). Kandy 654 needs Python + pyodbc + ODBC Driver 18 and its dataset:
#   export SMARTBUS_DB_CONNECTION="DRIVER={ODBC Driver 18 for SQL Server};SERVER=localhost,1433;DATABASE=SmartBusDb;UID=sa;PWD=<password>;TrustServerCertificate=yes"
#
# Route 750 (Colombo) is created by the backend itself on startup, so it is not repeated here.
set -euo pipefail
cd "$(dirname "$0")/../.."
PY="${PYTHON:-ai-engine/venv/bin/python}"
[ -x "$PY" ] || PY=python3

echo "== Jaffna routes (750, 769, 782)"
dotnet run --project backend/SmartBus.API -- seed-routes

if [ -f data/raw/kandy/bus_stops_and_terminals_654.csv ]; then
  echo "== Kandy route 654"
  "$PY" database/seed/seed_route_654.py
else
  echo "== Kandy route 654 skipped (download the Kandy dataset into data/raw/kandy/ to include it)"
fi
