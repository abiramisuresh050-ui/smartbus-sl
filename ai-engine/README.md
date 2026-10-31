# SmartBus SL - AI Engine & Computer Vision Pipeline

The Python AI subsystem for real-time edge crowd detection, passenger boarding/alighting counting, and machine learning ETA forecasting.

## Architecture

```text
ai-engine/
├── crowd-analysis/          # Computer Vision & Real-time Edge Processing
│   ├── detector.py          # Pre-trained YOLOv8 person detector wrapper
│   ├── tracker.py           # ByteTrack multi-object tracking integration
│   ├── counter.py           # Virtual line-crossing IN/OUT & occupancy estimator
│   ├── camera.py            # IP Webcam / RTSP / Video capture with auto-reconnect
│   └── config.py            # Stream URLs, door thresholds, sync cadence
│
├── ml/                      # Machine Learning Pipelines
│   ├── eta/                 # Bus segment arrival ETA prediction
│   │   ├── train.py         # Random Forest regressor training
│   │   ├── predict.py       # Live segment ETA inference
│   │   └── preprocessing.py # Feature extraction (weather, occupancy, peak hours)
│   └── vehicle-risk/        # Driver safety and driving telemetry scoring
│       ├── train.py         # Risk scoring model training
│       ├── predict.py       # Inference pipeline
│       └── preprocessing.py # Telemetry scaling and feature definitions
│
├── api-client/              # Backend Integration
│   └── backend_client.py    # Dispatches telemetry to ASP.NET Core API
│
├── models/                  # Checkpoints & weights (.gitignore protected)
│   ├── .gitkeep
│   └── README.md            # Instructions for obtaining YOLO weights
│
├── requirements.txt         # Dependencies
└── README.md
```

## Computer Vision Pipeline

```
IP Webcam / Camera Feed
          │
          ▼
    OpenCV Stream
          │
          ▼
 Pre-trained YOLOv8 (detect class: person)
          │
          ▼
   ByteTrack (temporal multi-object tracking)
          │
          ▼
 Virtual Line Crossing (IN / OUT threshold)
          │
          ▼
 Occupancy Calculation (Low / Moderate / Crowded)
          │
          ▼
 ASP.NET Core API (/api/buses/{id}/occupancy)
```

## Getting Started

### 1. Environment Setup

```bash
cd ai-engine
python3 -m venv venv
source venv/bin/activate
pip install -r requirements.txt
```

### 2. Running Crowd Analysis

```bash
python -m crowd_analysis.detector
```

### 3. Training the ETA Prediction Model

```bash
python -m ml.eta.train
```

