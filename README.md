# SmartBus SL 🚌🇱🇰
### Intelligent Public Transport Fleet Management & Real-Time Passenger Telemetry

SmartBus SL is a comprehensive intelligent transit solution tailored for public transport optimization in Sri Lanka. It unifies computer vision on the vehicle edge (YOLOv8 + ByteTrack for crowd counting), machine learning (segment-based ETA and driver risk prediction), an enterprise-grade ASP.NET Core backend, and a modern React web dashboard for passengers, drivers, and fleet administrators.

---

## 🏛️ System Architecture

```
                    ┌────────────────────────────────────────────────────────┐
                    │                      SMARTBUS SL                       │
                    └────────────────────────────────────────────────────────┘
                                                 │
                   ┌─────────────────────────────┼────────────────────────────┐
                   ▼                             ▼                            ▼
           ┌──────────────┐              ┌──────────────┐             ┌──────────────┐
           │   FRONTEND   │              │   BACKEND    │             │  AI ENGINE   │
           │ React + Vite │              │ ASP.NET Core │             │    Python    │
           │ Tailwind CSS │              │   Clean Arch │             │ YOLOv8/ByteT │
           └──────────────┘              └──────────────┘             └──────────────┘
                   │                             │                            │
                   │ (HTTP / SignalR)            │                            │
                   ▼                             ▼                            │
         Passenger / Admin UI              SQL Server DB ◄────────────────────┘
                                                             Telemetry / Occupancy
```

### 1. Computer Vision Pipeline (Crowd Analysis)
Rather than retraining heavy custom models from scratch, the edge vision pipeline employs **pre-trained YOLOv8** for person detection paired with **ByteTrack** for persistent multi-object tracking. Virtual door boundary line-crossing detects boarding (IN) and alighting (OUT) events, automatically computing live occupancy percentages (`Low`, `Moderate`, `Crowded`) and forwarding telemetry to the backend API.

```
IP Webcam / CCTV ──> OpenCV ──> YOLOv8 (Person) ──> ByteTrack ──> Line Crossing ──> Occupancy % ──> Backend API
```

### 2. Machine Learning (ETA & Risk Models)
- **Segment ETA Prediction**: A Random Forest regressor predicts arrival times based on historical trip durations, segment distance, hour of day, day of week, weather conditions, and live occupancy density.
- **Vehicle Risk Assessment**: Evaluates driving telemetry (speed variations, acceleration, sharp steering, harsh braking) to score driving safety.

---

## 📁 Repository Directory Structure

