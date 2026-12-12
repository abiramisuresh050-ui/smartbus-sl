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

The model is only slightly better than historical averages, and it applies to route 654 only. Full reproduction steps (the four CSV files and where they go, creating the Python environment on Windows or macOS, and the preprocess, train and export commands) are in [`ai-engine/README.md`](ai-engine/README.md#eta-experiment-on-real-data-kandy-route-654). The Gradient Boosting vehicle-risk script in `ai-engine/ml/` remains a prototype on synthetic data.

---

## 📚 Subsystem Documentation Guides

Each component in the repository maintains its own dedicated, detailed documentation guide:

| Subsystem | Directory | Focus & Contents |
| :--- | :--- | :--- |
| **Setup guide** | [`SETUP.md`](SETUP.md) | Install and check commands per operating system, running, verification, IP Webcam phone setup and troubleshooting. |
| **Backend API** | [`backend/README.md`](backend/README.md) | .NET 10 Clean Architecture, Minimal APIs, 22 endpoints, JWT RBAC, and **300 xUnit integration tests**. |
| **Frontend Client** | [`frontend/README.md`](frontend/README.md) | React 18, Vite, Tailwind CSS, Leaflet maps, QR code display, and the 3 user portals (Admin, Driver, Passenger). |
| **Edge AI Engine** | [`ai-engine/README.md`](ai-engine/README.md) | YOLOv8 person detection, ByteTrack tracking, IP Webcam setup, **17 unit tests**, and line-crossing benchmark. |
| **Database** | [`database/README.md`](database/README.md) | SQL Server 2022 setup, DDL schema scripts (`init_db.sql`), 14 relational entities, and seeded accounts. |
| **Transit Simulation** | [`simulation/README.md`](simulation/README.md) | Route 750 GPS replay (`replay_gps.py`), synthetic telemetry generation (`send_telemetry.py`), and simulation runner. |
| **Research & Docs** | [`docs/README.md`](docs/README.md) | System architecture specifications, diagrams, and university thesis testing documentation. |

---

## 🚀 Quick Start Guide

> **Full step-by-step instructions for Windows and macOS (graphical installers, checks, the IP Webcam phone setup and troubleshooting) are in [SETUP.md](SETUP.md).** Each block there is labelled with the operating system it is for.

**You need (all free):** Git, the .NET SDK (10.0.114 or newer), Node.js (20 or 22 LTS) and SQL Server (2022 Express or Developer) installed on your computer. No Docker. Python, the phone camera app and the AI packages are optional.

**Check the installs** (new terminal): `git --version`, `dotnet --version`, `node --version`, `npm --version`, and that the SQL Server service is running. The exact commands for your OS are in [SETUP.md, section 3](SETUP.md#3-check-that-everything-installed).

**Run** (two terminals). First tell the API where SQL Server is (see [SETUP.md, section 4](SETUP.md#4-get-the-code-and-set-the-database-connection); the default is `sa` / `StrongPass123!` on `localhost,1433`):

```bash
# Terminal 1: backend API  (http://localhost:5000, Swagger at /swagger)
cd backend/SmartBus.API
dotnet run --launch-profile http

# Terminal 2: frontend  (http://localhost:3000)
cd frontend
npm install
npm run dev
```

The API creates the `SmartBusDb` database, applies migrations and loads the demo data on first start.

**Demo accounts**

| Role | Login | Password |
| :--- | :--- | :--- |
| Admin (`/admin/login`) | `admin` | `Admin@1234!` |
| Driver (`/driver/login`) | `kamal.silva@smartbus.lk` | `Driver@123` |
| Passenger (`/passenger/login`) | `abiramisuresh050@gmail.com` | `Passenger@123` |

**Check it works:** open http://localhost:5000/api/admin/status (expect `"status":"Healthy"`), sign in as admin, and start the simulator on the Live Tracking page to see buses move. The full checklist is in [SETUP.md, section 6](SETUP.md#6-verify-that-it-works).

**Optional parts** (each has its own section in SETUP.md): [Jaffna and Kandy route data](SETUP.md#7-extra-data-optional), [Python environment](SETUP.md#81-python-environment-needed-for-82-83-and-the-eta-scripts), [crowd counting](SETUP.md#82-crowd-counting-with-a-mock-camera-no-phone-needed), [phone camera and GPS (IP Webcam)](SETUP.md#83-phone-camera-and-gps-ip-webcam), [GPS replay](SETUP.md#84-gps-replay-a-fake-bus-along-route-750).

---

## 🧪 Automated Testing & System Verification

The SmartBus SL project incorporates an automated test harness covering backend integration tests, edge vision tracking algorithms, and client production compilation:

```text
========================================================================================
                          SMARTBUS SL TEST SUITE SUMMARY
========================================================================================
 1. ASP.NET Core xUnit Test Suite (.NET 10.0)      : 300 Tests | 300 Passed | 0 Failed
 2. Python Edge Vision & Sensor Suite (unittest)   :  17 Tests |  17 Passed | 0 Failed
 3. Edge Line-Crossing Ground-Truth Benchmark      :   6 Tests |   6 Passed | 0 Failed
 4. React Frontend Production Build (Vite 6.4.5)   :   1 Build |   1 Passed | 0 Failed
 ----------------------------------------------------------------------------------------
 TOTAL AUTOMATED TESTS EXECUTED                    : 275 Tests | 275 Passed (100% Pass)
========================================================================================
```

### Quick Test Commands
```bash
# Run all backend xUnit tests (300 tests)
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
