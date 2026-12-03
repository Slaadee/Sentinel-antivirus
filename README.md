# Sentinel

**Bouclier · Cockpit · Studio · Compte** — Windows 10/11 project based on the unified requirements V3.0 dated 2026-12-03.

> **Development scaffold only. Sentinel is not an operational antivirus and does not yet protect a PC. Do not replace Microsoft Defender or an established security product with it.**

## Stack
C# / .NET 10 LTS, WPF, .NET Worker Service, shared module contracts, ASP.NET Core overlay server bound to 127.0.0.1. See [technical baseline](docs/TECHNICAL_BASELINE.md), [dependency register](docs/DEPENDENCIES.md), and [proposed VPN roadmap](docs/ROADMAP_VPN.md).

## Repository
- src/: V3 .NET solution (being built incrementally)
- engine/: legacy Rust read-only SHA-256 proof-of-concept; not the V3 scanning engine
- docs/: requirements, architecture, security, dependency records, and future module roadmaps
- [VPN provider shortlist and outreach pack](docs/VPN_PROVIDER_SHORTLIST.md)
- tests/: safe test strategy

## Safety
Defender is never disabled. No game injection, anti-cheat bypass, kernel driver or hidden data collection. No automatic file deletion/quarantine. “No signature match” never means “safe”.

The current Rust CLI is retained as a historical read-only prototype. V3 scanning is planned around ClamAV as an external process, subject to legal review. No monitoring, scanning, real-time protection, IPC, cloud account or billing capability is operational yet.
