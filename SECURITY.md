# Security Policy

## Scope & Privacy Guarantees

`NetPet` is designed as a transparent, read-only local network observability widget:

- **No telemetry or tracking**: NetPet never collects, stores externally, or transmits user analytics, crash reports, system identifiers, browsing history, or credentials.
- **No privileged driver or system modification**: The only optional Windows Registry write is `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\NetPet` when the user explicitly toggles **Auto-start** in the context/tray menu.
- **Read-only local inspection**: System proxy status is read from `HKCU\Software\Microsoft\Windows\CurrentVersion\Internet Settings`; TUN interface presence is inspected read-only via `NetworkInterface.GetAllNetworkInterfaces()`.
- **Fail-safe no-proxy probe guard**: When `BlockProbeWithoutProxy` is `true` (default) and no active TUN adapter or Windows system proxy is detected, custom endpoint probing pauses automatically so direct-connection probes are not sent unintentionally.

## Outbound Network Requests

NetPet makes HTTPS requests solely to:
1. Public IP trace/geo-IP endpoints (`cloudflare.com/cdn-cgi/trace`, `ip-api.com`, `ipwho.is`, `rdap.org` family) to evaluate exit IP country, ASN, and RIR/RDAP consistency.
2. The user-configured split-tunnel probe URLs (`ProbeUrl` / `ProbeApiUrl` in `config.json`) when enabled.

## Reporting a Vulnerability

If you discover a security issue, crash trigger, or unsafe behavior:

1. Please **do not** disclose exploits publicly before maintainers can review.
2. Open a Private Security Advisory on GitHub (`Security` -> `Advisories` -> `Report a vulnerability`) or open an Issue with minimal reproduction details if non-sensitive.
