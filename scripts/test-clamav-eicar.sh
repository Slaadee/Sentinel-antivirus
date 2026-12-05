#!/usr/bin/env bash
set -euo pipefail

scanner="${CLAMSCAN_PATH:-clamscan}"
tmp_dir="$(mktemp -d)"
trap 'rm -rf "$tmp_dir"' EXIT
test_file="$tmp_dir/eicar.com"

# EICAR is a harmless industry-standard antivirus test string, not live malware.
printf '%b' 'X5O!P%@AP[4\\134PZX54(P^)7CC)7}$EICAR-STANDARD-ANTIVIRUS-TEST-FILE!$H+H*' > "$test_file"

set +e
output="$("$scanner" --infected --no-summary --stdout "$test_file" 2>&1)"
exit_code=$?
set -e

printf '%s\n' "$output"
if [[ "$exit_code" -ne 1 ]]; then
  echo "Expected clamscan exit code 1 for a detection; got $exit_code" >&2
  exit 1
fi

if ! grep -qi 'Eicar-Test-Signature.*FOUND' <<< "$output"; then
  echo "ClamAV did not report the expected EICAR signature." >&2
  exit 1
fi

echo "PASS: ClamAV detected the harmless EICAR test string."