```text
smartbus-sl/
│
├── frontend/                    # React + Vite + Tailwind CSS
│   ├── src/
│   │   ├── components/          # Reusable UI widgets (BusCard, MapView, Badges)
│   │   ├── pages/               # Main route views (Dashboard, LiveTracker, Fleet)
│   │   ├── layouts/             # Layout templates
│   │   ├── services/            # Axios API clients
│   │   ├── hooks/               # Custom React hooks
│   │   ├── contexts/            # React state context providers
│   │   ├── types/               # TypeScript & JSDoc definitions
│   │   └── utils/               # Formatting and math utilities
│   ├── public/                  # Static assets and icons
│   ├── package.json
│   └── README.md
│
├── backend/                     # ASP.NET Core Web API (Clean Architecture)
│   ├── SmartBus.API/            # Controllers, SignalR Hubs, API Middleware
│   ├── SmartBus.Application/    # Use cases, DTOs, CQRS handlers, Interfaces
│   ├── SmartBus.Domain/         # Core domain models (Bus, Route, Stop, Occupancy)
│   ├── SmartBus.Infrastructure/ # EF Core, SQL Server persistence, JWT Auth
│   ├── SmartBus.Tests/          # Unit & integration test suites
│   └── SmartBus.sln             # Visual Studio solution file
│
├── ai-engine/                   # Python AI/Computer Vision & Machine Learning
│   ├── crowd-analysis/          # Edge video ingestion & person counting
│   │   ├── detector.py          # Pretrained YOLOv8 person detector
│   │   ├── tracker.py           # ByteTrack tracking integration
│   │   ├── counter.py           # Line-crossing IN/OUT counter & occupancy
│   │   ├── camera.py            # Stream capture (IP webcam/RTSP/video)
│   │   └── config.py            # Thresholds, line coordinates, API URLs
│   │
│   ├── ml/                      # Machine learning modules
│   │   ├── eta/                 # Bus segment ETA prediction (Random Forest)
│   │   │   ├── train.py
│   │   │   ├── predict.py
│   │   │   └── preprocessing.py
│   │   └── vehicle-risk/        # Driver risk scoring (Gradient Boosting)
│   │       ├── train.py
│   │       ├── predict.py
│   │       └── preprocessing.py
│   │
│   ├── api-client/              # HTTP client sending telemetry to ASP.NET API
│   │   └── backend_client.py
│   │
│   ├── models/                  # Checkpoints & model weights (.gitignore protected)
│   │   ├── README.md            # Model acquisition guide
│   │   └── .gitkeep
│   │
│   ├── requirements.txt
│   └── README.md
│
├── data/                        # Datasets & evaluation fixtures
│   ├── raw/                     # Raw datasets (excluded from git)
│   ├── processed/               # Transformed datasets (excluded from git)
│   ├── sample/                  # Small sample files for tests & demonstration
│   │   ├── sample_bus_locations.csv
│   │   └── sample_occupancy.json
│   └── README.md
│
├── database/                    # SQL Server persistence
│   ├── migrations/              # EF Core database migrations
│   ├── seed/                    # Initial seed data (e.g. Route 750)
│   ├── scripts/                 # DDL schema creation script (init_db.sql)
│   └── README.md
│
├── docs/                        # Research and system documentation
│   ├── diagrams/                # Architectural diagrams & flows
│   ├── screenshots/             # UI and detection captures
│   ├── research/                # Academic background & references
│   ├── testing/                 # Test plans and validation reports
│   └── architecture/            # Detailed design documents
│
├── simulation/                  # End-to-end live testing without a real bus
│   ├── gps/                     # Route coordinate replay scripts & data
│   │   ├── route_750.csv
│   │   └── replay_gps.py
│   ├── bus/                     # Bus fleet behavior simulation
│   │   └── bus_simulator.py
│   ├── telemetry/               # Occupancy & sensor stream simulation
│   │   ├── generate_occupancy.py
│   │   └── send_telemetry.py
│   └── README.md
│
├── .gitignore                   # Multi-stack gitignore (.NET, Python, Node, ML)
├── .env.example                 # Configuration blueprint
├── README.md                    # Project documentation
└── LICENSE                      # MIT License
```

---

## 🚀 Quick Start Guide

### 1. Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js (v18+)](https://nodejs.org/)
- [Python (v3.10+)](https://www.python.org/)
- [SQL Server](https://www.microsoft.com/sql-server/) (or LocalDB / SQL Server Express)

### 2. Environment Configuration
Copy the sample environment variables:
```bash
cp .env.example .env
```

### 3. Running Components

#### Backend (ASP.NET Core API)
```bash
cd backend
dotnet run --project SmartBus.API
```

#### Frontend (React + Vite)
```bash
cd frontend
npm install
npm run dev
```

#### AI Engine (Python)
```bash
cd ai-engine
python3 -m venv venv
source venv/bin/activate
pip install -r requirements.txt
python -m crowd_analysis.detector
```

#### Transit Simulation (GPS & Telemetry Replay)
```bash
# Replay live GPS coordinates along Route 750
python simulation/gps/replay_gps.py

# Stream simulated occupancy updates
python simulation/telemetry/send_telemetry.py
```

---

## 🔒 Security & Version Control Policy

To maintain a clean repository and protect system credentials:
- **No Large Model Weights**: Pretrained weights (`.pt`, `.pkl`, `.onnx`) are omitted from git. Ultralytics automatically downloads pretrained weights when requested.
- **No Raw Datasets**: Video files, CCTV footage, and large raw CSVs in `data/raw/` are ignored.
- **No Secrets**: API keys, database connection strings, and JWT secrets are stored in `.env` and kept out of version control.

---

## 📄 License
This project is licensed under the [MIT License](LICENSE).

