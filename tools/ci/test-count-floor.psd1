# TASK-152 AC#1: the minimum number of headless tests each CI leg must run (tools/ci/Test-TrxGate.ps1).
# Raise a year's floor to the new count when a PR adds tests; lower it only when tests are removed on purpose,
# and say why in the PR. Every year in the CI matrix needs an entry (decision-004).
@{
    2025 = 2045
    2026 = 2045
    2027 = 2045
}
