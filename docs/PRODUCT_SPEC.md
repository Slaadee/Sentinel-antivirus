# Product specification

## Vision
Build a trustworthy, Windows-first endpoint-security product for gamers, streamers and everyday PC users. The product differentiator is predictable performance and clear user control, not weakened protection.

## Target users
- PC gamers who care about frame-time consistency.
- Streamers and creators who need low-disruption notifications.
- Everyday Windows users who want understandable protection status.

## Product promises (aspirational until validated)
- Protection remains active while gaming.
- Game Mode suppresses non-critical interruptions and schedules non-urgent work intelligently.
- Users can understand why an item was flagged and what action is proposed.
- Remediation is reversible and requires informed confirmation.

## Non-goals
- No anti-cheat bypass, game-process injection, or game-folder auto-exclusions.
- No claim of perfect detection or zero performance impact.
- No automatic deletion of suspicious files.
- No claim that unmatched files are safe.

## V0.1 acceptance criteria
- Accept a single file or directory path.
- Do not follow symbolic links during recursive traversal.
- Calculate SHA-256 incrementally.
- Validate local signature-list entries.
- Produce text and JSON reports with explicit verdict semantics.
- Never modify scanned files.
- Include tests for hash calculation, malformed signatures and unmatched verdict semantics.

## UX principles
Use plain language, distinguish detection from uncertainty, show scan errors, avoid panic-inducing copy, and make all remediation actions explicit.
