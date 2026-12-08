---
name: implement-spec
description: Build the code for an approved spec in docs/specs, test first, one rule at a time. Use when asked to implement a spec or some of its rule IDs.
---

# Implement a spec

Input: a spec file, and optionally a list of rule IDs. If no IDs are given,
implement every rule that does not yet have a test.

## Before writing code

1. Read the spec and `CLAUDE.md`. If the spec status is *Draft* or it has open
   questions, stop and tell me.
2. Run `dotnet run --file scripts/SpecCoverage.cs` to see which rules already
   have tests.
3. Write a short plan in the chat: the order you will take the rules in, the
   files you expect to create or change, and anything in the spec that seems
   unclear. Wait for my go-ahead.

## For each rule (or small group of rules that belong together)

1. Write the test first, with `[Trait("Spec", "<ID>")]`. Use the matching
   acceptance case's values. Pure logic goes in `tests/.../Unit`,
   anything over HTTP in `tests/.../Api`.
2. Run it and confirm it fails for the right reason.
3. Write the least code that makes it pass, following `CLAUDE.md`.
4. Run the full suite: `dotnet test`. Then `dotnet build` (zero warnings).

If the spec turns out to be wrong, unclear or impossible to test, stop and
describe the problem. Do not decide it yourself.

## When all rules are done

1. Run `dotnet format`, `dotnet build`, `dotnet test` and the coverage script.
2. Ask the `reviewer` subagent to review the work against the spec.
3. Show me its findings, with what you propose to fix.
4. After fixes, set the spec status to *Implemented*.
