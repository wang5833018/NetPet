#!/usr/bin/env python3
"""Minimal zero-dependency stdio MCP server exposing NetPet --status --json."""

import json
import os
import shutil
import subprocess
import sys

SERVER_INFO = {"name": "netpet-ip-guard", "version": "1.0.0"}
TOOL_DEF = {
    "name": "netpet_check_status",
    "description": (
        "Check live Windows egress IP, TUN/system proxy guard level, "
        "geo-fence alerts, and custom split-tunnel endpoint health via NetPet."
    ),
    "inputSchema": {
        "type": "object",
        "properties": {},
        "additionalProperties": False,
    },
}


def find_netpet_exe():
    env_path = os.environ.get("NETPET_EXE", "").strip()
    if env_path and os.path.isfile(env_path):
        return env_path

    which_path = shutil.which("NetPet.exe") or shutil.which("netpet")
    if which_path:
        return which_path

    here = os.path.dirname(os.path.abspath(__file__))
    candidates = [
        os.path.abspath(os.path.join(here, "..", "..", "dist", "NetPet.exe")),
        os.path.abspath(os.path.join(os.getcwd(), "dist", "NetPet.exe")),
        os.path.abspath(os.path.join(os.getcwd(), "NetPet.exe")),
    ]
    for path in candidates:
        if os.path.isfile(path):
            return path
    return None


def run_netpet_status():
    exe = find_netpet_exe()
    if not exe:
        return {
            "isError": True,
            "content": [{
                "type": "text",
                "text": "NetPet.exe not found. Set NETPET_EXE or run build.ps1 first.",
            }],
        }

    proc = subprocess.run(
        [exe, "--status", "--json"],
        capture_output=True,
        text=True,
        encoding="utf-8",
        timeout=30,
    )
    out = (proc.stdout or "").strip()
    if proc.returncode != 0 or not out:
        err = (proc.stderr or out or f"Exit code {proc.returncode}").strip()
        return {"isError": True, "content": [{"type": "text", "text": err}]}

    try:
        parsed = json.loads(out)
        pretty = json.dumps(parsed, ensure_ascii=False, indent=2)
    except Exception:
        pretty = out
    return {"content": [{"type": "text", "text": pretty}]}


def send_response(msg_id, result=None, error=None):
    payload = {"jsonrpc": "2.0", "id": msg_id}
    if error is not None:
        payload["error"] = error
    else:
        payload["result"] = result
    sys.stdout.write(json.dumps(payload, ensure_ascii=False) + "\n")
    sys.stdout.flush()


def main():
    for raw in sys.stdin:
        line = raw.strip()
        if not line:
            continue
        try:
            req = json.loads(line)
        except Exception:
            continue

        method = req.get("method", "")
        msg_id = req.get("id")

        if method == "initialize":
            send_response(msg_id, {
                "protocolVersion": "2024-11-05",
                "capabilities": {"tools": {}},
                "serverInfo": SERVER_INFO,
            })
        elif method == "notifications/initialized":
            continue
        elif method == "tools/list":
            send_response(msg_id, {"tools": [TOOL_DEF]})
        elif method == "tools/call":
            params = req.get("params") or {}
            if params.get("name") == "netpet_check_status":
                send_response(msg_id, run_netpet_status())
            else:
                send_response(msg_id, error={"code": -32601, "message": "Unknown tool"})
        elif msg_id is not None:
            send_response(msg_id, error={"code": -32601, "message": f"Method not found: {method}"})


if __name__ == "__main__":
    main()
