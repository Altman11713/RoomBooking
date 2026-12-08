# NNN – <Feature name>

| | |
|---|---|
| Status | Draft / Approved / Implemented |
| Rule prefixes | `XXXX` (capital letters, one per area of the feature) |
| Last changed | YYYY-MM-DD |

## Summary

Two or three sentences: what this feature does and for whom.

## Scope

**In scope**
- ...

**Out of scope** (deliberately left out, with a word on why)
- ...

## Domain

The things this feature works with, their fields and types.

| Field | Type | Notes |
|---|---|---|
| | | |

## Rules

One row per rule. A rule is one testable statement. If a rule needs the word
"and" to describe two outcomes, split it.

| ID | Rule | On violation |
|---|---|---|
| XXXX-01 | ... | 400 / 404 / 409 / ... |

## API contract

For each endpoint: method, route, request, responses with status codes, and a
JSON example of the main success and error responses.

## Acceptance cases

Concrete examples with real values. Each one becomes at least one test.

| Case | Given | When | Then | Rules |
|---|---|---|---|---|
| 1 | | | | XXXX-01 |

## Decisions

Choices made while writing this spec. Larger ones go to `docs/DECISIONS.md`.

## Open questions

Anything not yet decided. A spec cannot be *Approved* while this has items.
