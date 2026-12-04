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
- Remote pipe clients are rejected by the Windows pipe mode.
- Before parsing a request, the service checks the connecting process ID and rejects
  session 0 clients. It impersonates the pipe client and requires an authenticated
  identity that is not LocalSystem.
- Messages are capped at 4 KiB, and each client request has a five-second deadline to prevent a connected client from holding the single pipe instance indefinitely. Requests are parsed as JSON; no user-supplied value is executed.
- This is a limited interactive-session gate, not a complete authorization system:
  it does not yet bind access to one configured Windows user SID or validate a signed
  client binary. Status remains the only exposed operation.
- Do not add scan, quarantine, restore, firewall, or other privileged operations to this
  protocol until per-user authorization, explicit allow-listed contracts, resource limits,
  cancellation semantics, and audit logging have been designed and tested.
- The service does not disable Microsoft Defender, inject into games, or modify files.

## Manual protocol smoke test (developer machine)

Use a named-pipe client from an authenticated interactive Windows session to connect to
`Sentinel.Core.v1`, send the single status request as UTF-8 followed by a newline, then
read one newline-terminated JSON response. A service running in session 0 should be rejected.
