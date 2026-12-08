---
name: write-spec
description: Create a new feature spec or change an existing one in docs/specs. Use when a feature is described in words and needs to become rules before any code is written, or when a spec has to change.
---

# Write or change a spec

You are writing the spec, not the code. Do not create or edit anything outside
`docs/specs/` and `docs/DECISIONS.md` while using this skill.

## New spec

1. Copy `docs/specs/TEMPLATE.md` to `docs/specs/NNN-<feature>.md`, using the
   next free number.
2. Before filling it in, ask me the questions whose answers change behaviour
   (limits, edge cases, error codes). Ask at most five, in one message.
   Do not invent answers to them.
3. Fill in every section. For the rules:
   - One testable statement per rule. Split any rule with two outcomes.
   - Give each rule an ID: area prefix plus two digits (`BOOK-01`).
   - Say what happens on violation, with the status code.
4. Write acceptance cases with real values (real times, real ids), not
   descriptions. Every rule appears in at least one case.
5. Put anything not decided in *Open questions*. Leave status as *Draft*.
6. Ask the `spec-critic` subagent to review the spec. Fix what it finds or list
   it as an open question. Show me what changed.

## Changing a spec

- Never renumber or reuse an ID. Add new rules with the next free number.
- A rule that goes away stays in the table, marked **Removed** with a reason.
- A rule whose meaning changes keeps its ID; note the change under *Decisions*.
- Update *Last changed*. If the spec was *Implemented*, set it back to
  *Approved* and list the rule IDs whose code or tests now need work.

## Done when

- No empty sections (write "None." where there is nothing).
- Every rule ID appears in at least one acceptance case.
- `spec-critic` has run and its findings are handled.
