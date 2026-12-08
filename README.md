# Sentinel

**Bouclier · Cockpit · Studio · Compte** — Windows 10/11 project based on the unified requirements V3.0 dated 2026-12-03.

> **Development scaffold only. Sentinel is not an operational antivirus and does not yet protect a PC. Do not replace Microsoft Defender or an established security product with it.**

## Stack
C# / .NET 10 LTS, WPF, .NET Worker Service, shared module contracts, ASP.NET Core overlay server bound to 127.0.0.1. See [technical baseline](docs/TECHNICAL_BASELINE.md), [dependency register](docs/DEPENDENCIES.md), and [proposed VPN roadmap](docs/ROADMAP_VPN.md).

## Repository
- src/: V3 .NET solution (being built incrementally)
- installer/: branded Inno Setup package for the Windows preview
- brand/: source logo mark used to generate the app, executable, and installer artwork
- engine/: legacy Rust read-only SHA-256 proof-of-concept; not the V3 scanning engine
- docs/: requirements, architecture, security, dependency records, and future module roadmaps
- [ClamAV scanner setup](docs/CLAMAV_SETUP.md)
- [VPN provider shortlist and outreach pack](docs/VPN_PROVIDER_SHORTLIST.md)
- tests/: safe test strategy

## Safety
Defender is never disabled. No game injection, anti-cheat bypass, kernel driver or hidden data collection. No automatic file deletion/quarantine. “No signature match” never means “safe”.

The current Rust CLI is retained as a historical read-only prototype. A first .NET ClamAV process adapter now supports read-only scans of a file or directory when an executable is configured; it is not yet exposed through the UI or a command IPC. ClamAV redistribution remains subject to legal review. CPU/RAM monitoring and read-only status IPC are under development; real-time protection, quarantine, cloud account and billing are not operational.


## Branded Windows preview
The Windows UI, executable icon, and Inno Setup installer use the Sentinel circuit-shield mark. Build the UI on Windows with .NET 10; the MSBuild target runs `scripts/prepare-sentinel-branding.ps1` to create its PNG/ICO resources and installer artwork. The CI workflow publishes a `Sentinel-Windows-Installer` artifact on pushes to `main`.

The **Espace utilisateur** UI is currently a preview only. Online sign-in and account synchronization are not implemented.
