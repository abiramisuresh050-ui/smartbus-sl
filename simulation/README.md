# SmartBus SL - Transit Fleet Simulation Subsystem

The transit simulation subsystem enables end-to-end system testing, live UI verification, and examiner demonstrations without requiring physical buses operating on Sri Lankan roads or dedicated GPS tracking hardware.

---

## 🏛️ Simulation Mechanisms

SmartBus SL supports two complementary simulation mechanisms:

```text
┌────────────────────────────────────────────────────────────────────────┐
│                   TRANSIT FLEET SIMULATION MODES                       │
└────────────────────────────────────────────────────────────────────────┘
          │                                              │
          ▼                                              ▼
[ 1. Built-in ASP.NET Core Hosted Engine ]     [ 2. Python Coordinate Replay Engine ]
• Implemented in FleetSimulationHostedService   • simulation/gps/replay_gps.py
• Advances all active buses along waypoints    • Replays geocoded CSV along Route 750
• Controlled via UI SimulationControlBar        • Ingests realistic GNSS speed & coordinates
• Sub-millisecond tick rate (<1.5 ms/tick)     • Paired with send_telemetry.py (Crowd counts)
```

---

## 📁 Directory Structure

```text
simulation/
├── gps/
│   ├── route_750.csv       # Geocoded waypoint sequence along Route 750 (Colombo Fort to Athurugiriya)
│   └── replay_gps.py       # Periodically transmits real-world coordinates to POST /api/buses/{id}/location
│
├── telemetry/
│   ├── generate_occupancy.py # Generates synthetic passenger IN/OUT events and crowd levels
│   └── send_telemetry.py     # Posts synthetic occupancy payloads to POST /api/buses/{id}/occupancy
│
├── bus/
│   └── bus_simulator.py    # Simulates vehicle stop dwell times and passenger boarding dynamics
│
└── README.md
```

---

## 🗺️ Route 750 Corridor Trajectory

The reference transit corridor used for testing is **Route 750** spanning 22.0 km across the Colombo metropolitan area:
1. **Colombo Fort Terminal** (`6.9344, 79.8540`)
2. **Maradana Junction** (`6.9272, 79.8660`)
3. **Borella Junction** (`6.9147, 79.8778`)
4. **Rajagiriya Flyover** (`6.9082, 79.8942`)
5. **Battaramulla Stand** (`6.8997, 79.9189`)
6. **Malabe Junction** (`6.9039, 79.9547`)
7. **Athurugiriya Clock Tower** (`6.8722, 79.9892`)

---

## 🚀 Running Simulations

Ensure the backend API is running at `http://localhost:5000` before starting simulation scripts.

### 1. Replaying Route 750 GPS Coordinates
Periodically transmits vehicle coordinates and simulated road speeds (every 3 seconds) to `/api/buses/BUS-750-01/location`:

```bash
python simulation/gps/replay_gps.py
```

**Expected Console Output:**
```text
Starting GPS replay along Route 750...
Step 1: Sent Lat=6.9344, Lon=79.8540, Speed=28.5 km/h -> Status: 200
Step 2: Sent Lat=6.9272, Lon=79.8660, Speed=34.0 km/h -> Status: 200
```

### 2. Simulating Edge Occupancy Telemetry
Streams simulated commuter boarding (IN) and alighting (OUT) events at scheduled intervals to `/api/buses/BUS-750-01/occupancy`:

```bash
python simulation/telemetry/send_telemetry.py
```

**Expected Console Output:**
```text
Transmitted telemetry: +6 In, -2 Out | Net Occupancy: 18/54 (33.3%) | Crowd: Low -> Status: 200
```

### 3. Visualizing Live Simulation in the Web UI
1. Open the Admin Fleet Tracking Portal: `http://localhost:5173/admin/tracking`
2. Observe the bus icon advancing along Route 750 in real time on the interactive Leaflet map.
3. Use the floating **Simulation Control Bar** to adjust speed multiplier ($1\times, 2\times, 5\times$), pause movement, or trigger manual coordinate advancement.
