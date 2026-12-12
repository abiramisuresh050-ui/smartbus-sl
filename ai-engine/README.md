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
│   ├── eta/                     # ETA experiments; the Kandy 654 model is exported to a table the backend reads
│   └── vehicle-risk/            # Exploratory Gradient Boosting driving safety scoring
│
├── models/                      # Checkpoints directory (yolov8n.pt, not committed)
└── requirements.txt             # Python dependencies
```

---

## ⚙️ Prerequisites & Environment Setup

> Step-by-step setup for Windows and macOS, including the phone camera, is in the [Setup Guide](../SETUP.md#8-optional-components). The commands below show both platforms.

### 1. Prerequisites
- **Python**: v3.10 or newer (tested on Python 3.12.3).
- **Virtual Environment**: Recommended to prevent dependency collisions.

### 2. Installation (Windows and macOS, CPU only)
Install PyTorch from the CPU index **first**; the default PyPI build also pulls several GB of CUDA libraries. Download the model weights `yolov8n.pt` (see `models/README.md`) into `ai-engine/models/`.

**Windows (PowerShell)**
```powershell
cd ai-engine
py -3.12 -m venv venv
venv\Scripts\Activate.ps1
pip install torch torchvision --index-url https://download.pytorch.org/whl/cpu
pip install -r requirements.txt
Invoke-WebRequest -Uri https://github.com/ultralytics/assets/releases/download/v8.3.0/yolov8n.pt -OutFile models\yolov8n.pt
```

**macOS (Terminal)**
```bash
cd ai-engine
python3 -m venv venv
source venv/bin/activate
pip install torch torchvision
pip install -r requirements.txt
curl -fL -o models/yolov8n.pt https://github.com/ultralytics/assets/releases/download/v8.3.0/yolov8n.pt
```

The pins in `requirements.txt` were checked on Python 3.12 only; a package may need a slightly different version on your system. If a download times out, re-run with `pip install --timeout 120 --retries 10 ...`. The full walk-through is in the [Setup Guide](../SETUP.md#81-python-environment-needed-for-82-83-and-the-eta-scripts).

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

Windows (PowerShell): `$env:API_KEY = "smartbus-dev-edge-key-change-me"`. macOS (Terminal): `export API_KEY="smartbus-dev-edge-key-change-me"`. Then:

```bash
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
Activate the virtual environment and set `API_KEY` as in section 4 (Windows: `venv\Scripts\Activate.ps1`; macOS: `source venv/bin/activate`). Download the sample clip (Intel IoT DevKit sample-videos, CC BY 4.0) with a browser from
`https://raw.githubusercontent.com/intel-iot-devkit/sample-videos/master/people-detection.mp4`
and save it as `data/raw/intel-sample/people-detection.mp4` (create the folder; it is outside version control). Then, from `ai-engine`:

