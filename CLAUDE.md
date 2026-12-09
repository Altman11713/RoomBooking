# Room Booking API

People book meeting rooms by time. If a booking overlaps another booking for
the same room, it's refused.

The spec in `docs/specs/` is the source of truth. The code follows the spec,
never the other way round.

## Stack

- .NET 10 and C#, with ASP.NET Core minimal APIs
- EF Core on SQLite
- Swagger UI at `/swagger`
- xUnit for tests, with `WebApplicationFactory` for the API tests
- `TimeProvider` for the current time, and `FakeTimeProvider` in tests

Ask me before adding any NuGet package.

## Commands

```
dotnet build                                 # must have zero warnings (warnings count as errors)
dotnet test                                  # everything must pass
dotnet run --file scripts/SpecCoverage.cs    # checks that every rule in the spec has a test
dotnet run --project src/RoomBooking.Api     # then open /swagger
```

## How we work

1. **Spec first.** Don't write feature code unless there's a rule in the
   spec for it.
2. **Every rule has an ID**, like `BOOK-07`. IDs are never renumbered or
   reused.
3. **One rule at a time, test first.** Write the test, watch it fail, make
   it pass, then run all the tests.
4. **If the spec is wrong or unclear, stop and ask me.** Don't guess, and
   don't quietly change how things behave. Suggest a change to the spec, and
   I'll decide.
5. **Take small steps I can follow.** I need to be able to explain every
   file. After each step, walk me through the core of what changed: which
   files, what each change does, and why you did it that way. Skip the
   trivial details.
6. **Write real choices down in `docs/DECISIONS.md`**: what we chose, what
   else we considered, and why.

## Code

- Favour readability: someone new to the codebase should be able to follow
  any file on a first read. Prefer fewer files and fewer concepts to
  elaborate structure. Small records live in the file of the code that
  uses them.
- Folders are by feature: `Rooms/` and `Bookings/`, plus `Data/`.
- Keep endpoints thin: read the request and call a service, which returns
  the HTTP result. The rules live in services or domain types. A read whose
  only rule is its sort order, like `GET /rooms`, may query the database in
  the endpoint.
- The overlap check lives in exactly one place: `TimeRange.Overlaps`.
- Request and response types are records, like `CreateBookingRequest` and
  `BookingResponse`. Never return EF entities.
- Times are stored as `DateTimeOffset` in UTC, and returned as UTC
  `DateTime`, which JSON writes with a `Z`. Never read the clock directly;
  inject `TimeProvider` instead.
- Errors are problem details (`TypedResults.Problem`, `TypedResults.ValidationProblem`),
  with the status codes the spec gives.
- No `partial` classes.
- Never suppress a warning without a comment explaining why.

## Tests

- A test that covers a rule carries `[Trait("Spec", "BOOK-07")]`.
- Test names follow Microsoft's `Method_Scenario_ExpectedResult` pattern,
  for example `CreateBooking_OverlapsExistingBooking_Returns409`.
- Code style and naming follow Microsoft's conventions. `.editorconfig`
  enforces them, and the build fails if one is broken.
- Each test has Arrange, Act and Assert sections, separated by blank lines.
- Tests get a fixed time from `FakeTimeProvider`, never the real clock.
- Pure logic is tested in `Unit/`, and anything over HTTP in `Api/`. Each
  API test gets its own fresh app and SQLite database.
- One test per acceptance case in the spec, with the case number in a
  comment. A `[Theory]` may add a few more inputs for the same rule. No two
  API tests check the same thing; unit tests of pure logic, like
  `TimeRange`, may repeat cases the API tests also cover.

## Commits

Use Conventional Commits with the rule IDs, and keep each commit to one rule
or one coherent change, for example
`feat(bookings): reject overlapping bookings [BOOK-07]`.
Suggest the commit, and I'll approve it. Never commit with failing tests or
with warnings.
