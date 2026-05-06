#!/bin/bash
set -e
cd "$(cd "$(dirname "$0")" && pwd)/server"
python3 src/server.py
