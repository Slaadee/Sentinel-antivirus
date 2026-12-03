# Sentinel V3 — dependency register

Pins selected 2026-12-03 for .NET 10. Compatibility is not functional validation on every PC. CI must later generate an SBOM, audit vulnerabilities and review transitive licenses.

| Component | Pin | .NET compatibility | License / caveat |
|---|---:|---|---|
| .NET SDK | 10.0.100 baseline | .NET 10 LTS | Microsoft; roll forward within feature band |
| LibreHardwareMonitorLib | 0.9.6 | NuGet package declares net8.0 and .NET Standard 2.0 compatibility; compatible with net10.0. Upstream repo currently documents .NET 10. | MPL-2.0; sensor availability varies |
| Microsoft.Diagnostics.Tracing.TraceEvent | 4.0.0 | netstandard2.0; compatible with net10.0 | MIT; ETW provider access requires Windows testing |
| CommunityToolkit.Mvvm | 8.4.2 | Compatible with modern .NET | MIT |
| Microsoft.Extensions.Hosting.WindowsServices | 10.0.15 | Compatible with .NET 10 | MIT |
| Serilog.Extensions.Hosting | 10.0.0 | .NET 10 integration line | Apache-2.0 |
| Serilog.Sinks.File | 6.0.0 | Compatible with .NET 10 | Apache-2.0 |
| Microsoft.Data.Sqlite | 10.0.15 | Compatible with .NET 10 | Verify full dependency notices |
| obs-websocket-dotnet | 5.7.0 | Targets net10.0 and netstandard2.1 | Check upstream license and transitive notices before release |
| ASP.NET Core/Kestrel | Shared framework 10.0 | .NET 10 | Microsoft; loopback only |
| Windows Named Pipes | .NET BCL | Windows-specific | Explicit ACL required for service-to-user IPC |

## ClamAV legal gate
ClamAV is GPLv2 and is invoked as an external executable as required by the specification. Do not link libclamav into proprietary Sentinel. Before bundling or redistributing binaries, obtain legal review of GPL obligations, notices, source-offer requirements and packaging separation. If the distribution model is incompatible, keep scanning optional and evaluate a separately licensed engine; never silently substitute one.

## Release gates
1. Restore/build on Windows with .NET 10.
2. Package vulnerability audit and SBOM.
3. Direct and transitive license review.
4. Sensor and ETW validation on Intel/AMD/NVIDIA PCs.
5. Benchmark overlay impact against the <1% FPS target.
6. NuGet framework compatibility alone never means production approval.
