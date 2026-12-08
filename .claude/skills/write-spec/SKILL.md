---
name: write-spec
description: Create a new feature spec or change an existing one in docs/specs. Use when a feature is described in words and needs to become rules before any code is written, or when an approved spec has to change.
---

# Write or change a spec

You write the spec, not the code. While using this skill, change nothing
outside `docs/specs/` and `docs/DECISIONS.md`.

## New spec

1. Create `docs/specs/NNN-<feature>.md` with the next free number, using the
   layout below.
2. Before filling it in, ask me the questions whose answers change behaviour
   (limits, edge cases, status codes). One round, a few questions at a time,
   each with your recommendation. Do not invent the answers.
3. Write the rules: one testable statement per rule, an ID per rule (area
   prefix plus two digits, `BOOK-01`), and what happens on violation.
4. Write acceptance cases with real values (times, ids). Every rule appears in
   at least one case. The *Given* column lists everything that exists.
5. Anything undecided goes under *Open questions*. Status stays *Draft*.
6. Run the `spec-critic` agent. Show me its findings with your recommendation
   for each; apply what I approve.
7. Only I set the status to *Approved*.

## Changing a spec

- Never renumber or reuse an ID. New rules get the next free number.
- A rule that goes away stays in the table, marked **Removed**, with a reason.
- A rule whose meaning changes keeps its ID; log the change in
  `docs/DECISIONS.md`.
- Update *Last changed*. If the spec was *Implemented*, set it back to
  *Approved* and list the rule IDs whose code or tests need work.

## Layout

```
# NNN – <Feature>

| | |
|---|---|
| Status | Draft / Approved / Implemented |
| Rule prefixes | `XXXX` |
| Last changed | YYYY-MM-DD |

## Summary          two or three sentences
## Scope            in scope; out of scope with a reason each
## Domain           the things stored, their fields and types
## Rules            | ID | Rule | On violation |
## API contract     each endpoint with example JSON
## Acceptance cases | # | Given | When | Then | Rules |
## Decisions        pointer to docs/DECISIONS.md
## Open questions   "None." when empty; required for Approved
```
