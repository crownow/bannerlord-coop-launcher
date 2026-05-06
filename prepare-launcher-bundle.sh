#!/bin/bash
set -e
cd "$(cd "$(dirname "$0")" && pwd)"
./build-standalone-launcher.sh
python3 tools/prepare_bundle.py
