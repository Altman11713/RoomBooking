# Room Booking API

People book meeting rooms by time. A booking that overlaps another booking
for the same room is refused.

Built with an AI coding agent (Claude Code) working inside a harness: a set
of files that tell the agent how to work and check what it produces.

## The idea

The spec is the source of truth. Every rule in it has an ID, every ID has a
test, and a script proves it.

```
idea ──► spec ──► spec-critic ──► I approve ──► per rule: failing test → code → all checks → commit
                                                          ──► coverage script ──► reviewer ──► Implemented
```

The agent does the work; separate read-only agents check it; I decide.

## What is where

| File | What it does |
|---|---|
| `CLAUDE.md` | Standing instructions for the agent: stack, commands, workflow, conventions |
| `docs/specs/001-room-booking-api.md` | The spec: scope, 21 rules with IDs, API contract, 46 acceptance cases |
| `docs/DECISIONS.md` | Every choice between real alternatives, with what else was considered and why |
| `.claude/skills/write-spec` | Procedure: idea → spec. Questions first, no code |
| `.claude/skills/implement-spec` | Procedure: spec → code. One rule at a time, test first |
| `.claude/agents/spec-critic.md` | Read-only agent that attacks a spec before code is written |
| `.claude/agents/reviewer.md` | Read-only agent that reviews code against the spec |
| `.claude/settings.json` | What the agent may do alone (build, test) and what needs my OK (packages, commits, pushes) |
| `scripts/SpecCoverage.cs` | Lists every rule with its tests; fails when a rule has no test |
| `.editorconfig`, `Directory.Build.props` | Microsoft's C# conventions, enforced: a violation fails the build |

**Skills vs agents.** A skill is a procedure the main agent follows. An agent
is a separate instance with its own context and limited tools. Checking is
done by agents, so the checker never grades its own work and cannot fix
things quietly.

## Stack

.NET 10, ASP.NET Core minimal APIs, EF Core with SQLite, xUnit,
`TimeProvider` for the current time. Swagger UI for trying the API.

## Run it

```
dotnet build                                 # zero warnings: warnings are errors
dotnet test
dotnet run --file scripts/SpecCoverage.cs    # every rule has a test
dotnet run --project src/RoomBooking.Api     # then open http://localhost:5298/swagger
```

## Status

Harness and spec done; spec approved. Implementation not started.
