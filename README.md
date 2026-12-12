# SmartBus SL 🚌🇱🇰
### Intelligent Public Transport Fleet Management & Real-Time Passenger Telemetry

SmartBus SL is a comprehensive intelligent transit telemetry and fleet management platform tailored for public transportation in Sri Lanka. It unifies edge computer vision (pre-trained YOLOv8 + ByteTrack for passenger crowd counting), an Android IP Webcam hardware telemetry pipeline, an enterprise ASP.NET Core Web API backend (.NET 10 Clean Architecture), Microsoft SQL Server persistence, and a modern responsive React web dashboard for passengers, drivers, and transit administrators.

---

## 🏛️ System Architecture

```text
                    ┌────────────────────────────────────────────────────────┐
                    │                      SMARTBUS SL                       │
                    └────────────────────────────────────────────────────────┘
                                                 │
                   ┌─────────────────────────────┼────────────────────────────┐
                   ▼                             ▼                            ▼
           ┌──────────────┐              ┌──────────────┐             ┌──────────────┐
           │   FRONTEND   │              │   BACKEND    │             │  EDGE VISION │
           │ React 18 UI  │              │ ASP.NET Core │             │    Python    │
           │ Vite + Twind │              │ .NET 10 API  │             │ YOLOv8/ByteT │
           └──────────────┘              └──────────────┘             └──────────────┘
                   │                             │                            │
                   │ (HTTP REST / Axios)         │                            │
                   ▼                             ▼                            │
        Passenger / Admin / Driver UI      SQL Server DB ◄────────────────────┘
                                           (SmartBusDb)     Telemetry / Occupancy
```

---

## 🌟 Core System Capabilities

- **Edge Computer Vision & Crowd Telemetry**: Pre-trained YOLOv8 (COCO Class 0 `person`) paired with ByteTrack multi-object tracking and virtual doorway line-crossing to compute vehicle occupancy (`Low`, `Moderate`, `Crowded`) with 3% hysteresis stabilization.
- **Android IP Webcam Hardware Ingestion**: Real-time video stream ingestion over local Wi-Fi paired with periodic sensor polling to extract live vehicle GNSS coordinates, speed, battery level, and ambient lux.
- **Digital QR Ticketing & Wallet Ledger**: Commuters top up an in-app digital wallet and purchase transit passes containing cryptographically signed HMAC-SHA256 anti-tamper QR codes.
- **Driver Cockpit & Contactless Ticket Validator**: Web portal for drivers to check in/out for daily shift attendance, execute scheduled trips, ingest GPS breadcrumbs, and scan passenger QR codes.
- **Fleet Emergency SOS & Incident Dispatch**: One-touch driver emergency trigger broadcasting critical vehicle alerts with real-time GPS coordinates to fleet managers.
- **Real-Time Fleet Simulation Engine**: Background ASP.NET Core hosted service (`FleetSimulationHostedService`) and Python GPS replay engine advancing buses along Route 750 (Colombo Fort to Athurugiriya).
- **Administrative Control & Heatmap Analytics**: Centralized portal managing buses, routes, stops, timetables, driver rosters, passenger accounts, and corridor crowding heatmaps.

## 🎫 QR Ticketing Flow

1. **Top up:** the passenger adds demo credit to the in-app wallet.
2. **Buy:** the passenger buys a ticket; the fare is debited and the server returns a QR code signed with an HMAC-SHA256 signature (`Ticketing:HmacSecret`).
3. **Show:** the passenger opens the ticket QR or the commuter-pass QR in the app.
4. **Scan:** the driver's validator sends the code to `POST /api/driver/validator/scan`.
5. **Check:** the server verifies the signature, then the database state (ticket exists, unused, not cancelled or expired, right route). A commuter pass debits the wallet by the route fare.
6. **Result:** `VALID_TICKET` or `WALLET_DEBITED` boards the passenger and updates bus occupancy. Altered or forged codes return `INVALID_QR`, and used, cancelled, expired or wrong-route tickets are refused (`ALREADY_USED`, `CANCELLED`, `EXPIRED`, `ROUTE_MISMATCH`). A cancelled ticket is refunded to the wallet.

Details and limits: [backend/README.md](backend/README.md) (Digital Ticketing) and the sequence diagram in [docs/architecture/system-architecture.md](docs/architecture/system-architecture.md).

## 📍 Live Tracking Flow

