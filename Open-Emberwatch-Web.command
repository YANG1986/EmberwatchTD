#!/bin/bash
# Serves Builds/WebGL on localhost and opens the default browser.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")" && pwd)"
exec python3 "$ROOT/Tools/serve_webgl.py" "$@"
