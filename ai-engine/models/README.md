# Machine Learning & Deep Learning Models Directory

> **Important**: Trained model checkpoints, weights (`.pt`, `.onnx`), and serialized pipelines (`.pkl`, `.joblib`) are excluded from version control via `.gitignore` to maintain a clean repository history.

## Obtaining Pretrained Weights

### 1. YOLOv8 Pretrained Weights (Crowd Analysis)
The crowd-analysis module utilizes pretrained YOLOv8 models (e.g. `yolov8n.pt` or `yolov8s.pt`) from Ultralytics. The Ultralytics package automatically downloads these weights to this directory upon first execution:

```python
from ultralytics import YOLO

# Automatically downloads 'yolov8n.pt' if not present locally
model = YOLO('models/yolov8n.pt')
```

Alternatively, you can manually download weights using `curl` or `wget`:

```bash
cd ai-engine/models
curl -L -O https://github.com/ultralytics/assets/releases/download/v8.2.0/yolov8n.pt
```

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

