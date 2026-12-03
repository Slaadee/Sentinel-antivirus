# Technical architecture

## Planned high-level layout
1. Sentinel Core: policy, scan orchestration and event model.
2. Shield: on-access protection and detection pipeline (future).
3. Gaming: scheduling and notification policy only; never disables protection.
4. Quarantine: isolated, reversible storage with explicit confirmation (future).
5. Web: URL and download reputation (future).
6. Performance: telemetry and bounded resource scheduling (future).
7. Cloud: signed intelligence distribution and optional reputation service (future).

## Current prototype
The `engine/` Rust CLI is a single-process, user-mode scanner:
- clap: command-line parsing.
- walkdir: directory traversal with symbolic-link following disabled.
- sha2: incremental SHA-256.
- serde / serde_json: structured report serialization.

## Windows-first evolution
Start in user mode. Do not introduce a kernel driver or file-system minifilter in the MVP. Before any service or driver work, complete threat modeling, code review, signing design, crash recovery, compatibility testing and independent security review.

## Desktop application (later)
Potential stack: Tauri + React + TypeScript. The UI must communicate with a narrowly scoped local service over authenticated IPC. Do not let the UI directly change security policy or silently disable protection.

## Local data
A future local database may use SQLite for settings, scan history and audit events. Store the minimum data needed. Protect sensitive data with Windows platform facilities and explicit retention rules.

## Cloud
A future API may use Rust or Go with PostgreSQL. Cloud verdicts must be authenticated, auditable, rate-limited and privacy-preserving. Cloud failure must not silently disable local protection.
