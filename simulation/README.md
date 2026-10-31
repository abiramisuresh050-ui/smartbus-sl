# Transit Simulation Engine

The simulation subsystem enables testing and end-to-end demonstrations without requiring a live operating bus or physical GPS tracker.

## Modules

```text
simulation/
├── gps/
│   ├── route_750.csv       # Coordinate sequence along Route 750 (Colombo Fort to Athurugiriya)
│   └── replay_gps.py       # Replays GPS coordinates and posts them to the ASP.NET Core API
├── bus/
│   └── bus_simulator.py    # Simulates route travel times and passenger flow at stops
├── telemetry/
│   ├── generate_occupancy.py # Synthesizes passenger IN/OUT events and crowd levels
│   └── send_telemetry.py     # Posts synthetic occupancy payloads to API endpoints
└── README.md
```

## Running Simulations

### Replaying GPS Coordinates
```bash
python simulation/gps/replay_gps.py
```

### Simulating Occupancy Telemetry
```bash
python simulation/telemetry/send_telemetry.py
```

