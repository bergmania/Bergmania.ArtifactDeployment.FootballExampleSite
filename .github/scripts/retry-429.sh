#!/usr/bin/env bash
# Runs a command and retries it when Umbraco Cloud answers 429 Too Many Requests, waiting a little longer
# each time (30, 60, 90, 120 s). Any other failure fails at once.
set -uo pipefail
for attempt in 1 2 3 4 5; do
  output=$("$@" 2>&1)
  status=$?
  printf '%s\n' "$output"
  [ "$status" = 0 ] && exit 0
  grep -q "429" <<<"$output" || exit "$status"
  [ "$attempt" = 5 ] && exit "$status"
  echo "Umbraco Cloud is rate limiting. Trying again in $((attempt * 30)) seconds."
  sleep $((attempt * 30))
done
