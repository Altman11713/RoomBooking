---
name: implement-spec
description: Build the code for an approved spec in docs/specs, test first, one rule at a time. Use this when asked to implement a spec, or some of its rule IDs.
---

# Building a spec

You'll be given a spec file, and maybe the rule IDs to build. If no IDs are
given, build every rule that doesn't have a test yet.

## 1. Before writing any code

1. Read the spec and `CLAUDE.md`. If the spec isn't *Approved*, or it still
   has open questions, stop and tell me.
2. Run `dotnet run --file scripts/SpecCoverage.cs` to see which rules
   already have tests.
3. Post a short plan: the rules in the order you'll build them, the files
   you'll create or change, and anything in the spec that looks unclear.
   Then wait for my go-ahead.

## 2. For each rule (or a small group of rules that belong together)

1. **Write the test first.** Use the values from the matching acceptance
   case, and add `[Trait("Spec", "<ID>")]`. Tests of pure logic go in
   `tests/RoomBooking.Tests/Unit`, and anything over HTTP goes in
   `tests/RoomBooking.Tests/Api`.
2. **Watch it fail**, and check it fails for the reason you expect.
3. **Make it pass** with as little code as you can, following `CLAUDE.md`.
4. **Run everything**: `dotnet build` (with zero warnings), `dotnet test`
   and `dotnet format --verify-no-changes`. The format check catches a few
   style rules the build doesn't, such as the blank line between groups of
   usings.
5. **Explain** the core of what changed, then suggest a commit message.
   Don't commit until I say OK.

If the spec turns out to be wrong, unclear or impossible to test, stop.
Tell me what the problem is and suggest a change to the spec. Don't decide
it yourself.

## 3. Once the rules are built

1. Run `dotnet format --verify-no-changes`, `dotnet build`, `dotnet test`
   and the coverage script.
2. Ask the `reviewer` agent to check the work against the spec.
3. Show me what it found, with what you suggest for each point, and fix the
   ones I approve.
4. Once every rule in the spec is built and reviewed, set its status to
   *Implemented*.

## When it's finished

- Every rule has at least one test with its `Spec` trait, and the coverage
  script finds nothing missing.
- The build, the tests and the format check all pass.
- Everything the reviewer found is either fixed or answered.
- Any real choices made along the way are written up in
  `docs/DECISIONS.md`.