```bash
python crowd-analysis/main.py --headless --source ../data/raw/intel-sample/people-detection.mp4 --api-url http://localhost:5000/api --bus-id BUS-750-01 --in-direction bottom_to_top --max-frames 596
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

## 🔬 Machine Learning Experiments

The running application never calls Python. The one result that reaches it is the Kandy route 654 ETA model, exported as a lookup table the backend reads (see "Using the model in the application" below). All other live ETAs come from the backend formula `CalculateDynamicEta`; the vehicle-risk script is an exploratory prototype trained on synthetic arrays.

### ETA experiment on simulator data (`ml/eta`)

It asks whether a Random Forest predicts stop-to-stop travel time better than the backend formula.

> **The data is simulator-generated, and the trained model is not used at runtime.** The results show how well each method reproduces the fleet simulator. They are not evidence about real buses or Sri Lankan traffic.

The simulator draws bus speed at random from a range set by the selected scenario. Hour, day, peak flag and occupancy have no effect on speed unless someone changes the scenario, so expect the model to learn little beyond distance.

**1. Collect data.** The route needs stops (`database/seed/seed_data.sql`). Start the backend, then start the fleet simulator from the admin tracking page and leave it running. Rows arrive at about 13 per bus per hour on Route 750 in the `Normal` scenario: 2,000 segments take about 77 hours with the 2 seeded buses, or about 8 hours with 20.

**2. Export, train and compare** (from `ai-engine/`):

Set the connection first (Windows PowerShell: `$env:SMARTBUS_DB_CONNECTION = "..."`; macOS: `export SMARTBUS_DB_CONNECTION="..."`), using this value (replace `<password>`):

`DRIVER={ODBC Driver 18 for SQL Server};SERVER=localhost,1433;DATABASE=SmartBusDb;UID=sa;PWD=<password>;TrustServerCertificate=yes`

```bash
python -m ml.eta.export_segments   # -> ../data/processed/eta_segments.csv
python -m ml.eta.train             # -> ../data/processed/eta_results.csv
```

Without `eta_segments.csv`, `train.py` logs a `SYNTHETIC FALLBACK` warning, trains on made-up data and writes no results file.

**Method**

- A segment runs from arrival at one stop to arrival at the next, so it includes the dwell at the first stop. Times are only as precise as the simulator tick (3 s by default).
- Features: distance, hour and day (Sri Lanka time), peak flag, mean occupancy rate. The `scenario` column is `unknown` because the database does not record it.
- The oldest 80 % of segments train the model and the newest 20 % test it.
- The baseline (`ml/eta/baseline.py`) is a Python port of the backend formula, given the speed reported on arrival and the straight-line distance to the next stop. It answers in whole minutes, as the application does.

### ETA experiment on real data: Kandy route 654

> **These results are for Kandy route 654, not Route 750. The application uses this model for route 654 only (through an exported lookup table); every other route uses the backend formula.**

**Data.** [Bus travel time data](https://www.kaggle.com/datasets/shiveswarranr/bus-travel-time-data) (Kaggle, `shiveswarranr/bus-travel-time-data`). Cite: R. Shiveswarran and U. Thayasivam, ICCT 2023, doi 10.1109/ICCT56969.2023.10075789. Its licence is **"Data files © Original Authors", which is not an open licence**, so the data is not committed to this repository; check reuse terms with the authors. The dataset page also describes route 690, but the download used here contains route 654 only.

**Reproducing the ETA model from scratch**

You only need this to retrain or inspect the model. The app itself runs from the committed lookup table and needs none of it.

1. **Get the data.** Download the Kaggle dataset above and extract these four files into `data/raw/kandy/` (the folder is git-ignored):
   `bus_trips_654.csv`, `bus_running_times_654.csv`, `bus_dwell_times_654.csv`, `bus_stops_and_terminals_654.csv`.
2. **Create a Python 3.12 environment.** The ETA scripts only need numpy, pandas, scikit-learn and joblib, so PyTorch is **not** required for this part. macOS:
   ```bash
   cd ai-engine
   python3 -m venv venv
   source venv/bin/activate
   pip install numpy==2.5.4 pandas==3.1.2 scikit-learn==1.10.0 joblib==1.6.0
   ```
   Windows (PowerShell). A venv made on another operating system cannot be reused, so always create a new one:
   ```powershell
   cd ai-engine
   py -3.12 -m venv venv
   venv\Scripts\activate
   pip install numpy==2.5.4 pandas==3.1.2 scikit-learn==1.10.0 joblib==1.6.0
   ```
   (If you already ran the full installation in section 2, that environment works too.)
3. **Preprocess, train and export** (from `ai-engine/`, with the environment active):
   ```bash
   python -m ml.eta.convert_kandy   # cleans the raw CSVs -> ../data/processed/eta_segments_kandy.csv (200,495 segments)
   python -m ml.eta.train_kandy     # tunes three model families, scores the chosen one on the test set
                                    #   -> ../data/processed/eta_results_kandy.csv
                                    #   -> models/eta_model_kandy.joblib (git-ignored)
   python -m ml.eta.export_table    # -> ../backend/SmartBus.API/EtaModels/eta_table_kandy_654.json (what the app reads)
   ```
   Each step needs the previous one's output. Use the same scikit-learn version for training and export, because a saved model only loads reliably with the version that wrote it. Commit the regenerated JSON if you want the app to use the new model.

**Method**

- A segment's duration is the dwell at its first stop plus the running time. Segments leaving a terminal have no dwell record. Times are local, and distances are the dataset's `length` column.
- Of 203,128 rows, 200,495 are kept. Dropped: 2,449 with missing values, 101 faster than 80 km/h, 60 whose run time disagrees with their timestamps and 23 without a dwell record.
- The data has no passenger occupancy, so it is not a feature. Features: segment, distance, hour, day of week, peak flag.
- Split by date: train Oct 2021 to Feb 2022 (70 %), validation Jul to Sep 2022 (15 %), test Sep to Nov 2022 (15 %). There is no data from March to June 2022.
- Linear Regression, Random Forest and HistGradientBoosting are tuned on validation MAE. Only the chosen one is scored on the test set.

**Results** (test set, minutes; the average segment takes 3.4)

| Method | MAE | RMSE |
| :--- | ---: | ---: |
| Backend formula, timetable only | 1.61 | 2.07 |
| Historical mean per segment and hour | 0.80 | 1.15 |
| HistGradientBoosting (chosen) | 0.71 | 1.08 |

**Using the model in the application**

The chosen model's inputs are the segment, its fixed road length, the hour and the day of week (the peak flag follows from the hour), so it can only ever be asked 15 × 24 × 7 = 2,520 different questions for the Kandy → Digana direction. `ml/eta/export_table.py` asks all of them once and writes the answers to `backend/SmartBus.API/EtaModels/eta_table_kandy_654.json` (16 KB, with the stop names, segment lengths, training period and test MAE). It also checks 200 random entries against the model asked one row at a time. The backend reads that file at start-up, so **no Python server is needed while the app runs**.

- An ETA to a stop is the sum of the table's minutes for the segments between the bus and the stop. The bus's current segment is scaled by the distance it still has to the next stop, and later segments use the hour the bus will reach them in (Sri Lanka time).
- The table is used only when the route in the database has exactly the stops the model was trained on, in the same order. Otherwise, for any other route, a wrong direction, an unexpected stop list, a missing file or any error, the backend uses its formula. The passenger screens show "model ETA" or "timetable ETA".
- After retraining, run `python -m ml.eta.export_table` again and commit the new JSON. The file holds predictions and road lengths, not the dataset's trip records, but it is derived from that dataset, so keep the citation above and check reuse terms with the authors.
- The table is only as good as the experiment: the buses in the demo are simulated, so it shows the integration, not live Kandy traffic.

**Reading the results**

- Most of the gain comes from knowing each segment's usual travel time, not from machine learning.
- The chosen model uses an absolute-error loss, which suits MAE. On validation, a plain historical **median** scores 0.776 against the model's 0.772, a negligible difference. This check was made after model selection and is not in the results file.
- **The formula comparison is limited.** The data has no live speed, so the formula runs without its live-speed blend and predicts the same time for every segment in a direction. This does not measure how well the running application predicts arrivals.
