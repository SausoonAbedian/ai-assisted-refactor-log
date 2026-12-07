# Instructions for the AI coding tool (Claude Code)

The rules the tool worked under in this repo. Written at the start of the project (tag `before`) and followed from
then on. Claude Code loads `CLAUDE.md` automatically, and that file points here.

## The rule

**No generated change is merged without a test that failed first, or a diff I can explain line by line.**

- Characterization tests: each test must fail when the behaviour it pins changes. A test that passes against any
  implementation asserts nothing, and counts as a defect.
- Refactoring: behaviour stays the same. Every step ends with `dotnet test` green. A step that changes behaviour
  on purpose is not a refactoring step.
- New feature: the failing test is committed first, then the code that makes it pass.

## How to work

1. Work in small steps. One idea per step, one commit per step.
2. Run `dotnet test` after every step and show the result. Never say "tests pass" without running them.
3. Do not change `src/Legacy/RentalPricer.cs` behaviour while refactoring, including its quirks:
   - banker's rounding (`Math.Round` default);
   - culture-dependent `ToString("F2")`;
   - the static `QuotesIssued` counter and the `Warnings` list;
   - the year-difference loyalty check (`start.Year - memberSince.Year > 5`);
   - `DateTime.Now` in the expiry check.
   Fixing a quirk is a separate, named decision, never a side effect.
4. Use only APIs that exist in .NET 10 and xUnit 2.9. If unsure an API exists, say so instead of guessing.
5. Do not catch exceptions broadly. Do not add `try { } catch { }` to make a test pass.
6. Do not add packages unless asked.
7. When a suggestion is uncertain, say which part is uncertain.

## Out of scope

- Performance work, async, dependency injection frameworks.
- Changing the printed quote format, except where the feature spec says so.
