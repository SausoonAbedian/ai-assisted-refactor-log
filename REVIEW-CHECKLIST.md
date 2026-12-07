# Review checklist: final diff `before..feature` (src/Legacy/RentalPricer.cs)

```powershell
git diff before feature -- src
```

**Who reviewed:** Claude Code, in a separate line-by-line pass over the whole diff after the feature was done
(2026-12-07). I asked for this pass instead of doing it myself (see [AUTHORSHIP.md](AUTHORSHIP.md)). The
"During the work" column is what was checked while each step was made. The "Line-by-line review" column is what
the final read of the diff found.

| # | Check | During the work | Line-by-line review |
|---|---|---|---|
| 1 | **Behaviour unchanged by the refactor** (outside the feature) | 38 golden-master scenarios and the quirk tests (7, then 8 once the culture test was added) green after each of 9 steps; mutation check at `characterized` (14 of 15 killed, survivor proven dead) | Pass. Each extracted method matches the block it replaced, branch for branch. `net = sub + waiver + late` with no waiver adds 0.0, which is exact, so quotes without the waiver can't drift |
| 2 | **Floating-point order unchanged:** every arithmetic expression moved verbatim, no regrouping | Checked per step in LOG 2.2 and 2.7 (`genRental` adds before rounding) | Pass. Constants replace literals with the same double values (`0.2`, `1.5`, `60`, `5`) |
| 3 | **Culture-sensitive calls kept:** `ToLower()`/`ToUpper()` and `ToString("F2")` not switched to invariant | Pinned by the two culture tests in `QuirkTests` | Pass. **Finding:** the `"Bundle drill+sander: -5.00"` and `"Coupon FLAT5: -5.00"` texts are literals. Replacing them with the constant formatted by `ToString("F2")` looks like a cleanup, but it would print `-5,00` under `de-DE`, a silent behaviour change. Kept, with a comment saying why (`2fd19b7`) |
| 4 | **Static state kept:** `QuotesIssued` and `Warnings` public, same increments and clearing | `QuirkTests` counter and warning tests | Pass. `Warnings.Clear()` still runs first, and the counter still increments after the date checks, before items are priced |
| 5 | **No invented APIs:** every call exists in .NET 10 | Compiler; no warnings | Pass. Only `Dictionary.TryGetValue`, `Math.Round`, `Math.Min` and string methods were added |
| 6 | **No broad `catch`**, no swallowed errors | No `try` in `src` | Pass |
| 7 | **Tests assert something:** each test fails when the behaviour it pins changes | Mutation checks (`evidence/mutation-*.txt`); test 3.2(b) is the known exception | Pass, with that exception |
| 8 | **Feature matches the spec** rule by rule (docs/feature-spec.md 1-6) | One test or more per rule; 6 of 6 mutants killed | Pass. Note: the waiver checks the tier *after* resolution, so an expired pro member pays it, like the other pro benefits. The spec doesn't say this explicitly |
| 9 | **Dead code removed only with a proof** | Commit `1cd174c` | Pass. Proof re-checked: weekend days ≤ 2w + 2 ≤ d − 2w when d ≥ 7w and w ≥ 1; for w = 0, weekend days ≤ d |
| 10 | **Naming and comments** say why, not what; no stale comments | Class comment updated in step 10 | **Finding:** an unused `using System.Linq` and explicit `ItemKind` values (`= 1, 2, 3`), left over from the cast removed in step 2. Removed (`2fd19b7`) |
| 11 | **Nothing outside scope** (no async, no DI, no format changes beyond the spec) | Diff touches only `RentalPricer.cs` in `src` | Pass. **Note:** the new optional parameter is source-compatible but not binary-compatible for already-compiled callers. An overload would be. Not changed: nothing compiled against it exists |
| 12 | **Every changed line explained** | n/a | Done in this pass, by the tool. Being able to explain it myself is my job before an interview |

Result: no behaviour change and no bug found. 2 findings fixed in `2fd19b7` (one comment to stop a tempting
wrong cleanup, one leftover cleanup), 2 notes recorded (8, 11). 54 of 54 tests green after the fixes.
