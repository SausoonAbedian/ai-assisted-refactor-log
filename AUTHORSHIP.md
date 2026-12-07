# Authorship

One AI coding tool was used for this project: **Claude Code**. This file says which parts it wrote. It matches
[LOG.md](LOG.md).

## Written by Claude Code

- **`src/Legacy/RentalPricer.cs` at tag `before`:** the tangled class and its invented pricing rules. The plan
  said to write this class by hand. It was generated instead, from a list of the legacy traps it should contain
  (one long method, magic numbers, string tiers, static state, a hidden `DateTime.Now`, culture-dependent
  formatting, banker's rounding).
- **All tests:** `Scenarios.cs`, `GoldenMasterTests.cs`, `QuirkTests.cs`, `DamageWaiverTests.cs`, and the 38
  approved outputs. The approved outputs are the original code's own output, checked against the rules before
  approval (LOG 1.1).
- **The refactor:** all ten steps from `characterized` to `refactored`.
- **The feature:** `docs/feature-spec.md`, the failing tests, the implementation.
- **The scripts:** `scripts/step.ps1` and `scripts/mutate.ps1`, plus the ad hoc mutation runs recorded in
  `evidence/`.
- **The text:** `INSTRUCTIONS.md` (and the one-line `CLAUDE.md` that points to it), the entries in `LOG.md`, the "Tool's own check" column of
  `REVIEW-CHECKLIST.md`, and the README apart from the sections marked as mine.

The checks that caught the five defects in the log (compiler, inspecting test output, mutation testing, reading
the git history, reading the code) were run by the tool itself during the session. That is the limit of this
project's evidence: the tool checking its own work. The human review is the next section.

## Mine

- The review of the final diff, line by line: the "My review" column of `REVIEW-CHECKLIST.md`.
- "Things I do not delegate" in the README.
- This sign-off:

> Reviewed by: _(name)_, _(date)_. I read the diff `before..feature` and can explain every changed line.
