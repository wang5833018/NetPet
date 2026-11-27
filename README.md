<div align="center">

# 🐾 NetPet

**Transparent Windows Desktop IP Guard, Split-Tunnel Probe & Interactive Pixel Pet**

*Watch your real-time exit IP, detect proxy leaks, audit residential/native IP purity, and morph into a cute interactive desktop pet with one double-click.*

[![License: MIT](https://img.shields.io/badge/License-MIT-emerald.svg)](LICENSE)
[![Art: CC BY 4.0](https://img.shields.io/badge/Pixel%20Art-CC%20BY%204.0-sky.svg)](ASSETS_LICENSE.md)
[![Platform: Windows 10/11](https://img.shields.io/badge/Platform-Windows%2010%2F11-blue.svg)](#quick-start)
[![Runtime: .NET 4.8 Zero-Deps](https://img.shields.io/badge/.NET%20Framework-4.8%20(Zero%20Deps)-purple.svg)](#quick-start)
[![AI Agent Ready](https://img.shields.io/badge/CLI%20Telemetry---status%20--json-orange.svg)](#ai-agent--cli-integration)

[English](README.md) · [简体中文](README_zh.md) · [`llms.txt` (For AI Agents)](llms.txt) · [MCP & Agent Skill](skills/netpet-ip-guard/SKILL.md)

<br/>

![NetPet Interactive Morph Demo](docs/demo-morph.gif)

*Double-click anywhere on the glass widget to morph between Dual-Route IP Guard and Pixel Pet.*

<br/>

![NetPet Showcase](docs/pets-showcase.png)

</div>

---

## Why NetPet?

When working behind split-tunnel proxies, TUN adapters, or multi-region AI coding tools, knowing whether traffic silently dropped back to a direct/local exit—or routed through a high-risk datacenter IP—usually requires opening a browser tab or digging through Clash/Mihomo logs.

**NetPet** sits unobtrusively on your Windows desktop as a hardware-friendly WPF glass widget (`~108 MB RAM`, near-`0%` idle CPU) and morphs with a **double-click** into an interactive pixel-art pet whose collar pill reflects your live network posture.

---

## Key Features

- **Dual-Route Exit Monitoring**: Displays your **Normal Route** (public IPv4, LAN IP, country/city/ISP, Cloudflare colo, latency) side-by-side with a **Configurable Split-Tunnel Endpoint Probe** (default: **`Antigravity`** -> `https://antigravity.google/` & `googleapis.com/generate_204`).
- **Configurable Geo-Fence Alert (Default: `CN`)**: Instantly turns the glass card, tray icon, and pet collar **crimson red** (`⚠`) with optional balloon notifications whenever either route resolves into watchlisted country codes (default `["CN"]`, customizable in `config.json`).
- **Cross-Country Split & Leak Guard**:
  - Reads Windows system proxy & active **TUN adapters** (`Clash`, `Mihomo`, `Sing-box`, `Meta`, `Wintun`, `WireGuard`, `TAP`).
  - **Fail-safe Direct-Leak Blocker** (`BlockProbeWithoutProxy = true`): Automatically pauses custom endpoint probes if neither TUN nor system proxy is active.
  - Flags cross-country routing mismatches (e.g., normal route in `JP` while endpoint route is in `US`).
- **6-Row IP Hygiene Drawer**: Expand either route to inspect:
  1. **IP Type** (Residential / ISP vs. Datacenter vs. Proxy / VPN)
  2. **Risk Score** (`0%–100%` + 5-dot visual meter)
  3. **Native vs. Broadcast IP** (checks live RIR/RDAP registry alignment against `rdap.apnic.net`, `arin`, `ripe`, `lacnic`, `afrinic`)
  4. **On-Demand Multi-Endpoint Check** (site + 204 API + auth + region)
  5. **Estimated Shared-User Density**
  6. **Numeric Decimal IPv4** with privacy mask toggle & click-to-copy
- **Double-Click Desktop Pet + Custom Photo Avatar**:
  - **Double-click anywhere** on the monitor card to collapse into a pixel pet; **double-click the pet** (or click its status collar) to expand back.
  - 6 built-in **original pixel-art pets** (`Cat`, `Corgi`, `Bunny`, `Hamster`, `Panda`, `Capybara`) created by [`wang5833018`](ASSETS_LICENSE.md), plus **upload your own pet photo** to generate a stylized circular desktop sticker avatar.
  - Smooth **20 Hz gaze tracking**, gentle petting wobble + floating hearts + dialogue bubbles, click-through overlay mode (`WS_EX_TRANSPARENT`, toggled from the system tray), glass opacity presets (`30% / 58% / 76% / 90%`), and optional Windows auto-start (`--autostart`).
- **AI Agent & Automation Friendly (`--status --json`)**: Query dual-route health, proxy guard state, and geo-fence triggers directly from PowerShell, Node/Python scripts, or AI coding agents.

---

## Comparison

| Feature | **NetPet** | Browser IP Extensions | Electron / Web Dashboards | Proxy Client Logs |
| :--- | :--- | :--- | :--- | :--- |
| Always-on desktop overlay | **Yes (Click-through supported)** | Browser-only | Heavy window | Buried in logs |
| Dual-route (Normal + Endpoint) | **Yes (Customizable)** | Single tab | Rarely | Manual inspection |
| Native vs. Broadcast IP (RDAP) | **Built-in** | Rare / Paid | Rare | No |
| Auto-pause probe when no proxy | **Built-in (`BlockProbeWithoutProxy`)** | No | No | N/A |
| Interactive Desktop Pet mode | **Yes (6 original sprites + custom photo)** | No | No | No |
| Memory / Dependency footprint | **`~108 MB` / `.NET 4.8` built-in** | Per browser profile | `300+ MB` + Chromium | Varies |
| Machine-readable JSON CLI | **`NetPet.exe --status --json`** | No | Usually HTTP only | Requires API token |

---

## Quick Start

### Option 1: Install via Scoop (Recommended One-Liner)
```powershell
scoop bucket add netpet https://github.com/wang5833018/NetPet
scoop install netpet/netpet
```

*(A ready-to-submit WinGet 1.6.0 portable manifest is also included under [`packaging/winget/`](packaging/winget/).)*

### Option 2: Download Prebuilt Binary
Download `NetPet-win-x64.zip` from [GitHub Releases](https://github.com/wang5833018/NetPet/releases), extract it (keeping `NetPet.exe` and the `pets\` folder together), and run `NetPet.exe`.

### Option 3: Zero-Dependency Build from Source (Windows 10/11)
No Visual Studio, .NET SDK download, or NuGet packages required—uses Windows' built-in `.NET Framework 4.8` compiler (`csc.exe`):

```powershell
git clone https://github.com/wang5833018/NetPet.git
cd NetPet
powershell -ExecutionPolicy Bypass -File .\build.ps1

# Launch the widget
.\dist\NetPet.exe
```

---

## AI Agent, MCP Server & CLI Integration

NetPet is designed to be natively discoverable and callable by Coding Agents (Claude Code, Cursor, Antigravity, Codex):

- **Agent Skill**: Copy [`skills/netpet-ip-guard/SKILL.md`](skills/netpet-ip-guard/SKILL.md) into your agent skills directory.
- **Zero-Dependency Stdio MCP Server**: Connect [`skills/netpet-ip-guard/mcp_server.py`](skills/netpet-ip-guard/mcp_server.py) to expose tool `netpet_check_status`:

```json
{
  "mcpServers": {
    "netpet-ip-guard": {
      "command": "python",
      "args": ["C:/path/to/NetPet/skills/netpet-ip-guard/mcp_server.py"],
      "env": {
        "NETPET_EXE": "C:/path/to/NetPet/dist/NetPet.exe"
      }
    }
  }
}
```

Or run the headless CLI directly from scripts or CI pipelines (see [`llms.txt`](llms.txt)):

```powershell
# Print structured JSON status snapshot for scripts or AI agents
.\dist\NetPet.exe --status --json | Out-String

# Run offline unit tests (geo-fence, HTML region parser, decimal IPv4, RIR check, avatar generator)
.\dist\NetPet.exe --unit-test | Out-String

# Run full live probe self-test to file
.\dist\NetPet.exe --self-test .\selftest.txt
```

Example `--status --json` output:

```json
{
  "timestamp": "2026-11-27T03:20:00.0000000Z",
  "proxyGuard": { "level": 0, "label": "TUN", "hasTun": true, "hasSystemProxy": true },
  "normalRoute": { "publicIp": "203.0.113.10", "countryCode": "JP", "isAlert": false, "ipType": "Residential / ISP" },
  "endpointProbe": { "probeName": "Antigravity", "pausedNoProxy": false, "siteOk": true, "apiOk": true, "countryCode": "JP", "isAlert": false },
  "geoFence": { "alertCountries": ["CN"], "triggered": false }
}
```

---

## Customizing `config.json`

After changing any setting via the right-click menu (or by creating `config.json` next to `NetPet.exe`), you can tailor both the **Geo-Fence** and the **Split-Tunnel Probe** to any service:

```json
{
  "AlertCountries": ["CN"],
  "ProbeName": "Antigravity",
  "ProbeUrl": "https://antigravity.google/",
  "ProbeApiUrl": "https://www.googleapis.com/generate_204",
  "ProbeIntervalSeconds": 60,
  "BlockProbeWithoutProxy": true,
  "PetMode": false,
  "PetPreset": "cat"
}
```

> **Tip**: Want to probe OpenAI, Claude, GitHub, or an internal corporate endpoint instead? Change `ProbeName`, `ProbeUrl`, and `ProbeApiUrl` in `config.json` and restart `NetPet.exe`.

---

## FAQ

**Q: If I enable Click-Through (`WS_EX_TRANSPARENT`), how do I turn it off?**  
Right-click the **NetPet** icon in the Windows System Tray (near the taskbar clock) and uncheck **鼠标穿透 (Click-Through)**.

**Q: Will Windows Auto-Start leak direct traffic before my proxy starts?**  
When launched with `--autostart`, NetPet waits 5.5 seconds before probing. Combined with `BlockProbeWithoutProxy: true` (on by default), custom endpoint probes remain paused while no TUN or Windows system proxy is active.

**Q: Are the pet sprites free to use?**  
Yes! All 6 pixel-art pet sprites (`Cat`, `Corgi`, `Bunny`, `Hamster`, `Panda`, `Capybara`) are original artwork by [`wang5833018`](https://github.com/wang5833018) shared under **CC BY 4.0**. See [`ASSETS_LICENSE.md`](ASSETS_LICENSE.md).

---

## Disclaimer

NetPet is a **local network observability, IP geolocation, and desktop companion utility** provided strictly for network diagnostics and system administration. It does not include proxy circumvention software, VPN protocols, or credential automation. Users are solely responsible for ensuring their network configuration complies with local laws and third-party terms of service.

---

<div align="center">

If **NetPet** saved your account from an unexpected IP leak or brightened up your desktop, please consider giving it a **⭐ Star**!

</div>
