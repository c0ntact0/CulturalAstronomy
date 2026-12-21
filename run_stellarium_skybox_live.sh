#!/bin/bash

set -e

# Determine the Unity project directory
PROJECT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

# Stellarium executable
STELLARIUM_BIN="/Applications/Stellarium.app/Contents/MacOS/stellarium"

# Skybox output directory
export STEL_SKYBOX_DIR="$PROJECT_DIR/Assets/StreamingAssets/SkyBoxes/live"

# Validate Unity project
if [[ ! -d "$PROJECT_DIR/ProjectSettings" ]]; then
    echo "ERROR: Unity project directory not found."
    exit 1
fi

# Validate Stellarium executable
if [[ ! -x "$STELLARIUM_BIN" ]]; then
    echo "ERROR: Stellarium executable not found."
    exit 1
fi

# Ensure output directory exists
mkdir -p "$STEL_SKYBOX_DIR"

echo "Unity project: $PROJECT_DIR"
echo "Stellarium executable: $STELLARIUM_BIN"
echo "Skybox output: $STEL_SKYBOX_DIR"

# Launch Stellarium
exec "$STELLARIUM_BIN"