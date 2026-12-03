# Release policy

No public production release is authorized at this stage.

Before any beta:
- Build on clean supported Windows environments.
- Run tests, formatting, static analysis and dependency audit.
- Review third-party dependency licenses.
- Generate an SBOM.
- Sign binaries and update manifests.
- Publish version, hashes, known limitations and rollback instructions.
- Test upgrade, failed update and recovery paths.
- Obtain independent security review and document findings.

Never distribute unsigned installers as official Sentinel releases. Never market the prototype as equivalent to established antivirus products.
