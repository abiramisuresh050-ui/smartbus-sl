# SmartBus SL - System Architecture

## High-Level System Architecture

```
                    ┌────────────────────────────────────────────────────────┐
                    │                      SMARTBUS SL                       │
                    └────────────────────────────────────────────────────────┘
                                                 │
                   ┌─────────────────────────────┼────────────────────────────┐
                   ▼                             ▼                            ▼
           ┌──────────────┐              ┌──────────────┐             ┌──────────────┐
           │   FRONTEND   │              │   BACKEND    │             │  AI ENGINE   │
           │  React + Vite│              │ ASP.NET Core │             │    Python    │
           │ Tailwind CSS │              │   Clean Arch │             │ YOLOv8/ByteT │
           └──────────────┘              └──────────────┘             └──────────────┘
                   │                             │                            │
                   │ (HTTP / SignalR)            │                            │
                   ▼                             ▼                            │
        Passenger / Admin UI               SQL Server DB ◄────────────────────┘
                                                            Telemetry / Occupancy
```

## Computer Vision Pipeline (Crowd Detection & Tracking)

```
IP Webcam / CCTV Stream
          │
          ▼
    OpenCV Stream
          │
          ▼
 Pre-trained YOLOv8 (detect: person)
          │
          ▼
   ByteTrack (multi-object tracking)
          │
          ▼
 Virtual Line Crossing (IN / OUT events)
          │
          ▼
 Occupancy Calculation (Occupancy % & Crowd Status)
          │
          ▼
 ASP.NET Core API (/api/buses/{id}/occupancy)
          │
          ▼
 SQL Server Database & Real-Time SignalR Broadcast
```

## Machine Learning Pipeline (ETA Prediction)

```
Historical Route & Trip Observations
                 │
                 ▼
Data Preprocessing & Encoding (Hour, Day, Distance, Occupancy %, Weather)
                 │
                 ▼
Random Forest Regressor (Trained & Evaluated)
                 │
                 ▼
Model Serialization (Joblib Pipeline)
                 │
                 ▼
Live Segment ETA Forecasting
```

