#!/usr/bin/env python3
"""Serve Builds/WebGL on localhost with the MIME types Unity WebGL needs."""
from __future__ import annotations

import functools
import http.server
import pathlib
import socketserver
import sys
import threading
import webbrowser


ROOT = pathlib.Path(__file__).resolve().parent.parent
WEB_ROOT = ROOT / "Builds" / "WebGL"


class Handler(http.server.SimpleHTTPRequestHandler):
    extensions_map = {
        **http.server.SimpleHTTPRequestHandler.extensions_map,
        ".wasm": "application/wasm",
        ".js": "application/javascript",
        ".mjs": "application/javascript",
        ".json": "application/json",
        ".gz": "application/octet-stream",
        ".br": "application/octet-stream",
        ".data": "application/octet-stream",
    }

    def end_headers(self) -> None:
        # A local rebuild should show up without stale cache entries.
        self.send_header("Cache-Control", "no-store, max-age=0")
        super().end_headers()


class Server(socketserver.ThreadingMixIn, http.server.HTTPServer):
    daemon_threads = True
    allow_reuse_address = True


def main() -> int:
    if not (WEB_ROOT / "index.html").exists():
        print(f"WebGL build not found at {WEB_ROOT / 'index.html'}", file=sys.stderr)
        print("Build it first with Tools/Emberwatch > Build WebGL in Unity.", file=sys.stderr)
        return 1

    open_browser = "--no-browser" not in sys.argv
    httpd = None
    port = 8765
    for candidate in range(8765, 8795):
        try:
            httpd = Server(("127.0.0.1", candidate), functools.partial(Handler, directory=str(WEB_ROOT)))
            port = candidate
            break
        except OSError:
            continue

    if httpd is None:
        print("No free local port found in 8765-8794.", file=sys.stderr)
        return 1

    url = f"http://127.0.0.1:{port}/"
    print(f"Emberwatch WebGL: {url}")
    print("Keep this window open while playing. Press Ctrl+C to stop.")
    if open_browser:
        threading.Timer(0.8, lambda: webbrowser.open(url)).start()

    try:
        httpd.serve_forever()
    except KeyboardInterrupt:
        print("\nStopped.")
    finally:
        httpd.server_close()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
