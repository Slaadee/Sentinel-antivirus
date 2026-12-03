# Security requirements

## Secure development
- Keep dependencies minimal and review dependency updates.
- Pin and audit dependencies in release builds; generate an SBOM.
- Run formatting, tests, static analysis and vulnerability scanning in CI.
- Protect the default branch and require reviewed changes for security-sensitive code.
- Never commit secrets, signing keys, tokens, customer files or malware samples.

## Detection integrity
- Treat signature data as untrusted input; validate syntax and provenance.
- Authenticate and verify future intelligence updates before activation.
- Reject rollback to older intelligence unless an explicit, audited recovery procedure authorizes it.
- Separate detection confidence from remediation policy.

## Safe behavior
- Scanning must be read-only by default.
- Never execute scanned files.
- Never automatically delete or quarantine.
- No game/anti-cheat tampering, process injection or blanket game-directory exclusions.
- Report access errors and partial scans; never silently present an incomplete scan as complete.

## Future quarantine requirements
- Require explicit user confirmation.
- Preserve original metadata where practical.
- Use access controls and integrity checks.
- Provide verified restore and audit history.
- Do not remove the source until the quarantined copy is verified.

## Release security
- Sign installers, binaries and update manifests.
- Protect signing keys using hardware-backed or managed secure storage.
- Use reproducible or independently verifiable builds where practical.
- Publish hashes, provenance and security advisories.
- Have external specialists review the product before commercial launch.
