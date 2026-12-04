# Sentinel protection engine — implementation status

Source: *Cahier des charges technique : moteur de protection*, version 1.0, 2026-12-04.

## E1 — foundation

- [x] Core domain records: Evidence, ScanTarget, ScanResult, Incident, ActionResult.
- [x] Detection-layer and reversible-response contracts.
- [x] Initial SQLite schema for events, detections, incidents, evidences, actions, quarantine items, trust list, and rule packs.
- [ ] Register and exercise database initialization in the Windows service.
- [ ] Add automated unit/integration tests for models and SQLite initialization.
- [ ] Verify CI build and tests on Windows.

E1 is not complete until the remaining unchecked items pass in CI. No scan, quarantine, remediation, or real-time protection is exposed by these contracts alone.

## Safety boundaries

- Microsoft Defender remains enabled.
- No automatic irreversible deletion.
- No privileged remediation commands over the current status-only IPC endpoint.
- Tests use harmless fixtures only; real malware samples are prohibited on the development machine.
