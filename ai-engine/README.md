# SmartBus SL - Edge Computer Vision & Hardware Ingestion Engine

The Python edge computing subsystem responsible for on-vehicle video stream ingestion, human silhouette detection, persistent commuter tracking, virtual line-crossing passenger counting, and Android IP Webcam hardware telemetry.

---

## 🏛️ Edge Vision Pipeline Architecture

```text
Android IP Webcam / CCTV / USB ──> OpenCV Stream
                                        │
                                        ▼
                   Pre-trained YOLOv8 Nano (COCO Class 0: Person)
                                        │
                                        ▼
                     ByteTrack Multi-Object Tracker (IoU Association)
                                        │
                                        ▼
               Virtual Line Crossing Counter (Normalized Doorway Threshold)
                   ├── 15px Stationary Displacement Loitering Filter
                   ├── 0 to Max Capacity Boundary Clamping
                   └── 3% Hysteresis Crowd Level Categorization (Low, Moderate, Crowded)
                                        │
                                        ▼
                BackendApiClient (HTTP POST /api/buses/{id}/occupancy)
```

---

## 📁 Subsystem Directory Structure

```text
ai-engine/
├── crowd-analysis/              # Edge vision & person counting pipeline
│   ├── detector.py              # Pre-trained YOLOv8 nano person detector (synthetic fallback)
│   ├── tracker.py               # ByteTrack tracker with IoU association & track pruning
│   ├── counter.py               # Doorway line-crossing counter, clamping & hysteresis logic
│   ├── ip_webcam.py             # Android IP Webcam client (RTSP/MJPEG & JSON sensor telemetry)
│   ├── camera.py                # Multi-source stream capture loop with auto-reconnection
│   ├── evaluate_accuracy.py     # Deterministic ground-truth benchmark validation script
│   └── config.py                # Door coordinates, confidence thresholds, and API URLs
│
├── api-client/                  # HTTP client integration
│   └── backend_client.py        # Dispatches occupancy and GPS payloads to ASP.NET Core API
│
├── tests/                       # Unit test suites (Python unittest)
│   ├── test_crowd_analysis.py   # Tests tracking math, loitering rejection, and hysteresis
│   └── test_ip_webcam.py        # Tests URL normalization, sensor payload parsing, and timeouts
│
├── ml/                          # Research & prototype ML modules (Experimental / Decoupled)
│   ├── eta/                     # Exploratory Random Forest ETA regression on synthetic data
│   └── vehicle-risk/            # Exploratory Gradient Boosting driving safety scoring
│
├── models/                      # Checkpoints directory (yolov8n.pt downloaded automatically)
└── requirements.txt             # Python dependencies
```

---

## ⚙️ Prerequisites & Environment Setup

### 1. Prerequisites
- **Python**: v3.10 or newer (tested on Python 3.12.3).
- **Virtual Environment**: Recommended to prevent dependency collisions.

### 2. Installation
```bash
cd ai-engine
python3 -m venv venv
source venv/bin/activate
pip install -r requirements.txt
```

### 3. Key Configuration Parameters (`crowd-analysis/config.py`)

Settings can be customized via environment variables or `.env`:

| Variable | Default Value | Description |
| :--- | :--- | :--- |
| `VIDEO_SOURCE` | `"0"` | Stream source: `"0"` (USB webcam), video file path, RTSP URL, or `"mock"` (synthetic stream). |
| `IP_WEBCAM_URL` | `None` | Android IP Webcam endpoint (e.g. `http://192.168.1.50:8080`). |
| `CONFIDENCE_THRESHOLD` | `0.45` | YOLOv8 person detection confidence filter (0.0 to 1.0). |
| `LINE_Y` | `0.5` | Normalized doorway line position across frame height (0.0 = top, 1.0 = bottom). |
| `MIN_DISPLACEMENT_PX` | `15.0` | Minimum vertical movement required to register a boarding/alighting event. |
| `BUS_CAPACITY` | `54` | Licensed vehicle seating capacity. |
| `MAX_CAPACITY` | `69` | Maximum legal vehicle capacity including standees. |
| `HYSTERESIS_PERCENT` | `3.0` | Classification buffer preventing rapid UI badge flickering at boundaries. |
| `BACKEND_API_URL` | `http://localhost:5000/api` | Target ASP.NET Core Web API endpoint base URL. |

---

## 📱 Android IP Webcam Hardware Setup

To test with a physical mobile camera:
1. Install **IP Webcam** (by Pavel Khlebovich) from the Google Play Store onto an Android smartphone.
2. Connect the smartphone to the same local Wi-Fi network as your development workstation.
3. Open IP Webcam and scroll to the bottom $\rightarrow$ tap **Start server**.
4. Note the displayed URL (e.g., `http://192.168.1.50:8080`).
5. Run the edge pipeline with the IP Webcam URL:
   ```bash
   export IP_WEBCAM_URL="http://192.168.1.50:8080"
   python crowd-analysis/camera.py
   ```
   *The pipeline ingests the live `/video` MJPEG feed for person counting while periodically polling `/sensors.json` to extract GNSS coordinates, speed, battery percentage, and ambient lux.*

---

## 🚀 Running Edge Processing

### 1. Launch Camera Capture Loop
```bash
cd ai-engine
source venv/bin/activate
python crowd-analysis/camera.py
```
*(If no physical camera is connected, the engine seamlessly launches in synthetic test mode, generating deterministic commuter passage frames without errors).*

### 2. Run Ground-Truth Accuracy Benchmark
Validate line-crossing accuracy against 6 deterministic transit passage scenarios (single boarding, single alighting, simultaneous bi-directional crossing, group boarding, doorway loitering, and retreat turnbacks):

```bash
python crowd-analysis/evaluate_accuracy.py
```

**Benchmark Output:**
```text
==================================================================================
 SmartBus SL - Edge Vision Line-Crossing Accuracy Benchmark
 Academic Verification & Ground-Truth Test Protocol
==================================================================================
Scenario                           | GT In Pred  | GT Out Pred  | Acc %   | FPS   
----------------------------------------------------------------------------------
Single Passenger Entry (IN)        | 1     1     | 0      0     | 100.0% | 124460
Single Passenger Exit (OUT)        | 0     0     | 1      1     | 100.0% | 178862
Simultaneous Entry & Exit          | 1     1     | 1      1     | 100.0% | 106346
Sequential Group Boarding (3 Pax)  | 3     3     | 0      0     | 100.0% | 120699
Doorway Loitering (No Crossing)    | 0     0     | 0      0     | 100.0% | 186138
Approaching & Turnback (Retreat)   | 0     0     | 0      0     | 100.0% | 169948
----------------------------------------------------------------------------------
Overall Accuracy:   100.0% | Mean Average MAE: 0.00 pax | Precision: 1.0 | Recall: 1.0
==================================================================================
```

---

## 🧪 Automated Unit Testing

Run the Python unit test suite verifying ByteTrack IoU calculations, track continuity, loitering rejection, boundary clamping, and IP Webcam URL normalization:

```bash
python3 -m unittest discover -s tests -p "test_*.py" -v
```

**Execution Output:**
```text
Ran 17 tests in 0.077s
OK
```

---

## 🔬 Note on Machine Learning Prototypes

The scripts in `ai-engine/ml/` (Random Forest segment ETA regression and Gradient Boosting vehicle risk scoring) represent exploratory prototypes trained on synthetic arrays. In the implemented SmartBus SL system, live arrival calculations and route ETAs are computed deterministically by the ASP.NET Core backend based on corridor segment travel durations and real-time schedule tracking.
