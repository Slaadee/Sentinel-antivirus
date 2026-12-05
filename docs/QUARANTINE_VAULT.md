# Sentinel encrypted quarantine vault

## Current implementation

- Files are stored in a versioned `.sntq` container.
- Each item receives a fresh random 256-bit AES key and an 8-byte random nonce prefix.
- File data is encrypted in 1 MiB chunks with AES-256-GCM; each chunk has a unique 12-byte nonce and authenticated associated data.
- The per-item key is wrapped by an injected `IQuarantineKeyProtector`. Windows service wiring uses DPAPI LocalMachine scope.
- Writes use a staging file and publish by rename only after encryption and a flush-to-disk.
- Restore authenticates every chunk, verifies the final SHA-256, writes to a staging file, and refuses to overwrite an existing destination.
- The original source is never deleted or moved by this component.

## Security and operational limits

- The current component is a vault primitive, not yet a complete quarantine workflow. A SQLite metadata repository with incident linkage is now implemented, but crash-consistent orchestration, restrictive ProgramData ACLs, recovery of interrupted operations, restore authorization and UI controls must be completed before product exposure.
- DPAPI LocalMachine protects the key material from casual offline reading, but any sufficiently privileged local administrator or SYSTEM process may be able to unprotect it. The service must run under its intended service identity and the vault directory must have restrictive ACLs before release.
- Machine-scope DPAPI means the vault is tied to the Windows installation. Backups/migration need a separately designed recovery mechanism.
- No automatic source deletion, no purge policy, and no privileged IPC operation are enabled.
- Unit tests use an identity test protector only; Windows DPAPI integration must be exercised on Windows CI before release.
