# Room Booking API

People book meeting rooms by time. A booking that overlaps another booking
for the same room is refused.

The spec in `docs/specs/` is the source of truth. Code follows the spec,
never the other way round.

## Stack

- .NET 10, C#, ASP.NET Core minimal APIs
- EF Core with SQLite
- Swagger UI at `/swagger`
- xUnit; `WebApplicationFactory` for API tests
- `TimeProvider` for "now"; `FakeTimeProvider` in tests

Ask before adding any NuGet package.

## Commands

```
dotnet build                                 # zero warnings (warnings are errors)
dotnet test                                  # all green
dotnet run --file scripts/SpecCoverage.cs    # every spec rule has a test
dotnet run --project src/RoomBooking.Api     # then open /swagger
```

## How we work

1. **Spec first.** No feature code without a rule in the spec.
2. **Every rule has an ID** (`BOOK-07`). IDs are never renumbered or reused.
3. **One rule at a time, test first.** Write the test, see it fail, make it
   pass, run all tests.
4. **Spec wrong or unclear? Stop and ask me.** Do not guess, do not quietly
   change behaviour. Propose the spec change; I decide.
5. **Small steps I can follow.** I must be able to explain every file.
   After each step, explain the core of what changed: which files, what each
   change does, and why it was done that way. Skip the trivial details.
6. **Real choices go in `docs/DECISIONS.md`**: what we chose, what else we
   considered, why.

## Code

- Folders by feature: `Rooms/`, `Bookings/`, plus `Common/` and `Data/`.
- Endpoints stay thin: read the request, call a service, map the result.
  Rules live in services or domain types.
- The overlap check exists in one place only: `TimeRange.Overlaps`.
- Request and response types are records: `CreateBookingRequest`,
  `BookingResponse`. Never return EF entities.
- Times are `DateTimeOffset`, stored and returned in UTC. Never read the
  clock directly; inject `TimeProvider`.
- Errors are problem details (`Results.Problem`, `Results.ValidationProblem`)
  with the status codes from the spec.
- No `partial` classes.
- Never suppress a warning without a comment saying why.

## Tests

- A test that covers a rule carries `[Trait("Spec", "BOOK-07")]`.
- Names follow Microsoft's `Method_Scenario_ExpectedResult`:
  `CreateBooking_OverlapsExistingBooking_Returns409`.
- Code style and naming follow Microsoft's conventions, enforced by
  `.editorconfig`; the build fails on a violation.
- Arrange / Act / Assert, separated by blank lines.
- Fixed time from `FakeTimeProvider`, never the real clock.
- `Unit/` for pure logic, `Api/` for tests over HTTP (fresh SQLite database
  per test class).

## Commits

Conventional Commits with rule IDs, one rule or one coherent change each:
`feat(bookings): reject overlapping bookings [BOOK-07]`.
Propose the commit; I approve it. Never commit with failing tests or warnings.
