# Sentinel Scanner engine

V0.1 is intentionally a read-only SHA-256 scanner. It does not run files, inspect process memory, monitor file-system events, delete files, quarantine files, or provide real-time protection.

## Commands

```powershell
cargo test
cargo run -- --help
cargo run -- --path C:\\Users\\Public\\Documents
cargo run -- --path . --signatures ..\\tests\\signatures\\example-hashes.txt --format json
```

Signature-list format: one 64-character SHA-256 hexadecimal digest per line. Blank lines and lines beginning with `#` are ignored. Invalid digest lines stop execution with an error.

## Verdict interpretation

- `known_signature_match`: exact hash exists in the supplied local list. Treat as a detection requiring investigation.
- `no_local_signature_match`: no exact hash was found in that list. This is not a safety verdict.
- `scan_error`: file could not be read or enumerated.

All scan operations are non-destructive.
