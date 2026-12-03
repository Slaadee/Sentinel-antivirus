# Sentinel local IPC — first milestone

## Scope

The Windows service exposes one named pipe, `Sentinel.Core.v1`. Protocol v1 accepts
only the JSON request `{"version":1,"operation":"status"}` terminated by a newline.
The response is a small JSON status object. Unknown versions and operations are rejected.

## Security boundaries

- The pipe DACL is created with the Windows security descriptor API: LocalSystem receives
  full control and authenticated users receive read/write access. This endpoint exposes
  only a read-only status operation; it does not accept paths, shell commands, process
  identifiers, remediation requests, or arbitrary method names.
- Messages are capped at 4 KiB and parsed as JSON. No user-supplied value is executed.
- The endpoint is not an authorization mechanism for privileged actions. Future
  privileged operations require a separate threat model, per-user identity validation,
  explicit allow-listed contracts, and audit logging.
- This milestone does not yet include remote-client rejection, per-user session binding,
  request correlation, or per-session user binding. The WPF client now uses the status protocol. These remain
  hardening tasks before any privileged operation is introduced.
- The service does not disable Microsoft Defender, inject into games, or modify files.

## Manual protocol smoke test (developer machine)

Use a named-pipe client to connect to `Sentinel.Core.v1`, send the single status request
as UTF-8 followed by a newline, then read one newline-terminated JSON response.
