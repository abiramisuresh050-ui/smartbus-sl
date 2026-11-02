"""
Academic Evaluation and Counting Accuracy Benchmark Script for SmartBus SL.
Validates the Edge Vision line-crossing engine against ground-truth passenger counts
across transit scenarios: single entry/exit, simultaneous crossings, group boarding,
doorway loitering, and turnbacks. Outputs Precision, Recall, MAE, and FPS metrics.
"""
import time
import sys
import os
from typing import List, Dict, Any

current_dir = os.path.dirname(os.path.abspath(__file__))
parent_dir = os.path.dirname(current_dir)
if parent_dir not in sys.path:
    sys.path.insert(0, parent_dir)

from crowd_analysis.counter import LineCrossingCounter
from crowd_analysis.tracker import ByteTrackWrapper


def run_scenario(
    name: str,
    frames_detections: List[List[Dict[str, Any]]],
    ground_truth_in: int,
    ground_truth_out: int,
    frame_h: int = 480
) -> Dict[str, Any]:
    """Runs a sequence of frame detections through tracker and counter, measuring accuracy."""
    tracker = ByteTrackWrapper(track_thresh=0.4, match_thresh=0.3)
    counter = LineCrossingCounter(line_y=0.5, total_capacity=54, min_displacement_px=10.0)

    start_time = time.time()
    for dets in frames_detections:
        tracks = tracker.update(dets, frame_shape=(frame_h, 640))
        counter.update(tracks, frame_h)

    elapsed = max(0.0001, time.time() - start_time)
    fps = len(frames_detections) / elapsed

    pred_in = counter.in_count
    pred_out = counter.out_count

    err_in = abs(pred_in - ground_truth_in)
    err_out = abs(pred_out - ground_truth_out)

    tp_in = min(pred_in, ground_truth_in)
    fp_in = max(0, pred_in - ground_truth_in)
    fn_in = max(0, ground_truth_in - pred_in)

    tp_out = min(pred_out, ground_truth_out)
    fp_out = max(0, pred_out - ground_truth_out)
    fn_out = max(0, ground_truth_out - pred_out)

    precision_in = tp_in / (tp_in + fp_in) if (tp_in + fp_in) > 0 else 1.0
    recall_in = tp_in / (tp_in + fn_in) if (tp_in + fn_in) > 0 else 1.0

    precision_out = tp_out / (tp_out + fp_out) if (tp_out + fp_out) > 0 else 1.0
    recall_out = tp_out / (tp_out + fn_out) if (tp_out + fn_out) > 0 else 1.0

    return {
        "scenario": name,
        "frames": len(frames_detections),
        "gt_in": ground_truth_in,
        "pred_in": pred_in,
        "gt_out": ground_truth_out,
        "pred_out": pred_out,
        "mae_in": err_in,
        "mae_out": err_out,
        "accuracy_percent": round(100.0 * (1.0 - (err_in + err_out) / max(1, ground_truth_in + ground_truth_out)), 1),
        "precision": round((precision_in + precision_out) / 2.0, 3),
        "recall": round((recall_in + recall_out) / 2.0, 3),
        "fps": round(fps, 1)
    }


