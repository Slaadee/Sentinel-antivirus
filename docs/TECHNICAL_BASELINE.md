# Sentinel V3 — technical baseline

Source of truth: Unified requirements V3.0, dated 2026-12-03. Windows 10/11, .NET 10 LTS.

## Decisions
- Desktop UI: WPF on net10.0-windows.
- Core: .NET Worker Service installed as a Windows Service.
- Shared contracts: net10.0.
- UI/service IPC: Windows Named Pipes with an explicit Windows ACL. Do not ship an unauthenticated pipe; implement before privileged features.
- Local persistence: SQLite plus JSON configuration; local baseline works offline.
- Overlay: ASP.NET Core/Kestrel bound only to 127.0.0.1.
- Monitoring: LibreHardwareMonitorLib plus separate NVML/ADLX/Windows-counter adapters.
- FPS: TraceEvent/ETW adapter, benchmarked against PresentMon.
- OBS: obs-websocket protocol v5 client; credentials protected locally.
- Scanner: ClamAV external process only, subject to distribution/licensing review.
- CI: Windows runner required for WPF and service builds.

## Security invariants
- Never disable Microsoft Defender.
- No kernel driver, game injection, anti-cheat bypass, hidden collection, or remote desktop.
- No deletion or quarantine without a clear, reversible, user-confirmed action.
- No local signature match is not a clean verdict.
- Optional telemetry is opt-in; local features work offline.
- Service privileges minimized; UI not elevated by default.

## Status
This is the foundation milestone. It does not yet implement sensors, scanning, IPC, account/cloud sync, or protection.
