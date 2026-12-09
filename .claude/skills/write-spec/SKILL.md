---
name: write-spec
description: Write a new feature spec, or change an existing one, in docs/specs. Use this when someone describes a feature in words and it needs turning into rules before any code is written, or when an approved spec has to change.
---

# Writing or changing a spec

Your job here is the spec, not the code. While you're using this skill,
don't touch anything outside `docs/specs/` and `docs/DECISIONS.md`.

## A new spec

1. Create `docs/specs/NNN-<feature>.md`, using the next free number and the
   layout at the bottom of this file.
2. Before you fill it in, ask me the questions whose answers change how
   things behave: limits, edge cases, status codes. Do it in one round, a
   few questions at a time, and give your recommendation for each. Don't
   make up the answers yourself.
3. Write the rules. Each rule says one thing that a test can check, gets its
   own ID (an area prefix plus two digits, like `BOOK-01`), and says what
   happens when it's broken.
4. Write the acceptance cases with real values: actual times, actual ids.
   Every rule needs at least one case. The *Given* column lists everything
   that exists before the case starts.
5. Anything still undecided goes under *Open questions*, and the status
   stays *Draft*.
6. Run the `spec-critic` agent. Show me what it found, with your
   recommendation for each point, and apply the ones I approve.
7. Only I can set the status to *Approved*.

## Changing a spec

- Never renumber an ID or reuse an old one. A new rule gets the next free
  number.
- If a rule goes away, leave it in the table, mark it **Removed** and say
  why.
- If a rule's meaning changes, it keeps its ID, and the change gets logged
  in `docs/DECISIONS.md`.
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
## Scope            what's included; what's left out, with a reason for each
## Domain           what gets stored, with its fields and types
## Rules            | ID | Rule | If the rule is broken |
## API contract     each endpoint, with example JSON
## Acceptance cases | # | Given | When | Then | Rules |
## Decisions        a pointer to docs/DECISIONS.md
## Open questions   "None." if there aren't any; must be empty before Approved
```
