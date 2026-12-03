# QA and test plan

## V0.1 functional checks
- Scan a single harmless file.
- Scan a directory containing multiple harmless files.
- Confirm symbolic links are not traversed.
- Confirm unreadable paths appear as scan errors.
- Confirm malformed signature lines fail closed.
- Confirm exact local hash matches produce `known_signature_match`.
- Confirm unmatched files produce `no_local_signature_match`, never “safe”.
- Confirm JSON output is valid and includes the notice.
- Confirm source file timestamps and contents remain unchanged.

## Performance checks
Record CPU, memory, elapsed time and throughput for representative file sizes and directory counts. Do not claim “zero impact”. Establish a measurable baseline before optimization.

## Regression policy
Every bug fix should include a regression test. Security-sensitive changes require review and documented threat-model impact.

## Test data
Use generated harmless text/binary files and the official EICAR test artefact in a controlled environment. Never keep real malware in this repository.
