# Sentinel Antivirus

**Gaming-first protection for Windows.** Sentinel is an independent endpoint-security project, beginning with a safe Windows-first prototype.

> **Development status:** early prototype. Sentinel is not a production antivirus and must not be relied on as a computer's sole protection. The current V0.1 scanner is a read-only hash scanner, not real-time protection.

## Product principles
- Gaming Mode may defer non-urgent work, but must never turn off real-time protection.
- Never inject into games, tamper with anti-cheat, or automatically exclude game folders.
- Scanning is read-only: never execute, alter, delete, or automatically quarantine scanned files.
- “No local signature match” never means “safe”.
- Updates must be authenticated; releases require false-positive, security, compatibility, and performance testing.
- Prefer transparent explanations and reversible, user-confirmed actions.

## V0.1 — safe scanner prototype
A Rust CLI that:
1. Accepts a file or directory.
2. Walks directories without following symbolic links.
3. Calculates SHA-256 incrementally.
4. Compares hashes against a local text signature list.
5. Produces human-readable or JSON results.
6. Never modifies scanned content.

Verdicts are deliberately limited to:
- `known_signature_match`
- `no_local_signature_match`
- `scan_error`

## Repository map
- `engine/` — Rust command-line prototype.
- `docs/` — product requirements, architecture, security, privacy, threat model, roadmap, QA and release policy.
- `tests/` — safe testing guidance.

## Build
Install a current stable Rust toolchain and Cargo on a Windows development PC. From the repository root:

```powershell
cd engine
cargo fmt --check
cargo test
cargo run -- --help
cargo run -- --path . --format text
```

Optional local signature file: one 64-character SHA-256 hexadecimal digest per line. Blank lines and lines beginning with `#` are ignored.

Use harmless test files and the official EICAR anti-malware test file only in a controlled environment. Never download, create, or run live malware for this project.

## Planned components
Sentinel Core, Shield, Gaming, Quarantine, Web, Performance and Cloud are roadmap modules. They are not implemented capabilities today.

## Current limitations
No kernel driver, minifilter, browser protection, cloud reputation, behavioral detection, real-time file-system monitoring, automatic remediation, or production update system is implemented. The prototype is not a substitute for Microsoft Defender or another established security product.

## License
No open-source license has been selected. All rights are reserved until a license is explicitly added.
