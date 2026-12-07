# Review checklist: final diff `before..feature` (src/Legacy/RentalPricer.cs)

```powershell
git diff before feature -- src
```

The "Tool's own check" column records what Claude Code checked and how. The "My review" column is filled in by
hand, after reading the diff line by line. It is the human review the rule asks for, so the tool doesn't fill
it in.

| # | Check | Tool's own check | My review (initials, date, notes) |
|---|---|---|---|
| 1 | **Behaviour unchanged by the refactor** (outside the feature) | 38 golden-master scenarios and the quirk tests (7, then 8 once the culture test was added) green after each of 9 steps; mutation check at `characterized` (14 of 15 killed, survivor proven dead) | |
| 2 | **Floating-point order unchanged:** every arithmetic expression moved verbatim, no regrouping | Checked per step in LOG 2.2 and 2.7 (`genRental` adds before rounding) | |
| 3 | **Culture-sensitive calls kept:** `ToLower()`/`ToUpper()` and `ToString("F2")` not switched to invariant | Pinned by `Codes_and_tiers_are_case_mapped_with_the_current_culture` and `Amounts_are_formatted_with_the_current_culture` | |
| 4 | **Static state kept:** `QuotesIssued` and `Warnings` public, same increments and clearing | `QuirkTests` counter and warning tests | |
| 5 | **No invented APIs:** every call exists in .NET 10 | Compiler; no warnings | |
| 6 | **No broad `catch`**, no swallowed errors | Searched: no `try` in `src` | |
| 7 | **Tests assert something:** each test fails when the behaviour it pins changes | Mutation checks (`evidence/mutation-*.txt`); test 3.2(b) is the known exception | |
| 8 | **Feature matches the spec** rule by rule (docs/feature-spec.md 1-6) | One test or more per rule; 6 of 6 mutants killed | |
| 9 | **Dead code removed only with a proof** | Commit `1cd174c` | |
| 10 | **Naming and comments** say why, not what; no stale comments | Class comment updated in step 10 | |
| 11 | **Nothing outside scope** (no async, no DI, no format changes beyond the spec) | Diff touches only `RentalPricer.cs` in `src` | |
| 12 | **I can explain every changed line** | n/a: this one is only mine | |

Result: _(filled in after the review)_
