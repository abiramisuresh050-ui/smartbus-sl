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
├── models/                      # Checkpoints directory (yolov8n.pt, not committed)
└── requirements.txt             # Python dependencies
```

---

## ⚙️ Prerequisites & Environment Setup

### 1. Prerequisites
- **Python**: v3.10 or newer (tested on Python 3.12.3).
- **Virtual Environment**: Recommended to prevent dependency collisions.

### 2. Installation (Linux, CPU only)
Install PyTorch from the CPU index **first**; the default PyPI build also pulls several GB of CUDA libraries.

```bash
cd ai-engine
python3 -m venv venv
source venv/bin/activate
pip install torch==2.15.0 torchvision==0.29.2 --index-url https://download.pytorch.org/whl/cpu
pip install -r requirements.txt

# Model weights (see models/README.md)
curl -fL -o models/yolov8n.pt https://github.com/ultralytics/assets/releases/download/v8.3.0/yolov8n.pt
```

If a download times out, re-run with `pip install --timeout 120 --retries 10 ...`.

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
| `API_KEY` | `None` | Edge device key sent as the `X-API-KEY` header. **Required**: the backend rejects telemetry without it (HTTP 401). |

### 4. Edge Device API Key (`API_KEY`)

The backend only accepts occupancy and GPS telemetry (`POST /api/buses/{id}/occupancy`, `/location`, `/reset-occupancy`) from devices that send the shared key in the `X-API-KEY` header. `BackendApiClient` adds this header automatically when `API_KEY` is set.

`API_KEY` must match the backend value `EdgeDevices:ApiKey` (or the `EDGE_API_KEY` environment variable). The development value is in `backend/SmartBus.API/appsettings.Development.json`:

```bash
export API_KEY="smartbus-dev-edge-key-change-me"
python crowd-analysis/main.py --headless
```

If `API_KEY` is missing or wrong, every telemetry call returns `401 Unauthorized` and the dashboard will not show live occupancy.

---

## 📱 Android IP Webcam Hardware Setup

To test with a physical mobile camera:
1. Install **IP Webcam** (by Pavel Khlebovich) from the Google Play Store onto an Android smartphone.
2. Connect the smartphone to the same local Wi-Fi network as your development workstation.
3. Open IP Webcam and scroll to the bottom $\rightarrow$ tap **Start server**.
4. Note the displayed URL (e.g., `http://192.168.1.50:8080`).
5. Run the edge pipeline with the IP Webcam URL:
   ```bash
   python crowd-analysis/main.py --ip-webcam http://192.168.1.50:8080
   ```
   *The pipeline ingests the live `/video` MJPEG feed for person counting while periodically polling `/sensors.json` to extract GNSS coordinates, speed, battery percentage, and ambient lux.*

---

## 🚀 Running Edge Processing

### 1. Run the Counter

`main.py` is the entry point. It takes the source, API URL, bus ID and line settings as command-line flags (`--help` lists them); these override `VIDEO_SOURCE`, `IP_WEBCAM_URL`, `BACKEND_API_URL` and `BUS_ID`. `API_KEY` is read from the environment.

Start the backend in one terminal, from the repository root:
```bash
dotnet run --project backend/SmartBus.API --launch-profile http
```

Then run the counter headless on a video file, in a second terminal:
```bash
cd ai-engine
source venv/bin/activate
export API_KEY="smartbus-dev-edge-key-change-me"

# Sample clip (Intel IoT DevKit sample-videos, CC BY 4.0), saved outside version control
mkdir -p ../data/raw/intel-sample
curl -fL -o ../data/raw/intel-sample/people-detection.mp4 \
  https://raw.githubusercontent.com/intel-iot-devkit/sample-videos/master/people-detection.mp4

python crowd-analysis/main.py --headless \
  --source ../data/raw/intel-sample/people-detection.mp4 \
  --api-url http://localhost:5000/api --bus-id BUS-750-01 \
  --in-direction bottom_to_top --max-frames 596
```

`--max-frames 596` is the length of this clip. Without it a video file rewinds and keeps counting.

Other sources: `--source 0` (USB webcam), or no `--source` for the synthetic mock stream.

If the log shows a `SYNTHETIC MODE` banner, the model did not load and **no real detection is running**. A video source that cannot be opened also falls back to a mock stream with invented passengers (`Could not open source ... Falling back to synthetic stream`), so check the path.

### Measured Performance

| Item | Value |
| :--- | :--- |
| Machine | Intel Core i3-1115G4 (4 threads), CPU only |
| Model and input | YOLOv8n, 768x432 video |
| Steady throughput | about 14 FPS |
| Whole run, including warm-up | 596 frames in 48 s (about 12 FPS) |
| Peak memory | about 440 MB |
| Count on the sample clip | 7 IN, 0 OUT (7 people walk across the line) |

Measured on 2026-12-11 with the local backend running on the same laptop. This is one short, uncrowded clip, not an accuracy evaluation.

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
Ran 18 tests in 1.389s
OK
```

---

## 🔬 Note on Machine Learning Prototypes

The scripts in `ai-engine/ml/` (Random Forest segment ETA regression and Gradient Boosting vehicle risk scoring) represent exploratory prototypes trained on synthetic arrays. In the implemented SmartBus SL system, live arrival calculations and route ETAs are computed deterministically by the ASP.NET Core backend based on corridor segment travel durations and real-time schedule tracking.
