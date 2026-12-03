# Initial threat model

## Assets
- User files and credentials.
- Security policy and local configuration.
- Detection intelligence and update metadata.
- Scan reports and privacy-sensitive telemetry.
- Signing keys and release pipeline credentials.

## Trust boundaries
- Scanned file contents are untrusted.
- Local signature lists are untrusted until validated.
- Future cloud responses are untrusted until authenticated.
- The desktop UI is less trusted than the security engine.
- Build and release infrastructure is a critical trust boundary.

## Threats to consider
- Malformed files causing parser or resource-exhaustion failures.
- Malicious or corrupted signature updates.
- False positives disrupting legitimate software.
- Unauthorized policy changes or disabling protection.
- Symlink and path traversal edge cases.
- Supply-chain compromise of dependencies or build pipeline.
- Privacy leakage through telemetry.
- Denial of service through excessive scan workload.

## Mitigations in V0.1
- No file format parsing; only streaming hash reads.
- Bounded fixed-size read buffer.
- Symlink following disabled in directory traversal.
- Strict SHA-256 input validation.
- Read-only operation and explicit uncertainty verdict.
- No network access or telemetry.

This is an initial working document, not a completed security assessment. Review and update it as the design evolves.
