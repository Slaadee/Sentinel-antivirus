# ClamAV scanner setup (development)

Sentinel currently contains a read-only adapter for the external ClamAV `clamscan`
executable. The adapter can scan one file or a directory. It does not install
ClamAV, download signature databases, run on-access monitoring, or quarantine files.

## Configure the executable

Install a Windows build of ClamAV separately and review its license and redistribution
terms before packaging it with Sentinel. Configure the absolute path to `clamscan.exe`
in the Sentinel service configuration:

```json
{
  "Sentinel": {
    "Scanner": {
      "ClamScanPath": "C:\\Program Files\\ClamAV\\clamscan.exe"
    }
  }
}
```

For local development, this can be placed in the service's `appsettings.json`.
Do not commit machine-specific paths or private configuration.

## Current behavior

- Scans a selected file or folder using a separate process.
- Uses argument-list APIs (not a shell command string).
- Enforces a five-minute process timeout and supports cancellation. On timeout or cancellation, it terminates the scanner process tree and observes the redirected-output tasks before returning or propagating cancellation.
- Distinguishes detection, no detection by the configured engine, unavailable engine,
  timeout, and scan errors.
- Does not delete, move, or quarantine anything.
- Does not treat a ClamAV no-detection result as proof that a file is safe.

The adapter is registered in the Windows service's dependency injection container,
but no UI scan command or privileged IPC operation is exposed yet. Do not broaden
the named-pipe protocol until client identity/session authorization and request
resource limits have been implemented and tested.

## Safe validation

Use only the harmless EICAR antivirus test file obtained from the official EICAR
test site when validating detection behavior. Never use live malware for development.
