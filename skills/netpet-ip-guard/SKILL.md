---
name: netpet-ip-guard
description: Pre-flight network exit IP, proxy guard (TUN/system proxy), geo-fence, and split-tunnel health check on Windows using NetPet (--status --json). Use before running region-sensitive builds, API calls, or browser tasks.
---

# NetPet IP Guard Skill

Use this skill whenever you need to verify the machine's live network egress posture on Windows before performing region-sensitive operations.

## How to Run

Execute `NetPet.exe --status --json` (or invoke the bundled `mcp_server.py` MCP tool `netpet_check_status`):

```powershell
NetPet.exe --status --json
```

If `NetPet.exe` is not on `PATH`, check `./dist/NetPet.exe` or `NETPET_EXE`.

## Interpreting the JSON Response

1. **`proxyGuard.level`**:
   - `0` = Active TUN adapter (`Clash`, `Mihomo`, `Sing-box`, `Wintun`, `WireGuard`) — safest full-tunnel posture.
   - `1` = Windows System Proxy only (`hasSystemProxy: true`) — CLI tools or non-proxy-aware processes may bypass it unless TUN is enabled.
   - `2` = Direct connection (`no proxy / no TUN`). If `endpointProbe.pausedNoProxy` is `true`, NetPet automatically blocked the endpoint probe to prevent direct-IP exposure.
2. **`geoFence.triggered`**:
   - If `true`, one or both routes exited in a watchlisted country code (`geoFence.alertCountries`, default `["CN"]`). **Stop and warn the user immediately** before proceeding with region-restricted tasks.
3. **`normalRoute` vs `endpointProbe`**:
   - Compare `normalRoute.countryCode` against `endpointProbe.countryCode` to catch unintended cross-country split-tunneling.
   - Inspect `normalRoute.riskScore` and `normalRoute.isNativeIp` to confirm IP cleanliness.
