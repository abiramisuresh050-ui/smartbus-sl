"""
Offline ETA experiment on the Kandy route 654 data: picks a model on a validation
set, compares it with two baselines on a test set and saves it. The application does
not load the saved model; it reads the lookup table written by ml.eta.export_table.

Usage (from ai-engine/):
    python -m ml.eta.convert_kandy
    python -m ml.eta.train_kandy
"""
import sys
from pathlib import Path

import joblib
import pandas as pd
from sklearn.compose import ColumnTransformer
from sklearn.ensemble import HistGradientBoostingRegressor, RandomForestRegressor
from sklearn.linear_model import LinearRegression
from sklearn.metrics import mean_absolute_error, root_mean_squared_error
from sklearn.model_selection import ParameterGrid
from sklearn.pipeline import make_pipeline
from sklearn.preprocessing import OneHotEncoder

from ml.eta.baseline import calculate_dynamic_eta
from ml.eta.convert_kandy import OUTPUT_PATH as SEGMENTS_PATH

RESULTS_PATH = SEGMENTS_PATH.with_name("eta_results_kandy.csv")
MODEL_PATH = Path(__file__).resolve().parents[2] / "models" / "eta_model_kandy.joblib"

# Segment numbers differ between the two directions, so they also encode direction
FEATURES = ["segment", "distance_km", "hour", "day_of_week", "is_peak"]
TARGET = "duration_min"


def split_by_date(df: pd.DataFrame):
    """Oldest 70 % train, next 15 % validation, newest 15 % test, in whole days."""
    date = df["start_time"].dt.normalize()
    ordered = date.sort_values()
    validation_from = ordered.iloc[int(len(df) * 0.70)]
    test_from = ordered.iloc[int(len(df) * 0.85)]
    return (df[date < validation_from],
            df[(date >= validation_from) & (date < test_from)],
            df[date >= test_from])


def candidates():
    """(family, parameters, unfitted model) for every setting to try."""
    one_hot = ColumnTransformer(
        [("categories", OneHotEncoder(handle_unknown="ignore", sparse_output=False),
          ["segment", "hour", "day_of_week"])],
        remainder="passthrough")
    yield "linear_regression", {}, make_pipeline(one_hot, LinearRegression())

    for params in ParameterGrid({"max_depth": [10, 16], "min_samples_leaf": [20, 100]}):
        yield "random_forest", params, RandomForestRegressor(
            n_estimators=100, n_jobs=-1, random_state=42, **params)

    for params in ParameterGrid({"loss": ["squared_error", "absolute_error"],
                                 "learning_rate": [0.05, 0.1],
                                 "max_leaf_nodes": [31, 63]}):
        yield "hist_gradient_boosting", params, HistGradientBoostingRegressor(
            max_iter=300, early_stopping=False, categorical_features=["segment"],
            random_state=42, **params)


def formula_baseline(train: pd.DataFrame):
    """
    The backend formula with no live speed or distance. Stop count and route duration
    per direction come from the training data.
    """
    inputs = {}
    for direction, rows in train.groupby("direction"):
        segments = rows["segment"].nunique()
        trips = rows.groupby(["trip_id", rows["start_time"].dt.date])[TARGET].agg(["size", "sum"])
        duration = round(trips.loc[trips["size"] == segments, "sum"].median())
        total_stops = segments + 1  # terminals count as stops, as in the Stops table
        inputs[direction] = (total_stops, duration)
        print(f"Formula inputs, direction {direction}: {total_stops} stops, {duration} min")

    eta = {d: calculate_dynamic_eta(0, 1, stops, duration) for d, (stops, duration) in inputs.items()}
    return lambda data: data["direction"].map(eta)


def historical_mean_baseline(train: pd.DataFrame):
    """Mean training duration per segment and hour, or per segment for an unseen hour."""
    by_hour = train.groupby(["segment", "hour"])[TARGET].mean()
    by_segment = train.groupby("segment")[TARGET].mean()

    def predict(data):
        values = by_hour.reindex(pd.MultiIndex.from_frame(data[["segment", "hour"]])).to_numpy()
        return pd.Series(values, index=data.index).fillna(data["segment"].map(by_segment))

    return predict


def errors(prefix: str, data: pd.DataFrame, predicted) -> dict:
    return {
        f"{prefix}_mae_min": round(mean_absolute_error(data[TARGET], predicted), 3),
        f"{prefix}_rmse_min": round(root_mean_squared_error(data[TARGET], predicted), 3),
    }


def main():
    if not SEGMENTS_PATH.exists():
        sys.exit(f"{SEGMENTS_PATH} not found. Run: python -m ml.eta.convert_kandy")

    df = pd.read_csv(SEGMENTS_PATH, parse_dates=["start_time"])
    train, validation, test = split_by_date(df)
    for name, part in (("train", train), ("validation", validation), ("test", test)):
        print(f"{name:<10} {len(part):>6} rows ({len(part) / len(df):.0%}), "
              f"{part['start_time'].min():%Y-%m-%d} to {part['start_time'].max():%Y-%m-%d}")

    # Best setting per model family, judged by validation MAE only
    best = {}
    for family, params, model in candidates():
        model.fit(train[FEATURES], train[TARGET])
        scores = errors("validation", validation, model.predict(validation[FEATURES]))
        print(f"  {family} {params}: validation MAE {scores['validation_mae_min']}")
        if family not in best or scores["validation_mae_min"] < best[family][0]["validation_mae_min"]:
            best[family] = (scores, params, model)

    chosen = min(best, key=lambda family: best[family][0]["validation_mae_min"])
    print(f"Chosen on validation: {chosen} {best[chosen][1]}")

    rows = []
    for name, predict in (("baseline_formula", formula_baseline(train)),
                          ("baseline_historical_mean", historical_mean_baseline(train))):
        rows.append({"method": name,
                     **errors("validation", validation, predict(validation)),
                     **errors("test", test, predict(test))})
    for family, (scores, _, model) in best.items():
        row = {"method": family, **scores}
        if family == chosen:  # only the chosen model ever sees the test set
            row.update(errors("test", test, model.predict(test[FEATURES])))
        rows.append(row)

    results = pd.DataFrame(rows)
    results["selected"] = results["method"] == chosen
    results.to_csv(RESULTS_PATH, index=False)
    print(f"\n{results.to_string(index=False, na_rep='-')}\n\nSaved to {RESULTS_PATH}")

    joblib.dump(best[chosen][2], MODEL_PATH)
    print(f"Model saved to {MODEL_PATH}")


if __name__ == "__main__":
    main()
