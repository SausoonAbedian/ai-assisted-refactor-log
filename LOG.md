# Log

Written during each phase, not afterwards. Each entry says what the tool (Claude Code) proposed, what happened to
it, and, for defects, which check caught it. Counts are stated per phase; there is no quota.

Columns: **#**, **What the tool proposed**, **Outcome** (accepted / rejected / defect), **How it was caught or
why rejected**.

## Phase 1: characterization tests

| # | What the tool proposed | Outcome | How it was caught or why rejected |
|---|---|---|---|
| 1.1 | Golden master: 32 scenarios, each printed quote compared with `approved/<name>.txt`; a mismatch writes `<name>.received.txt` | accepted | Received files were checked against the rules before approval. Worked examples: saw Fri to Mon = 6×4 + 6×0.25×2 = 27.00; sander 10 days = 5.25×8 + 2.625 = 44.625, printed 44.62 (banker's rounding); pro discount skips the generator, (84 − 60)×0.15 = 3.60; pro late fee 5×24×1.5 = 180, capped at 60 |
| 1.2 | Mask the `Quote #N` line in the golden master, because the number comes from a static counter and depends on test order | accepted | The counter is pinned separately in `QuirkTests` (increments, printed value, which errors count) |
| 1.3 | Run the golden master under the invariant culture, and pin the culture dependence in a separate test (`de-DE` prints `5,40`) | accepted | Without it, the approved files would only pass on machines with a dot as decimal separator |
| 1.4 | Put both test classes in one xUnit collection, so tests touching the static `Warnings` list never run in parallel | accepted, not verified | A precaution: no failure was seen without it, because it was never run without it |
| 1.5 | Pin the hidden `DateTime.Now` expiry check with expiry dates of tomorrow and yesterday | accepted | Mutation "expired check uses start date" is caught by it |
| 1.6 | First build of the test project | **defect** | **Compiler:** `Fact`, `Theory` and `Collection` not found. The csproj was copied from another project without the `<Using Include="Xunit" />` global using. Fixed in the csproj |
| 1.7 | First golden master run: all 32 failed, as expected with nothing approved | **defect** | **Checking the output, not the red count:** 0 received files had been written. The `approved` folder did not exist, so writing the received file threw, and every test failed for the wrong reason. Fixed with `Directory.CreateDirectory` |
| 1.8 | The 32 scenarios as "the characterization" | **defect (weak tests)** | **Mutation testing** (15 one-line mutants): 5 survived. Four were real gaps: loyalty at exactly 5 years, FLAT5 at exactly 25.00, NEWBIE at day 31, pro late fee between 60 and 70. No scenario sat on those boundaries. 6 boundary scenarios added; then 14 of 15 were killed |
| 1.9 | The fifth survivor ("weekend cap removed") | accepted as equivalent mutant | Proof in `evidence/mutation-characterized.txt`: the cap can never change the result, so the line is dead code. Noted for the refactor |

Plan check (one constant mutated): VAT `0.2` to `0.21` made 28 of 39 tests fail, and all passed again after the revert.

Counts: 38 scenario files approved (32 + 6 boundary), 7 quirk test cases, 45 tests in total. Accepted 6, rejected 0,
defects 3 (two in the test harness, caught by the compiler and by checking output; one weak test set, caught
by mutation testing). Nothing was rejected outright: each defect was fixed in place.

## Phase 2: refactor

Each step was one commit made by `scripts/step.ps1`, which commits only when `dotnet test` is green.

| # | What the tool proposed | Outcome | How it was caught or why rejected |
|---|---|---|---|
| 2.1 | Item catalog lookup instead of the if-chain over codes | accepted | Tests green |
| 2.2 | Extract `ItemCharge` | accepted | Tests green. Review point: the original adds the generator amount to `genRental` *before* rounding and to `rental` after it. Kept that way. For the generator (15 × whole days) the two can't differ, but no test would show it if they did |
| 2.3 | Remove the weekend cap line | accepted on an explained diff | The tests can't check this step: removing the line was the surviving mutant in phase 1. Proof in the commit message (`1cd174c`). This is the one place where the rule's "a diff I can explain" branch carries the step instead of a test |
| 2.4 | Commit step 3 | **defect (process)** | **Reading `git log` and `git show`:** a wrong command (message passed twice) made the step script refuse to run. The `--amend` that followed renamed the *previous* commit to "Refactor 3", without the change and without a test run. Fixed before anything was published: step 2's message restored, step 3 committed through the script |
| 2.5 | Golden master as a safety net for case mapping | **defect (gap in phase 1 tests)** | **Reading the code while extracting `ResolveTier`:** `ToLower()`/`ToUpper()` use the current culture, and the golden master runs under the invariant culture. So a refactor to `ToUpperInvariant()` would have passed every test while changing behaviour under Turkish (`"til"` becomes an unknown item, `"BASIC"` an unknown tier, `"spring10"` an unknown coupon). Pinned in `QuirkTests` first (`f66eefc`, `f6c6251`). Checked by making that exact change: only the new test failed |
| 2.6 | Extract `ResolveTier` | accepted | Tests green |
| 2.7 | Extract `MemberDiscount`, `ApplyCoupon`, `LateFee`, `RedeemPoints` (three commits) | accepted | Tests green. Expressions moved verbatim, so floating-point evaluation order is unchanged |
| 2.8 | `Tier` enum instead of tier strings, with `TierName` for printing | accepted | Tests green. Review: the parse still lowercases with the current culture, and "basic" is the only name that gives no warning, as before |
| 2.9 | Name the remaining magic numbers (`VatRate`, `ProLateFeeCap`, ...) | accepted | Tests green; each constant holds the same double value |

Silent behaviour changes and invented APIs: **none detected** in the refactor steps. Every step was committed
green: steps 1-3 with 45 of 45 tests, steps 4-9 with 46 of 46 (after the culture test in 2.5). No API was used that does not exist; the compiler would have caught one, and it never
complained in this phase. The real risk found was the one in 2.5: a behaviour change the tests could *not* have
seen.

Counts: 9 refactor steps plus 2 test additions, all accepted; rejected 0; defects 2 (one process slip caught
by reading the git history, one test gap caught by reading the code). Defects so far in total: 5.

## Phase 3: feature

Spec: [docs/feature-spec.md](docs/feature-spec.md) (optional damage waiver).

| # | What the tool proposed | Outcome | How it was caught or why rejected |
|---|---|---|---|
| 3.1 | Spec with three worked examples | accepted | The second example was recomputed by hand (45 + 18 + 7.50 = 70.50, VAT 14.10, total 84.60) and became a test |
| 3.2 | 8 tests before the code (`267c0a9`), red on purpose: 7 of 8 failed | accepted, rule bent twice | (a) The test commit also adds the `damageWaiver` parameter as an ignored stub, so the tests compile and fail at runtime instead of not building. (b) The 8th test ("no waiver line without the waiver") passes before and after: it guards existing quotes, and nothing can make it fail first |
| 3.3 | Implementation (`455a0ea`): count known items and heavy items in the item loop; `DamageWaiver` adds the line and returns the amount; `net = sub + waiver + late` | accepted | All 54 tests green on the first run |
| 3.4 | Mutation check of the new code (6 mutants: cap, both rates, VAT on the waiver, pro included, unknown items) | accepted | All 6 killed: `evidence/mutation-feature.txt` |

Defects in this phase: **none found**. The implementation passed on the first run, and the mutation check
found no rule left untested. That is reported as observed: it doesn't prove there is no defect, only that none
of these checks found one.

Final review (after `feature`): a line-by-line pass over `git diff before feature -- src`, recorded in
[REVIEW-CHECKLIST.md](REVIEW-CHECKLIST.md). It found no behaviour change and no bug. It made 2 small fixes
(`2fd19b7`): a comment explaining why the `-5.00` texts must stay literals, and removal of the leftover `using`
and enum values. It recorded 2 notes: expired pro members pay the waiver, and the optional parameter is not
binary-compatible.

Counts: accepted 4, rejected 0, defects 0. **Defects in total, all phases: 5** (3 in phase 1, 2 in phase 2, 0 in
phase 3). Each one is listed above with the check that caught it.
