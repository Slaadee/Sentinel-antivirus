# Roadmap

## Phase 0 — foundations
- [x] Define Windows-first product principles.
- [x] Define safe, read-only V0.1 scope.
- [x] Create initial Rust CLI implementation and tests.
- [ ] Compile and run on a real Windows development machine.
- [ ] Review test expectations and fix any platform-specific issues.

## Phase 1 — reliable local scanner
- [ ] Add robust cancellation and progress reporting.
- [ ] Add bounded concurrency with measurable resource limits.
- [ ] Add signed local signature database format and versioning.
- [ ] Add test corpus management without storing live malware.
- [ ] Add CI on supported Windows versions.

## Phase 2 — desktop foundation
- [ ] Tauri + React + TypeScript shell.
- [ ] Accessible dashboard and scan history.
- [ ] Local authenticated IPC and least-privilege design.
- [ ] Clear status, update and error surfaces.

## Phase 3 — background protection research
- [ ] Evaluate Windows-supported user-mode event sources.
- [ ] Define threat model and performance budget.
- [ ] Independent security review before enabling on-access blocking.
- [ ] Do not ship a kernel driver/minifilter without dedicated expertise and validation.

## Phase 4 — gaming experience
- [ ] Benchmark frame-time impact across representative games.
- [ ] Defer only non-urgent scans and notifications.
- [ ] Never disable real-time protection or tamper with anti-cheat.
- [ ] No automatic game-folder exclusions.

## Phase 5 — commercial readiness
- [ ] Signed installer and secure update channel.
- [ ] False-positive process and rollback.
- [ ] Independent penetration and malware-detection evaluation.
- [ ] Support, incident response, privacy and legal documentation.
- [ ] Transparent pricing and subscription terms.

## Phase 6 — macOS research
- [ ] Reassess architecture for Apple's Endpoint Security framework.
- [ ] Use required Apple entitlements and system extension model.
- [ ] Separate platform-specific detection and policy adapters.
