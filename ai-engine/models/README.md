# Machine Learning & Deep Learning Models Directory

> **Important**: Trained model checkpoints, weights (`.pt`, `.onnx`), and serialized pipelines (`.pkl`, `.joblib`) are excluded from version control via `.gitignore` to maintain a clean repository history.

## Obtaining Pretrained Weights

### 1. YOLOv8 Pretrained Weights (Crowd Analysis)
The crowd-analysis module uses `models/yolov8n.pt` (about 6.5 MB, from Ultralytics, AGPL-3.0). Download it once, from the `ai-engine` directory:

Download <https://github.com/ultralytics/assets/releases/download/v8.3.0/yolov8n.pt> with your browser and save it as `ai-engine/models/yolov8n.pt`. Or by command:

```powershell
# Windows (PowerShell)
Invoke-WebRequest -Uri https://github.com/ultralytics/assets/releases/download/v8.3.0/yolov8n.pt -OutFile models\yolov8n.pt
Get-FileHash models\yolov8n.pt -Algorithm SHA256
```
```bash
# macOS (Terminal)
curl -fL -o models/yolov8n.pt https://github.com/ultralytics/assets/releases/download/v8.3.0/yolov8n.pt
shasum -a 256 models/yolov8n.pt
```

The SHA-256 of the correct file is `f59b3d833e2ff32e194b5bb8e08d211dc7c5bdf144b90d2c8412c47ccfc83b36`.

The path is resolved from the `ai-engine` directory, so the engine can be started from anywhere. Set `YOLO_MODEL_PATH` to use other weights. If the file is missing, Ultralytics tries to download it; if the model cannot be loaded, the detector logs a `SYNTHETIC MODE` warning banner and detects nothing in real video.

### 2. ETA Prediction Model
Train and serialize the Random Forest ETA regressor pipeline by running:

```bash
cd ai-engine
python -m ml.eta.train
```

The resulting model pipeline will be saved here as `models/eta_model.joblib`.

### 3. Vehicle Risk Assessment Model
Train and serialize the vehicle risk assessment model:

```bash
cd ai-engine
python -m ml.vehicle_risk.train
```

The resulting model will be saved here as `models/vehicle_risk_model.joblib`.

