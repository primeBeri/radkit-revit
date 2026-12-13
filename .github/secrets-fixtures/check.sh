#!/usr/bin/env bash
# Asserts both outcomes for every custom rule's fixtures (TASK-143 AC#5). Usage: check.sh <betterleaks binary>
set -uo pipefail
bl="${1:-betterleaks}"
here="$(cd "$(dirname "$0")" && pwd)"
config="$here/../../.betterleaks.toml"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
status=0
for flag in "$here"/*.flag.txt; do
  rule="$(basename "$flag" .flag.txt)"
  pass="$here/$rule.pass.txt"
  for kind in flag pass; do
    src="$here/$rule.$kind.txt"
    # Copied out of the fixture folder, which the config's prefilter skips; --enable-rule isolates the rule.
    rm -rf "$work/in" && mkdir -p "$work/in" && cp "$src" "$work/in/fixture.txt"
    "$bl" dir "$work/in" --config "$config" --enable-rule "$rule" --redact --no-banner \
      --report-format json --report-path "$work/report.json" --exit-code 0 >/dev/null 2>&1
    found="$(grep -o '"RuleID"' "$work/report.json" | wc -l | tr -d ' ')"
    if [ "$kind" = flag ]; then
      want="$(grep -c . "$src")"
      if [ "$found" = "$want" ]; then echo "PASS $rule: flags all $want leaks"; else echo "FAIL $rule: flagged $found of $want leaks"; status=1; fi
    else
      if [ "$found" = 0 ]; then echo "PASS $rule: passes every placeholder"; else echo "FAIL $rule: flagged $found placeholder(s)"; status=1; fi
    fi
  done
  [ -f "$pass" ] || { echo "FAIL $rule: no $rule.pass.txt"; status=1; }
done
exit $status