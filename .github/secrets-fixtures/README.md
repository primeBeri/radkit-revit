# Secret-scan rule fixtures (TASK-143)

Each custom rule in `.betterleaks.toml` has two fixtures. CI's `secrets` job runs `check.sh` on them.

- `{rule}.flag.txt`: every non-empty line is a leak the rule must flag, one finding per line.
- `{rule}.pass.txt`: placeholders and exemptions the rule must not flag.

The names and domains here are invented. The main scan skips this folder (the config's `prefilter`).