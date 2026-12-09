# Room Booking API

A small API for booking meeting rooms. You pick a room and a time slot, and
if someone already has that room for any part of the slot, your booking is
refused.

I built it with Claude Code, an AI coding agent, working inside a harness: a
handful of files that tell the agent how I want it to work and that check
what it produces.

## How it works

Everything starts from the spec. Each rule in it has an ID, each ID needs at
least one test, and a small script checks that none are missing.

```
idea ──► spec ──► spec-critic ──► I approve ──► per rule: failing test → code → all checks → commit
                                                          ──► coverage script ──► reviewer ──► Implemented
```

In short: the agent writes the code, separate read-only agents check it, and
I make the decisions.

## Where things are

| File | What it's for |
|---|---|
| `CLAUDE.md` | The agent's standing instructions: the stack, the commands, how we work and the code conventions |
| `docs/specs/001-room-booking-api.md` | The spec: what's in and out of scope, 21 numbered rules, the API contract and 48 acceptance cases |
| `docs/DECISIONS.md` | Every real choice I made, what I weighed it against, and why |
| `.claude/skills/write-spec` | How the agent turns an idea into a spec. It asks me questions first and writes no code |
| `.claude/skills/implement-spec` | How the agent turns a spec into code: one rule at a time, test first |
| `.claude/agents/spec-critic.md` | A read-only agent that picks holes in a spec before any code is written |
| `.claude/agents/reviewer.md` | A read-only agent that checks finished code against the spec |
| `.claude/settings.json` | What the agent may do on its own (build, test) and what it has to ask me first (packages, commits, pushes) |
| `scripts/SpecCoverage.cs` | Lists each rule with its tests, and fails if a rule has none |
| `.editorconfig`, `Directory.Build.props` | Microsoft's C# conventions. Break one and the build fails |

**Skills and agents.** A skill is a set of steps the main agent follows. An
agent is a separate instance with its own context and only the tools I give
it. I use agents for the checking, so whoever checks the work never marks
their own homework and can't quietly fix things on the side.

## Stack

.NET 10 with ASP.NET Core minimal APIs, EF Core on SQLite, and xUnit for the
tests. The current time comes from `TimeProvider`, so tests can control it.
Swagger UI is there for trying the API by hand.

## Running it

```
dotnet build                                 # warnings count as errors, so this must be clean
dotnet test
dotnet run --file scripts/SpecCoverage.cs    # checks that every rule has a test
dotnet run --project src/RoomBooking.Api     # then open http://localhost:5298/swagger
```

## Status

The spec is implemented. All 21 rules were built test first, one at a time,
and every rule has at least one test, which the coverage script checks. A
review of the finished code against the spec found nothing that had to be
fixed; what it did find is fixed or answered, and the choices are in
`docs/DECISIONS.md`.
