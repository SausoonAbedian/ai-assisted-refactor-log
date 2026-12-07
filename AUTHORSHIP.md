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
- **The text:** `INSTRUCTIONS.md` (and the one-line `CLAUDE.md` that points to it), the entries in `LOG.md`,
  `REVIEW-CHECKLIST.md`, and the README. The README's "Things I do not delegate" list was drafted by the tool
  at my request; the positions in it are mine.
- **The final line-by-line review** in `REVIEW-CHECKLIST.md`, and its fixes (`2fd19b7`). I asked the tool to
  do this pass too.

The checks that caught the five defects in the log (compiler, inspecting test output, mutation testing, reading
the git history, reading the code) were run by the tool itself, and so was the final review. That is the limit
of this project's evidence: it shows the tool checking its own work under a rule and a test harness, not an
independent human review.

## Mine

- The choice of task, tool and rule, and the decisions along the way: the plan, the request to name the tool,
  and the request to have the tool do the final review.
- The positions in "Things I do not delegate on production code" in the README.
