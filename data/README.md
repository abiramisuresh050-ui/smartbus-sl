# Data Directory

This directory manages dataset storage, preprocessing intermediates, and test fixture samples for the SmartBus SL system.

## Directory Structure

- **`raw/`**: Raw collected datasets (e.g., GPS track recordings, video clips, raw CCTV captures).
  > **Notice**: Large binaries and sensitive transit recordings in `raw/` are **ignored** by `.gitignore` and should never be committed to git.
- **`processed/`**: Cleaned, normalized, and preprocessed feature matrices ready for ML training. Ignored by `.gitignore`.
- **`sample/`**: Small, anonymized test fixtures (e.g. `sample_bus_locations.csv`, `sample_occupancy.json`) committed for testing and quick local evaluation by examiners.