1. **Position source:** a driver's phone or edge device posts GPS to `POST /api/buses/{busId}/location`. In the demo the fleet simulator or the GPS replay script does this instead.
2. **Store:** the API saves the latest position, speed and occupancy for the bus.
3. **ETA:** for each upcoming stop the API computes an arrival time, from the trained model on route 654 or the timetable formula elsewhere (see below).
4. **Passenger view:** the live map, bus detail, journey finder and arrivals board read `GET /api/passenger/buses/{busId}/live` and related endpoints, and label each ETA "model" or "timetable".
5. **Admin view:** the tracking page reads `GET /api/admin/tracking/live` to show the whole fleet with speed, occupancy and alerts.

## 📸 Screenshots

Screens of the public site, passenger, driver and admin portals, plus desktop, tablet and mobile layouts, are in [docs/screenshots/README.md](docs/screenshots/README.md).

## ⏱️ Arrival Time Estimation (ETA)

**In the application**, two sources produce ETAs, and the passenger screens label which one was used ("model ETA" or "timetable ETA"):

- **Route 654 (Kandy → Digana): a trained model.** A HistGradientBoosting model was trained on real GPS-derived data from this route and predicts the travel time of each stop-to-stop segment from the segment, hour and day of week. Every prediction it can make (15 segments × 24 hours × 7 days) is exported to a small lookup table, `backend/SmartBus.API/EtaModels/eta_table_kandy_654.json`, which the backend reads. No Python runs while the app is running. A bus's ETA is the sum of the remaining segments. The buses in the demo are simulated, so this shows the integration, not live Kandy traffic.
- **Every other route, and any problem with the table: the timetable formula** in the backend (`CalculateDynamicEta`). It takes the bus's share of the timetabled route duration and, when the bus is moving faster than 10 km/h, blends it 40/60 with a live estimate from speed and straight-line distance. The model is used only when the database's stops for route 654 match the trained stops, in order; otherwise the formula runs. Set `EtaModel:Enabled` to `false` to switch the model off.

**How the model was evaluated** (offline, on held-out historical trips):

| Method (test set) | MAE (min) |
| :--- | ---: |
| Backend formula, timetable only (the data has no live speed) | 1.61 |
| Historical mean per segment and hour | 0.80 |
| HistGradientBoosting | 0.71 |