def generate_benchmark_scenarios() -> List[Dict[str, Any]]:
    """Builds synthetic multi-frame doorway passage trajectories for academic evaluation."""
    scenarios = []

    # Scenario 1: Single passenger clean boarding (IN)
    s1_frames = []
    for step in range(20):
        cy = 140 + (step * 10)  # 140 to 330 (crosses 240)
        s1_frames.append([{"bbox": [300, cy - 50, 340, cy + 50], "conf": 0.95}])
    scenarios.append(("Single Passenger Entry (IN)", s1_frames, 1, 0))

    # Scenario 2: Single passenger clean alighting (OUT)
    s2_frames = []
    for step in range(20):
        cy = 330 - (step * 10)  # 330 to 140 (crosses 240)
        s2_frames.append([{"bbox": [300, cy - 50, 340, cy + 50], "conf": 0.92}])
    scenarios.append(("Single Passenger Exit (OUT)", s2_frames, 0, 1))

    # Scenario 3: Two commuters crossing simultaneously (1 IN, 1 OUT)
    s3_frames = []
    for step in range(25):
        cy_in = 120 + (step * 10)
        cy_out = 350 - (step * 10)
        s3_frames.append([
            {"bbox": [200, cy_in - 50, 240, cy_in + 50], "conf": 0.94},
            {"bbox": [400, cy_out - 50, 440, cy_out + 50], "conf": 0.91}
        ])
    scenarios.append(("Simultaneous Entry & Exit", s3_frames, 1, 1))

    # Scenario 4: Group of 3 commuters boarding in sequence
    s4_frames = []
    for step in range(60):
        dets = []
        # Person A (starts step 0)
        if step < 25:
            cy_a = 120 + (step * 9)
            dets.append({"bbox": [310, cy_a - 45, 350, cy_a + 45], "conf": 0.93})
        # Person B (starts step 15)
        if 15 <= step < 40:
            cy_b = 120 + ((step - 15) * 9)
            dets.append({"bbox": [320, cy_b - 45, 360, cy_b + 45], "conf": 0.90})
        # Person C (starts step 30)
        if 30 <= step < 55:
            cy_c = 120 + ((step - 30) * 9)
            dets.append({"bbox": [305, cy_c - 45, 345, cy_c + 45], "conf": 0.92})
        s4_frames.append(dets)
    scenarios.append(("Sequential Group Boarding (3 Pax)", s4_frames, 3, 0))

    # Scenario 5: Doorway Loiterer (moves side-to-side without crossing)
    s5_frames = []
    for step in range(30):
        cx = 250 + (step % 5) * 4
        cy = 210 + (step % 2) * 2  # stays at y ~ 212, never crosses y=240
        s5_frames.append([{"bbox": [cx - 30, cy - 50, cx + 30, cy + 50], "conf": 0.88}])
    scenarios.append(("Doorway Loitering (No Crossing)", s5_frames, 0, 0))

    # Scenario 6: Turnback Commuter (approaches line then retreats)
    s6_frames = []
    for step in range(25):
        # Moves down from 150 to 230, then retreats back to 150 (never passes 240)
        cy = 150 + (step * 7) if step < 12 else 234 - ((step - 12) * 7)
        s6_frames.append([{"bbox": [310, cy - 45, 350, cy + 45], "conf": 0.89}])
    scenarios.append(("Approaching & Turnback (Retreat)", s6_frames, 0, 0))

    return scenarios


def main():
    print("=" * 82)
    print(" SmartBus SL - Edge Vision Line-Crossing Accuracy Benchmark")
    print(" Academic Verification & Ground-Truth Test Protocol")
    print("=" * 82)

    scenarios = generate_benchmark_scenarios()
    results = []

    print(f"\n{'Scenario':<34} | {'GT In':<5} {'Pred':<5} | {'GT Out':<6} {'Pred':<5} | {'Acc %':<7} | {'FPS':<6}")
    print("-" * 82)

    total_gt = 0
    total_pred = 0
    total_mae = 0

    for name, frames, gt_in, gt_out in scenarios:
        res = run_scenario(name, frames, gt_in, gt_out)
        results.append(res)
        total_gt += (gt_in + gt_out)
        total_pred += (res["pred_in"] + res["pred_out"])
        total_mae += (res["mae_in"] + res["mae_out"])

        print(
            f"{res['scenario']:<34} | "
            f"{res['gt_in']:<5} {res['pred_in']:<5} | "
            f"{res['gt_out']:<6} {res['pred_out']:<5} | "
            f"{res['accuracy_percent']:>5.1f}% | "
            f"{res['fps']:>5.0f}"
        )

    print("-" * 82)
    overall_acc = round(100.0 * (1.0 - total_mae / max(1, total_gt)), 1)
    avg_precision = round(sum(r["precision"] for r in results) / len(results), 3)
    avg_recall = round(sum(r["recall"] for r in results) / len(results), 3)

    print(f"Overall Accuracy:   {overall_acc}%")
    print(f"Mean Average MAE:   {total_mae / len(results):.2f} passengers")
    print(f"Macro Precision:    {avg_precision}")
    print(f"Macro Recall:       {avg_recall}")
    print("=" * 82)


if __name__ == "__main__":
    main()

