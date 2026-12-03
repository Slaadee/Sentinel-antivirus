# Sentinel local IPC — first milestone

## Scope

The Windows service exposes one named pipe, `Sentinel.Core.v1`. Protocol v1 accepts
only the JSON request `{"version":1,"operation":"status"}` terminated by a newline.
The response is a small JSON status object. Unknown versions and operations are rejected.

## Security boundaries

- The pipe DACL grants full control to LocalSystem and read/write access to the local
  Builtin Users group. This is intentionally a read-only status endpoint; it does not
  accept paths, shell commands, process identifiers, remediation requests, or arbitrary
  method names.
- Messages are capped at 4 KiB and parsed as JSON. No user-supplied value is executed.
- The endpoint is not an authorization mechanism for privileged actions. Future
  privileged operations require a separate threat model, per-user identity validation,
  explicit allow-listed contracts, and audit logging.
- This milestone does not yet include remote-client rejection, per-user session binding,
  request correlation, or a WPF client. Those are explicit follow-up hardening tasks.
- The service does not disable Microsoft Defender, inject into games, or modify files.

## Manual protocol smoke test (developer machine)

Use a named-pipe client to connect to `Sentinel.Core.v1`, send the single status request
as UTF-8 followed by a newline, then read one newline-terminated JSON response.
