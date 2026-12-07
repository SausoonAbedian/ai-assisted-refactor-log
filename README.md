# ai-assisted-refactor-log

One AI coding tool (**Claude Code**) on one defined task, under tests. The task has three parts:

- characterization tests for a tangled pricing class;
- a refactor of that class with those tests as the safety net;
- one new feature, built test-first from a short spec.

Alongside the code there is an honest log of what the tool did, where it was wrong, and which check caught it.
The class and its rules are invented for this project. It shows the use of one tool on one task. It does not
claim broad AI skills, and it does not compare tools or time saved.

## What this proves

- **The test half of the rule held at every step; the other half waits for my review.** The rule: *"No generated
  change is merged without a test that failed first, or a diff I can explain."*
  ([INSTRUCTIONS.md](INSTRUCTIONS.md)).
  - Every refactor commit was made by a script that commits only when `dotnet test` is green.
  - The feature's failing tests were committed before the code (`267c0a9`, then `455a0ea`).
  - Where a step rests on "a diff I can explain", the explanation is the tool's: in the commit message, and in a
    final line-by-line review of the whole diff ([REVIEW-CHECKLIST.md](REVIEW-CHECKLIST.md)), which the tool also
    did, at my request. That review found no behaviour change. It fixed two small things, one of which stops a
    tempting "cleanup" that would have changed output under some cultures.

  The three places where the rule was bent are listed below.
- **Five defects found, each with the check that caught it** ([LOG.md](LOG.md)):

  | # | Defect | Caught by |
  |---|---|---|
  | 1.6 | Test project missing `using Xunit` | compiler |
  | 1.7 | All 32 golden tests red for the wrong reason (the folder for received files didn't exist) | looking at the output, not the red count |
  | 1.8 | Four rule boundaries not pinned by any test | mutation testing (5 of 15 mutants survived at first) |
  | 2.4 | A wrong command amended the previous commit without running tests | reading `git log` and `git show` |
  | 2.5 | Golden master blind to culture-dependent case mapping, so a switch to `ToUpperInvariant()` would have passed every test | reading the code during the refactor; confirmed by making exactly that change |

- **No silent behaviour change and no invented API were detected in the refactor.** That is reported as
  observed, not as proof. The closest call was 2.5: a behaviour change the tests could not have seen.
- **The tests check something.** At `characterized`, 14 of 15 one-line mutants were caught. The survivor was
  proven to be dead code: [evidence/mutation-characterized.txt](evidence/mutation-characterized.txt). At
  `feature`, 6 of 6 mutants of the new code were caught:
  [evidence/mutation-feature.txt](evidence/mutation-feature.txt).

## How this was built

Four tags mark the phases:

| Tag | State | `dotnet test` |
|---|---|---|
| `before` | 239-line tangled `RentalPricer`, empty test project, instructions, log template | passes **vacuously**: the test project has no tests. This is not a coverage claim |
| `characterized` | golden master over 38 scenarios plus quirk tests; class unchanged | 45 passed |
| `refactored` | 9 refactor steps, plus 1 culture test added on the way (extended once) | 46 passed |
| `feature` | optional damage waiver ([docs/feature-spec.md](docs/feature-spec.md)) | 54 passed |

- **Characterization:** the golden master compares each scenario's printed quote with
  `tests/Legacy.Tests/approved/<name>.txt`. A mismatch writes `<name>.received.txt` for review. Two quirks needed
  their own tests:
  - The quote number comes from a static counter and depends on test order, so the golden master masks it and
    `QuirkTests` pins it.
  - Membership expiry is checked against the real clock, so the tests use expiry dates of tomorrow and
    yesterday.
- **Refactor:** an item catalog instead of an if-chain; extracted `ItemCharge`, `ResolveTier`, `MemberDiscount`,
  `ApplyCoupon`, `LateFee` and `RedeemPoints`; a `Tier` enum; named constants. One dead line removed, with a
  proof in the commit message. Kept on purpose:
  - every arithmetic expression, verbatim, so floating-point results can't drift;
  - banker's rounding;
  - culture-sensitive case mapping and formatting;
  - the static counter and warning list.

## Where the rule was bent

1. **The dead weekend-cap line was removed on an explained diff, not a test** (`1cd174c`). No test can see the
   change: it was the surviving mutant. The tool's proof is in the commit message. My own check of it is item 9
   of the review checklist.
2. **The feature's failing-test commit also changes production code.** It adds the `damageWaiver` parameter as
   an ignored stub, so the tests compile and fail at runtime rather than not building.
3. **One feature test could not fail first.** "No waiver line without the waiver" guards the existing
   behaviour, so it passes before and after.

## Trade-off: speed of generation against cost of verification

Generating the code was the cheap part. Most of the effort went into checking it:

- the approved outputs, checked against the rules by hand;
- 23 mutants in total (15 at `characterized`, 6 for the feature, and 2 one-off checks);
- reading every refactor step for evaluation order and culture-dependent calls.

The slow parts are what found the defects. Mutation testing found four untested boundaries in tests that all
passed. Reading the code found a gap the tests could not show. "All green" alone would have hidden both.

## Things I do not delegate on production code

In this repo even the final review was done by the tool, as an experiment in how far the rule and the tests
carry on their own (see [AUTHORSHIP.md](AUTHORSHIP.md)). On code that ships, these stay with me:

1. **Deciding what the correct behaviour is.** A golden master records what the code *does*, not what it
   *should* do. Approving an output is a business decision. The tool can show that a refactor kept behaviour;
   whether that behaviour is right is not its call.
2. **Approving a change I can't explain.** The rule's second branch only works if the person who merges can
   explain the diff. The tool's explanation of step 3 was correct here, but "the tool says it's dead code" is
   exactly the claim I have to check myself before it reaches production.
3. **Choosing what to test and where the risk is.** The tool's first test set passed and still missed four
   boundaries, and the culture gap only showed up while reading the code. Knowing which quirks (culture,
   clock, rounding, shared state) matter for *this* system comes from knowing the system and its users.
4. **Security, data and money rules.** Anything touching credentials, personal data or how much a customer
   pays gets a human read, however good the tests look.

## Run it

You need the .NET 10 SDK.

```powershell
dotnet test
```

Check a phase:

```powershell
git checkout characterized
```

```powershell
dotnet test
```

Run the mutation check (only works at tag `characterized`, whose code has the exact lines it changes):

```powershell
.\scripts\mutate.ps1
```

The scripts were tested in Windows PowerShell 5.1. They are written to run in PowerShell 7 too, but that is
untested.

## Done checklist

- [x] `dotnet test` passes at tags `before` (vacuously), `characterized`, `refactored` and `feature`
- [x] Every tool defect found is recorded with the check that caught it ([LOG.md](LOG.md))
- [x] Final diff reviewed line by line; checklist filled in ([REVIEW-CHECKLIST.md](REVIEW-CHECKLIST.md)).
  The review was done by the tool, at my request
- [x] At least 3 "things I do not delegate", with reasons
- [x] Authorship statement present ([AUTHORSHIP.md](AUTHORSHIP.md))
- [ ] I can explain every file without looking at it

## Versions used

Windows 11, .NET 10 (`net10.0`, built with SDK 11.0.100), xUnit 2.9.3, Microsoft.NET.Test.Sdk 18.12.0.

## License

MIT, see [LICENSE](LICENSE).