The model is only slightly better than historical averages, and it applies to route 654 only. Full reproduction steps (the four CSV files and where they go, creating the Python environment on Linux or Windows, and the preprocess, train and export commands) are in [`ai-engine/README.md`](ai-engine/README.md#eta-experiment-on-real-data-kandy-route-654). The Gradient Boosting vehicle-risk script in `ai-engine/ml/` remains a prototype on synthetic data.

---

## 📚 Subsystem Documentation Guides

Each component in the repository maintains its own dedicated, detailed documentation guide:

| Subsystem | Directory | Focus & Contents |
| :--- | :--- | :--- |
| **Backend API** | [`backend/README.md`](backend/README.md) | .NET 10 Clean Architecture, Minimal APIs, 22 endpoints, JWT RBAC, and **251 xUnit integration tests**. |
| **Frontend Client** | [`frontend/README.md`](frontend/README.md) | React 18, Vite, Tailwind CSS, Leaflet maps, QR code display, and the 3 user portals (Admin, Driver, Passenger). |
| **Edge AI Engine** | [`ai-engine/README.md`](ai-engine/README.md) | YOLOv8 person detection, ByteTrack tracking, IP Webcam setup, **17 unit tests**, and line-crossing benchmark. |
| **Database** | [`database/README.md`](database/README.md) | SQL Server 2022 setup, DDL schema scripts (`init_db.sql`), 14 relational entities, and seeded accounts. |
| **Transit Simulation** | [`simulation/README.md`](simulation/README.md) | Route 750 GPS replay (`replay_gps.py`), synthetic telemetry generation (`send_telemetry.py`), and simulation runner. |
| **Research & Docs** | [`docs/README.md`](docs/README.md) | System architecture specifications, diagrams, and university thesis testing documentation. |

---

## 🚀 Quick Start Guide

### 1. Prerequisites

**Required to run the web application** (Windows 10/11 64-bit, Linux or macOS):

| Software | Version | Notes |
| :--- | :--- | :--- |
| [Git](https://git-scm.com/) | any recent version | On Windows, Git for Windows also provides Git Bash. |
| [.NET SDK](https://dotnet.microsoft.com/download) | **10.0.114 or newer** (x64) | Builds and runs the backend API. |
| [Node.js](https://nodejs.org/) | **20 LTS or 22 LTS** (includes npm 10) | Runs the React + Vite frontend. |
| [SQL Server](https://www.microsoft.com/sql-server/sql-server-downloads) | **2022 Express** (free) or **Developer** (free), installed on your computer | The database. No Docker needed: see "Installing SQL Server on Windows" below. |
| [Visual Studio Code](https://code.visualstudio.com/) | latest stable | Editor for the backend and frontend. |

#### Installing SQL Server on Windows (no Docker)

1. Download **SQL Server 2022 Express** (free) from the [SQL Server downloads page](https://www.microsoft.com/sql-server/sql-server-downloads) and run the installer. Choose **Basic**, accept the licence and finish. When it completes, the installer shows a connection string; the server name is normally `localhost\SQLEXPRESS`. (If you install **Developer** instead, the server name is just `localhost`.)
2. Check it is running: press `Win + R`, type `services.msc`, and look for **SQL Server (SQLEXPRESS)** with status *Running*. Start it if not.
3. Tell the API where the database is, with an environment variable in the same PowerShell window that runs the API. The simplest way needs **no password**, because it uses your Windows login:

   ```powershell
   cd backend
   $env:ConnectionStrings__DefaultConnection = "Server=localhost\SQLEXPRESS;Database=SmartBusDb;Trusted_Connection=True;TrustServerCertificate=True;"
   dotnet run --project SmartBus.API
   ```
   On first start the API creates the `SmartBusDb` database and its tables by itself. Use `Server=localhost;` in the string if you installed Developer.

   **Prefer a SQL login (`sa`) with a password?** During a **Custom** install choose *Mixed Mode* authentication and set an `sa` password, then use:
   ```powershell
   $env:ConnectionStrings__DefaultConnection = "Server=localhost\SQLEXPRESS;Database=SmartBusDb;User Id=sa;Password=<your password>;TrustServerCertificate=True;"
   ```
   Replace `<your password>` with the password you chose.

The environment variable lasts only for that PowerShell window, so set it again in each new window (or add it to your PowerShell profile). The API reads real environment variables, not `.env`. Do not edit `appsettings.json`, which is tracked by git. On Linux or macOS use `export ConnectionStrings__DefaultConnection="..."` and a SQL login. The committed default (user `sa`, password `StrongPass123!`, `localhost,1433`) is only used when you set nothing.

#### Check that everything installed correctly

Open a **new** PowerShell window (so it sees the new installs) and run these. Each should print a version, not an error such as "not recognized":

```powershell
git --version              # git version 2.x
dotnet --version           # 10.0.114 or higher
node --version             # v20.x or v22.x
npm --version              # 10.x
Get-Service "MSSQL`$SQLEXPRESS"    # Status: Running   (Developer edition: Get-Service MSSQLSERVER)
```

If `dotnet`, `node` or `git` is "not recognized", close and reopen PowerShell, or restart the computer so the PATH updates. If the SQL Server service shows *Stopped*, start it with `Start-Service "MSSQL`$SQLEXPRESS"` (run PowerShell as Administrator) or from `services.msc`.

Optional software, only if you use it: `py -3.12 --version` (Python 3.12.x) and `Get-OdbcDriver -Name "ODBC Driver 18*"` (lists the driver if it is installed).

**Optional**, only for the extra routes and the AI components:

| Software | Version | Needed for |
| :--- | :--- | :--- |
| [Python](https://www.python.org/) | **3.12** (the AI requirements are pinned for 3.12 on Linux, CPU only) | Edge crowd counting, ETA experiment, and the optional Kandy 654 seed script |
| [Microsoft ODBC Driver for SQL Server](https://learn.microsoft.com/sql/connect/odbc/download-odbc-driver-for-sql-server) | **18** | `pyodbc`, used only by the optional Kandy 654 seed script |
| [dotnet-ef](https://learn.microsoft.com/ef/core/cli/dotnet) | 10.x (`dotnet tool install --global dotnet-ef`) | Applying migrations by hand. The API also migrates the database when it starts. |

PyTorch (CPU build) and the other AI packages are listed in [`ai-engine/requirements.txt`](ai-engine/requirements.txt); on Windows they have not been tested at those exact pins, so small version changes may be needed. Commands below use Linux paths: on Windows use `copy` instead of `cp`, `venv\Scripts\activate` instead of `source venv/bin/activate`, and run the Python scripts directly if you do not use Git Bash.

### 2. Environment Configuration
Copy the sample environment variables:
```bash
cp .env.example .env
```

### 3. Database Initialization
Ensure Microsoft SQL Server is running (see "Installing SQL Server on Windows" above). The API creates the `SmartBusDb` database if it does not exist (a fresh SQL Server install has none), applies any missing migrations and adds the sample Colombo route 750 each time it starts, so this step is only needed if you want to apply the schema yourself (this one needs `dotnet-ef`):
```bash
cd backend
dotnet ef database update --project SmartBus.Infrastructure --startup-project SmartBus.API
```
*(Alternatively, execute `database/scripts/init_db.sql` directly using `sqlcmd` or Azure Data Studio).*

Remember the connection string from the SQL Server step above if your server is not `sa` / `StrongPass123!` on `localhost,1433`; the API cannot connect without it.

Optional: to add the Jaffna routes (750, 769, 782) and Route 654 (Kandy to Digana) for demos, see [`database/README.md`](database/README.md). Jaffna loads with `dotnet run -- seed-routes` in `backend/SmartBus.API` and needs nothing extra; the Kandy 654 script needs the optional Python and ODBC software above.

### 4. Running the Components

#### Start Backend Web API
```bash
cd backend
dotnet run --project SmartBus.API
# API runs on http://localhost:5000 (Swagger UI: http://localhost:5000/swagger)
```

#### Start Frontend Web Application
```bash
cd frontend
npm install
npm run dev
# Web application opens on http://localhost:3000
```

#### Start Edge Vision Counting (Optional / IP Webcam)
```bash
cd ai-engine
source venv/bin/activate
python crowd-analysis/camera.py
```

#### Start Transit GPS Simulation (Route 750)
```bash
python simulation/gps/replay_gps.py
```

---

## 🧪 Automated Testing & System Verification

The SmartBus SL project incorporates an automated test harness covering backend integration tests, edge vision tracking algorithms, and client production compilation:

```text
========================================================================================
                          SMARTBUS SL TEST SUITE SUMMARY
========================================================================================
 1. ASP.NET Core xUnit Test Suite (.NET 10.0)      : 251 Tests | 251 Passed | 0 Failed
 2. Python Edge Vision & Sensor Suite (unittest)   :  17 Tests |  17 Passed | 0 Failed
 3. Edge Line-Crossing Ground-Truth Benchmark      :   6 Tests |   6 Passed | 0 Failed
 4. React Frontend Production Build (Vite 6.4.5)   :   1 Build |   1 Passed | 0 Failed
 ----------------------------------------------------------------------------------------
 TOTAL AUTOMATED TESTS EXECUTED                    : 275 Tests | 275 Passed (100% Pass)
========================================================================================
```

### Quick Test Commands
```bash
# Run all backend xUnit tests (251 tests)
dotnet test backend/SmartBus.sln

# Run all edge vision & IP webcam unit tests (17 tests)
python3 -m unittest discover -s ai-engine/tests -p "test_*.py" -v

# Run edge line-crossing accuracy benchmark (6 scenarios)
python3 ai-engine/crowd-analysis/evaluate_accuracy.py

# Run frontend build verification
cd frontend && npm run build
```

### 📄 Academic Software Testing Documentation
A formal university thesis testing chapter has been authored and formatted strictly according to academic standards (Times New Roman, 12pt, black-only, 1-inch margins, complete test-case matrices, and empirical results):
- [SmartBus_SL_Software_Testing_Documentation.docx](SmartBus_SL_Software_Testing_Documentation.docx)
- Archived at: [docs/testing/SmartBus_SL_Software_Testing_Documentation.docx](docs/testing/SmartBus_SL_Software_Testing_Documentation.docx)

---

## 🔒 Security & Policy

- **Token Security**: Stateless JWT Bearer tokens with 60-minute lifespans, cryptographic HS256 signatures, and role-based policy authorization (`RequireAdminRole`, `RequireDriverRole`, `RequirePassengerRole`).
- **Cryptographic Signatures**: Contactless QR transit tickets incorporate HMAC-SHA256 signatures covering ticket number, passenger ID, route, fare and expiry. The driver scanner verifies the signature on every scan and rejects altered or forged codes (`INVALID_QR`); single-use redemption is enforced from the database.
- **Credential Protection**: Passwords are encrypted using BCrypt adaptive salted hashing; zero plaintext credentials exist in databases or logs.
- **Model Integrity**: Pre-trained model weights (`yolov8n.pt`) are retrieved via Ultralytics on demand and excluded from version control.

---

## 📄 License
This project is licensed under the [MIT License](LICENSE).
