# The harness

How this repository is set up for working with an AI coding agent
(Claude Code), and why.

## Idea in one line

The spec is the source of truth. Every rule has an ID, every ID has a test,
and a script proves it. The agent builds; separate read-only roles check.

## Pieces

| File | What it is | Why |
|---|---|---|
| `CLAUDE.md` | Instructions the agent reads every session: stack, commands, workflow, conventions, definition of done | One place for the rules, so I don't repeat them in prompts |
| `docs/specs/TEMPLATE.md` | Spec template | Every spec has the same shape: scope, rules with IDs, API contract, acceptance cases |
| `docs/specs/001-room-booking-api.md` | The spec for this project | What to build, in testable rules |
| `.claude/skills/write-spec` | Procedure: idea → spec | Questions before answers; no code while specifying |
| `.claude/skills/implement-spec` | Procedure: spec → code, test first, one rule at a time | Small steps, each traceable to a rule ID |
| `.claude/agents/spec-critic.md` | Read-only role that attacks a spec | Finds gaps before they become code |
| `.claude/agents/reviewer.md` | Read-only role that reviews code against spec | Fresh context, didn't write the code, can't edit it |
| `scripts/SpecCoverage.cs` | Lists every rule and its tests; fails on gaps | "Specs lead to code" is checked, not claimed |
| `.editorconfig`, `Directory.Build.props` | Style and analyzers, warnings as errors | Conventions enforced by the compiler, not by hoping the agent remembers |
| `.claude/settings.json` | Agent may build/test freely; asks before adding packages or committing | I see every commit and every new dependency |
| `docs/DECISIONS.md` | Decision log | The "why" behind choices, for me and for the agent |
| `docs/TIMELOG.md` | Time per phase | Honest account of where time went |

**Skills vs. subagents.** Skills are procedures the main agent follows.
Subagents are roles with their own context and limited tools. Reviewing is a
subagent so the reviewer has not seen the code being written and cannot fix
things quietly; it can only report.

## Flow

```
idea → write-spec → spec-critic → I approve → implement-spec
     → (per rule: failing test → code → all tests → commit)
     → coverage script → reviewer → fixes → spec "Implemented"
```

## Setting up the project (on the PC)

Put these files in an empty folder, then:

```
git init
dotnet new gitignore
dotnet new sln -n RoomBooking
dotnet new webapi -n RoomBooking.Api -o src/RoomBooking.Api
dotnet new xunit -n RoomBooking.Tests -o tests/RoomBooking.Tests
dotnet add src/RoomBooking.Api package Microsoft.AspNetCore.OpenApi --version 10.0.15
dotnet sln add src/RoomBooking.Api tests/RoomBooking.Tests
dotnet add tests/RoomBooking.Tests reference src/RoomBooking.Api
dotnet add src/RoomBooking.Api package Swashbuckle.AspNetCore.SwaggerUI
dotnet add src/RoomBooking.Api package Microsoft.EntityFrameworkCore.Sqlite --version 10.0.15
dotnet add tests/RoomBooking.Tests package Microsoft.AspNetCore.Mvc.Testing --version 10.0.15
dotnet add tests/RoomBooking.Tests package Microsoft.Extensions.TimeProvider.Testing
```

Two versions are pinned on purpose (see D-008 in `docs/DECISIONS.md`):
the template's `Microsoft.AspNetCore.OpenApi` 10.0.8 pulls in a vulnerable
`Microsoft.OpenApi` 2.0.0, which fails restore with warnings as errors; and
without `--version`, EF Core Sqlite and Mvc.Testing resolve to 11.0.0, which
needs .NET 11. The `webapi` restore step fails until the OpenApi line has run;
that is expected.

Remove the template leftovers:
- `tests/RoomBooking.Tests/UnitTest1.cs` (empty placeholder test)
- `src/RoomBooking.Api/RoomBooking.Api.http` (calls `/weatherforecast`)
- `src/RoomBooking.Api/appsettings.Development.json` (a copy of `appsettings.json`)
- the `coverlet.collector` package from the test project (not used):
  `dotnet package remove coverlet.collector --project tests/RoomBooking.Tests`
- `<Nullable>` and `<ImplicitUsings>` in both `.csproj` files (already set in
  `Directory.Build.props`)

The template's weather forecast sample does not pass the strict analyzers
(CA1852), so replace `src/RoomBooking.Api/Program.cs` with:

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Room Booking API"));
}

app.Run();
```

Then `dotnet build` and `dotnet test` should pass, and
`dotnet run --file scripts/SpecCoverage.cs` should list 23 rules, all missing.
Commit this as the starting point: `chore: project skeleton and harness`.

## First prompts in Claude Code

1. `Use the spec-critic agent on docs/specs/001-room-booking-api.md.`
   Decide on its findings, update the spec, set status to *Approved*.
2. `Use the implement-spec skill on docs/specs/001-room-booking-api.md, starting with BOOK-07 and BOOK-08 (TimeRange, unit tests only).`
3. Continue rule group by rule group: validation (BOOK-01 to 05, 13), create and
   read (06, 12, 14), conflicts (07 to 10), concurrency (11), list, cancel, rooms.

## Spots where the agent is likely to slip

- **BOOK-02, offsets.** `System.Text.Json` happily reads a time without an
  offset as server-local time. Enforcing the rule means reading the times as
  strings (or a custom converter) and checking for the offset yourself.
- **BOOK-11, concurrency.** The test must really run requests in parallel
  (`Task.WhenAll`), and the lock must cover both the check and the insert.
- **SQLite and `DateTimeOffset`.** The EF Core SQLite provider cannot order or
  compare `DateTimeOffset` columns in SQL. Store UTC values and use a value
  converter, or do the comparison after loading. Expect this to come up.
