---
name: implement-spec
description: Build the code for an approved spec in docs/specs, test first, one rule at a time. Use when asked to implement a spec or some of its rule IDs.
---

# Implement a spec

Input: a spec file, and optionally the rule IDs to build. Without IDs, build
every rule that has no test yet.

## 1. Before any code

1. Read the spec and `CLAUDE.md`. If the spec is not *Approved* or has open
   questions, stop and tell me.
2. Run `dotnet run --file scripts/SpecCoverage.cs` to see which rules have
   tests already.
3. Post a short plan: the rules in order, the files you will create or
   change, and anything in the spec that looks unclear. Wait for my go-ahead.

## 2. For each rule, or a small group of rules that belong together

1. **Test first.** Use the values of the matching acceptance case and add
   `[Trait("Spec", "<ID>")]`. Pure logic goes in `tests/RoomBooking.Tests/Unit`,
   anything over HTTP in `tests/RoomBooking.Tests/Api`.
2. **See it fail**, for the reason you expect.
3. **Make it pass** with the least code, following `CLAUDE.md`.
4. **Run everything**: `dotnet build` (zero warnings) and `dotnet test`.
5. **Explain** the core of what changed, then propose the commit message.
   Commit only after my OK.

If the spec turns out wrong, unclear or impossible to test: stop, describe
the problem and propose a spec change. Do not decide it yourself.

## 3. When the rules are done

1. Run `dotnet format --verify-no-changes`, `dotnet build`, `dotnet test` and
   the coverage script.
2. Ask the `reviewer` agent to review the work against the spec.
3. Show me its findings with what you propose for each. Fix what I approve.
4. When every rule of the spec is built and reviewed, set its status to
   *Implemented*.

## Done means

- Every rule has at least one test with its `Spec` trait; the coverage
  script reports no gaps.
- Build, tests and format check pass.
- Reviewer findings are fixed or answered.
- Real choices made while building are in `docs/DECISIONS.md`.
