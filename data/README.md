# Data Directory

This directory manages dataset storage, preprocessing intermediates, and test fixture samples for the SmartBus SL system.

## Directory Structure

- **`raw/`**: Raw collected datasets (e.g., GPS track recordings, video clips, raw CCTV captures).
  > **Notice**: Large binaries and sensitive transit recordings in `raw/` are **ignored** by `.gitignore` and should never be committed to git.
- **`processed/`**: Cleaned, normalized, and preprocessed feature matrices ready for ML training. Ignored by `.gitignore`.
- **Kandy route 654 dataset** (`raw/kandy/`, not committed; its licence is "© Original Authors"): `bus_trips_654.csv`, `bus_running_times_654.csv`, `bus_dwell_times_654.csv` and `bus_stops_and_terminals_654.csv`. Used by the ETA experiment (`processed/eta_*_kandy.csv` are generated from it) and by `database/seed/seed_route_654.py`. Download link and steps: [`ai-engine/README.md`](../ai-engine/README.md#eta-experiment-on-real-data-kandy-route-654).
- **`sample/`**: Small, anonymized test fixtures (e.g. `sample_bus_locations.csv`, `sample_occupancy.json`) committed for testing and quick local evaluation by examiners.

