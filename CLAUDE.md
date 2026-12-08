# Room Booking API

A small ASP.NET Core API where people book meeting rooms by time. A booking
that overlaps another booking for the same room is refused.

The behaviour is defined in `docs/specs/`. The spec is the source of truth:
code follows the spec, never the other way round.

## Stack

- .NET 10, C#, ASP.NET Core minimal APIs
- EF Core with SQLite
- Built-in OpenAPI (`Microsoft.AspNetCore.OpenApi`) + Swagger UI at `/swagger`
- xUnit, `WebApplicationFactory` (`Microsoft.AspNetCore.Mvc.Testing`) for API tests
- `TimeProvider` for anything that needs "now"; `FakeTimeProvider`
  (`Microsoft.Extensions.TimeProvider.Testing`) in tests

Do not add other NuGet packages without asking first.

## Commands

```
dotnet build                         # must pass with zero warnings
dotnet test                          # all tests must pass
dotnet format --verify-no-changes    # style check
dotnet run --file scripts/SpecCoverage.cs   # every spec rule has a test
dotnet run --project src/RoomBooking.Api    # then open /swagger
```

## Workflow

1. **Spec first.** No feature code without a spec in `docs/specs/`. Use the
   `write-spec` skill to create or change one.
2. **Rule IDs.** Every rule in a spec has an ID such as `BOOK-06`. IDs never
   change meaning and are never reused. A removed rule is marked *Removed*.
3. **Test first, one rule at a time.** Use the `implement-spec` skill. For each
   rule: write the failing test, make it pass, run the full test suite.
4. **Spec is wrong or unclear?** Stop. Do not guess and do not change behaviour
   quietly. Describe the problem and propose a spec change for me to approve.
5. **Review before done.** Use the `reviewer` subagent on the finished work. It
   did not write the code, so it is not grading its own work.
6. **Decisions.** When we choose between real alternatives, add an entry to
   `docs/DECISIONS.md`.

## Structure

```
src/RoomBooking.Api/
  Program.cs              # wiring only: services, middleware, endpoint mapping
  Rooms/                  # one folder per feature
  Bookings/
  Common/                 # shared types, e.g. TimeRange, error helpers
  Data/                   # AppDbContext, seed data
tests/RoomBooking.Tests/
  Unit/                   # pure logic, no HTTP, no database
  Api/                    # through HTTP with WebApplicationFactory
docs/specs/               # specs, one file per feature
docs/DECISIONS.md         # decision log
docs/TIMELOG.md           # time spent, by phase
```

## C# conventions

- File-scoped namespaces. Namespace matches folder: `RoomBooking.Api.Bookings`.
- One public type per file; file name = type name.
- PascalCase for types, methods, properties. `_camelCase` for private fields.
  camelCase for locals and parameters. No abbreviations (`booking`, not `bk`).
- Async methods end in `Async` and take a `CancellationToken` as last parameter.
- Request and response types are `record`s named `<Action><Thing>Request` and
  `<Thing>Response`, e.g. `CreateBookingRequest`, `BookingResponse`.
  Never return EF entities from an endpoint.
- Endpoints live in `<Feature>Endpoints.cs` as a static `Map<Feature>Endpoints`
  extension method. Endpoints stay thin: validate, call a service, map result.
- Business rules live in services or domain types, not in endpoints.
  The overlap rule exists in exactly one place: `TimeRange.Overlaps`.
- Times are `DateTimeOffset`. Store and return UTC. Never call
  `DateTime.Now` or `DateTimeOffset.UtcNow`; inject `TimeProvider`.
- Errors use RFC 9457 problem details (`Results.Problem`,
  `Results.ValidationProblem`). Status codes as defined in the spec.
- Nullable reference types are on and warnings are errors. Fix the cause;
  do not suppress a warning without a comment explaining why.

## Test conventions

- Every test that covers a spec rule carries `[Trait("Spec", "BOOK-06")]`.
  A test may cover several rules (one trait per rule).
- Test names describe behaviour in plain words:
  `Create_returns_409_when_booking_overlaps_existing`.
- Arrange / Act / Assert, separated by a blank line. No logic in tests.
- Use a fixed `FakeTimeProvider` time, never the real clock.
- API tests use a fresh SQLite database per test class.

## Commits

Conventional Commits, with the spec rule IDs where relevant:

```
feat(bookings): reject overlapping bookings [BOOK-06, BOOK-07]
test(bookings): cover concurrent create [BOOK-10]
docs(spec): clarify list window filter [LIST-02]
```

Small commits: one rule or one coherent change per commit. Never commit with
failing tests or build warnings.

## Definition of done

- [ ] Every rule in the spec has at least one test with its `Spec` trait
- [ ] `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes` pass
- [ ] `scripts/SpecCoverage.cs` reports no gaps
- [ ] Reviewer subagent has run; its findings are fixed or answered
- [ ] Spec status updated; decisions logged
