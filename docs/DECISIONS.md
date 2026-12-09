# Decisions

The real choices we made, with the newest at the bottom. Each one says what
we picked, what else we looked at, and why.

## D-001 Half-open time slots

A booking runs from its start up to, but not including, its end:
`[start, end)`. The other option was a closed range, `[start, end]`, where
the end minute belongs to the booking too.

We went half-open because back-to-back meetings (09–10, then 10–11) mustn't
clash. With half-open slots that falls out of a single comparison,
`a.start < b.end && b.start < a.end`, with no special cases.

## D-002 Times must have an offset, and are stored and returned in UTC

A time sent without an offset is refused. We use `DateTimeOffset`, and we
store and return everything in UTC.

We also considered reading a time without an offset as the server's local
time, and keeping whatever offset the client sent. We didn't, because a
booking shouldn't mean something different depending on where the server
happens to run. UTC also makes comparing and sorting simple, and EF Core's
SQLite provider can't compare `DateTimeOffset` values in SQL unless they're
all stored the same way.

## D-003 Records for request and response types

Requests and responses are `record` types, kept separate from the EF
entities. We also looked at classes with `get; set;`, anonymous objects, and
just returning the EF entities.

Records are short to write, can't be changed after they're created, and
compare by value, so a test can compare whole objects in one go. Keeping them
separate from the entities means the API's shape doesn't depend on the
database, and clients can't set fields like `id` or `createdAt`.

## D-004 `TimeProvider` for the current time

We inject `TimeProvider`, and tests use `FakeTimeProvider`. The other options
were calling `DateTimeOffset.UtcNow` directly or writing our own `IClock`
interface.

Rules that depend on "now" need testing right at the edge, such as a booking
that starts at exactly the current time. `TimeProvider` is built into .NET
and comes with a ready-made fake, so there was nothing to build.

## D-005 No time filter on a room's bookings

`GET /rooms/{roomId}/bookings` returns all of the room's bookings. We thought
about optional `from` and `to` query parameters.

We left them out to keep the project small. The filter would have added
three rules, its own validation and an encoding trap: a `+` in a query string
turns into a space. The spec lists it as a possible future feature.

## D-006 No maximum booking length

A booking can be any length. We considered a cap of 8 hours, and a rule that
a booking must start and end on the same day.

The task doesn't ask for a limit, and it would be one more rule. A limit
would catch typos, like an end date a month too late, so the spec lists it
as a possible future feature. "Same day" was out either way, because what
counts as a day depends on the time zone.

## D-007 Cancelling deletes the booking

Cancelling removes the booking for good. The alternative was a `Cancelled`
status, keeping the row (a soft delete).

Nothing in scope needs the history. A status would have to be filtered out
in every query: the overlap check, the list and the lookup. Forget it once,
and a cancelled booking keeps blocking its room.

## D-008 A missing `roomId` is a validation error

If `roomId` is missing, the response is 400 with an error on `roomId`
(BOOK-01). We could have treated it as an unknown room and returned 404.

"You didn't say which room" and "that room doesn't exist" are different
mistakes, and the client should be told which one it made. It costs very
little: the request reads `roomId` as `int?`, plus one check.

## D-009 A conflict (409) gives a plain message

The 409 is a problem details message along the lines of "Room 1 is already
booked for part of this time." (BOOK-07). We also considered listing every
booking it clashed with, or just their ids and times.

The plain message is the simplest, and the client can still find free slots
with `GET /rooms/{roomId}/bookings`. Leaving out names wouldn't protect
anything either, since without a login anyone can list a room's bookings.
The spec lists it as a possible future feature.

## D-010 A body that can't be read gives one 400, not per-field errors

If the body is empty, isn't JSON, or has a field of the wrong JSON type, the
response is a single 400 problem details, which is the framework's default
(BOOK-15). The alternative was to read every field loosely and report wrong
types field by field in `errors`, like the other validation errors.

Per-field reporting would need custom JSON handling for something a normal
client never runs into. The spec-critic review turned this one up.

## D-011 Code style: Microsoft's conventions, enforced by the build

We use Microsoft's default `.editorconfig` (`dotnet new editorconfig`)
unchanged, plus a short project section that turns the rules we enforce into
warnings. Warnings fail the build. Tests are named
`Method_Scenario_ExpectedResult`, following Microsoft's unit testing
guidance.

The first draft had a hand-picked list of rules, and we could also have
invented a house style. A known standard doesn't need defending, though, and
anyone can regenerate the base file. Because the build enforces it, the
conventions are checked rather than hoped for. The only thing we add on top
of Microsoft's defaults is mandatory braces: Microsoft prefers them but
doesn't enforce them.

## D-012 Package versions are pinned

Every package is added with an explicit version.
`Microsoft.AspNetCore.OpenApi`, `Microsoft.EntityFrameworkCore.Sqlite` and
`Microsoft.AspNetCore.Mvc.Testing` are on 10.0.15, the latest .NET 10 patch.
`Swashbuckle.AspNetCore.SwaggerUI` and
`Microsoft.Extensions.TimeProvider.Testing` are on 11.0.1, since both ship a
net10.0 build.

We also considered keeping the template's versions and letting
`dotnet package add` pick, suppressing the vulnerability warning, or moving
to .NET 11. But the webapi template's OpenApi 10.0.8 depends on
`Microsoft.OpenApi` 2.0.0, which has a known vulnerability
(GHSA-v5pm-xwqc-g5wc). With warnings as errors, that fails the restore. Left
unpinned, EF Core Sqlite and Mvc.Testing resolve to 11.0.0, which needs
.NET 11. Pinning everything makes the setup repeatable.

## D-013 A hand-written validator for new bookings

> Changed by D-027 and D-029: the class is now `BookingValidator`, and its method,
> `TryCreateBooking`, also makes the new booking. Its checks are now tested over
> HTTP, not on their own.

The input checks for `POST /bookings` (BOOK-01 to BOOK-05) live in one
hand-written class, `CreateBookingValidator`. We also looked at .NET 10's
built-in validation for minimal APIs, which uses DataAnnotations attributes,
and at the FluentValidation package.

Our rules don't sit well in attributes: `bookedBy` is trimmed before its
length is measured, the times need a strict format, BOOK-13 fixes the order
of the checks, and BOOK-04 needs the current time. Written by hand, each rule
is a few plain lines that are easy to read and to test without HTTP, and we
need no new package.

## D-014 Request times are read as strings

`CreateBookingRequest` has `start` and `end` as strings, and the validator
parses them. The other options were `DateTimeOffset` properties, or a custom
JSON converter that only accepts our format.

With `DateTimeOffset`, System.Text.Json quietly accepts a time with no offset
and treats it as the server's local time, which BOOK-03 forbids. A custom
converter would refuse it, but a converter failure makes the whole body
unreadable: that gives the BOOK-15 response, with no error on the field,
while BOOK-03 asks for an error on `start` or `end`. Reading strings puts
time errors next to the other field errors.

## D-015 Fractions of a second: up to seven digits

A time may have up to seven digits after the decimal point. Anything longer
is refused (BOOK-03, case 47). This was added to the spec while building
BOOK-03, because the spec said only "optional fractional seconds".

The other options were accepting any number of digits and rounding, or
cutting off the extra ones. But .NET's `DateTimeOffset` holds at most seven
digits (100 nanoseconds), so a longer time couldn't be "kept exactly as
sent". Refusing it is honest and matches "refused rather than guessed at".

## D-016 Times are checked by shape first, then parsed

> Changed by D-027: after the regular expression, plain `DateTimeOffset.TryParse`
> now checks the values instead of `TryParseExact`, and reads `Z` as UTC. The last
> paragraph no longer applies.

A time from the client is checked twice. A regular expression checks its
shape against the spec's format, character by character. Then
`DateTimeOffset.TryParseExact` checks that the values are real: no 30
February, no hour 25, and an offset .NET can hold.

We started with `TryParseExact` alone, but the tests showed it's more
lenient than its name suggests: it accepts `+0100` as an offset (no colon)
and a point with no digits after it (`10:00:00.`). We also considered
writing a parser by hand, or accepting the leniency and changing the spec.
The regular expression reads like the spec's own description of the format,
and the parser still does the calendar maths we shouldn't write ourselves.

After the review we also stopped using a separate `Z` format. That format
only meant UTC because of `DateTimeStyles.AssumeUniversal`, and without it a
`Z` time would quietly be read as the server's local time, which tests on a
machine set to UTC can't notice. Now a trailing `Z` is rewritten as `+00:00`
before parsing, so one format reads every time and nothing depends on the
machine's time zone.

## D-017 The database is created at startup with `EnsureCreated`

When the API starts, `Database.EnsureCreated()` creates the SQLite database
and its tables if they don't exist yet. The other option was EF Core
migrations.

Migrations earn their keep when a schema changes over time and existing
data has to move along with it. Here the schema is fixed and there's no data
worth keeping between versions: if the model changes, deleting the file is
enough. Migrations would also mean installing the `dotnet-ef` tool and
checking generated files into the repo. `EnsureCreated` can't be mixed with
migrations later, so if the project ever needs them, this decision has to be
revisited first.

## D-018 Each API test class gets its own SQLite file

> Replaced by D-028: each test now gets its own SQLite file.

The test factory points the API at a new temporary SQLite file, with a
random name, and deletes it afterwards. xUnit makes one factory per test
class, so each class starts with an empty database. We also considered
in-memory SQLite, kept alive by one open connection.

In-memory is a little faster, but every request would share that one
connection, and a SQLite connection can't safely serve several requests at
once. BOOK-11 sends twenty requests at the same moment, so the tests need
the same setup as production: a file, with a connection per request.

## D-019 The booking service returns result records, not HTTP responses

> Replaced by D-027.

`BookingService.CreateAsync` returns one of a few small records, such as
`BookingCreated` or `BookingInvalid`, and the endpoint turns each into a
response with a `switch`. We also considered letting the service return
`IResult` directly, or throwing exceptions for outcomes like "room not
found".

Returning `IResult` would put HTTP into the rules, and exceptions would hide
ordinary outcomes in control flow that's hard to follow. With records, the
service says what happened, the endpoint decides how that looks over HTTP,
and each new rule adds one record and one line in the `switch`.

## D-020 Conflicts are found in memory, with `TimeRange.Overlaps`

To check a new booking, the service loads every booking for the same room
and asks `TimeRange.Overlaps` about each one. We also considered putting the
overlap condition in the database query, so that SQLite returns only the
bookings that clash.

`CLAUDE.md` says the overlap check exists in one place only. A query would
repeat the same comparison in a second form, and the two could drift apart.
SQLite also can't compare `DateTimeOffset` values in SQL, so the query would
need the times stored differently, for example as ticks through a value
converter. Loading the room's bookings avoids both.

The cost is that the work grows with the number of bookings a room has ever
had, since nothing is deleted except by cancelling. That's fine at this
size. If it ever matters, the query could first narrow the list down (for
example, to bookings that end after the new one starts) once times are
stored in a form SQLite can compare, with `TimeRange.Overlaps` still making
the final call.

## D-021 A JSON converter writes UTC times with `Z`

> Replaced by D-027.

One small converter, `UtcDateTimeOffsetJsonConverter`, is registered for the
whole API. It writes every `DateTimeOffset` in UTC as
`yyyy-MM-ddTHH:mm:ss.FFFFFFFZ`, so `createdAt` gets the same treatment as
`start` and `end`. We also considered formatting the times as strings inside
`BookingResponse`, or returning `DateTime` values in UTC, which
System.Text.Json already writes with a `Z`.

On its own, System.Text.Json writes a UTC `DateTimeOffset` as `+00:00`, and
BOOK-10 asks for `Z`. Strings in the response would lose the information
that these fields are times, and `DateTime` would break the `CLAUDE.md` rule
that times are `DateTimeOffset`. The converter fixes the output in one
place.

`FFFFFFF` keeps up to seven digits after the point but drops trailing zeros,
so `.50` comes back as `.5`. Keeping the exact digits would mean storing the
original text, so we changed the spec instead: fractions are now "kept to
the precision they were sent with", and trailing zeros may be dropped.

## D-022 One in-process lock around the overlap check and the insert

> The lock is now a static field in `BookingService`, not its own class (D-027). The
> reasoning below still holds. Being static, it is shared by every copy of the app in one
> process. That only happens in tests, where unrelated tests then wait for each other for
> a moment, which can shift the timing of case 31.

`BookingService` takes one shared lock, `BookingWriteLock` (a `SemaphoreSlim`
with one slot, registered as a singleton), before it loads the room's
bookings, and releases it once the new booking is stored. We also considered
a SQLite transaction started with `BEGIN IMMEDIATE`, which makes SQLite
itself queue the writers, and a database constraint.

Without a lock, two overlapping requests can both load the bookings before
either one stores anything, so both pass the check. The tests showed this:
6 of 20 requests for the same slot were stored. A database constraint can't
help, because SQLite can't express "no overlapping ranges". A `BEGIN
IMMEDIATE` transaction would also work across several processes sharing the
file, but it relies on SQLite's own locking, and a different database would
need different code. The in-process lock is the simplest thing that works,
and its limit, one running copy of the API, is already in the spec's scope.

There's one lock for all rooms, not one per room. Requests for different
rooms wait for each other for a few milliseconds, which doesn't matter here,
and a lock per room would need a dictionary of locks to manage.

## D-023 Lists are sorted in C#, not in SQL

`GET /rooms` sorts the rooms by name with `StringComparer.Ordinal`, and
`GET /rooms/{roomId}/bookings` sorts bookings by `start`, both in C# after
loading. The other option was `OrderBy` in the database query.

For bookings, SQLite can't sort `DateTimeOffset` values, for the same reason
it can't compare them (D-020). For rooms, the spec asks for ordinal order,
and only C# guarantees exactly that: the database's sorting follows its own
collation rules. Culture-aware sorting really does differ here, since Danish
rules treat "Aa" as "Å" and put Aalborg and Aarhus last. Both lists are
small enough that sorting them in memory costs nothing.

## D-024 An id of the wrong kind gets the framework's plain 404

`/bookings/abc` and `/rooms/abc/bookings` don't match any endpoint, because
the routes only accept a Guid (`{id:guid}`) or a whole number
(`{roomId:int}`). The framework answers with a 404 problem details titled
"Not Found", with no `detail`. We considered reading the ids as strings and
parsing them in each endpoint, so they would get "Booking not found" or
"Room not found" like an unknown id does.

The status code is what a client acts on, and it's the same 404 either way.
Matching the titles would mean three endpoints taking strings and parsing
them by hand, instead of letting the route do it. The reviewer pointed out
that the spec's contract didn't say this, so the spec now does.

## D-025 A body that isn't sent as JSON gets 415

A `POST /bookings` whose `Content-Type` isn't `application/json` gets 415
Unsupported Media Type, the framework's answer, as problem details (BOOK-15,
case 48). The reviewer found that the spec only mentioned 400. We could have
turned it into a 400 to match.

415 is the correct HTTP status for "I don't accept that format", and it
tells the client exactly what's wrong. Changing it would take extra code to
hide useful information, so the spec now names it.

## D-026 Endpoints return typed results, so Swagger shows every response

> The test that read the OpenAPI document was removed in D-029.

The endpoints used to return `IResult`, which tells the framework nothing
about what can come back, so Swagger showed every endpoint with a single
"200 OK" and no body. Now each endpoint's return type lists its possible
results, such as `Results<Ok<BookingResponse>, ProblemHttpResult>`, and the
framework reads the success responses and their shapes from that. A problem
result doesn't have a fixed status code, so each route also names the
problem codes it can give with `ProducesProblem`. A test reads the OpenAPI
document and checks every endpoint against the spec.

We considered leaving `IResult` and describing every response by hand with
`Produces<T>(...)` on each route. That keeps the descriptions apart from the
code that sends the responses, so the two can drift. With typed results, the
compiler checks that an endpoint only returns what its type says. The API
itself behaves exactly as before.

## D-027 Less code, easier to follow on a first read

Once every rule worked and was reviewed, we cut the code down without
changing what it does. The API tests stayed untouched while the code
changed, which is how we know the behaviour over HTTP is the same. We made
five changes:

- **The booking service returns the HTTP result itself** (replaces D-019).
  The endpoint is one line that calls the service. The result records, the
  `switch` that mapped them and its "can't happen" branch are gone. The
  rules now know about HTTP, which D-019 avoided. In an API this small,
  that costs less than the extra layer did.
- **Times go out as UTC `DateTime`** (replaces D-021). System.Text.Json
  writes a UTC `DateTime` with a `Z`, drops trailing zeros (`.50` becomes
  `.5`), and keeps up to seven digits, which is exactly what our converter
  did. So the converter, its registration and its tests are gone. Times are
  still `DateTimeOffset` everywhere else.
- **Plain `DateTimeOffset.TryParse` after the shape check** (replaces the
  last paragraph of D-016). Once the regex has checked the shape, `TryParse`
  reads `Z` as offset 0 on any machine, and refuses 30 February, hour 24 and
  offsets beyond ±14:00. We checked this on a machine set to +01:00. The
  "rewrite `Z` as `+00:00`" step is gone.
- **The lock is one static field in `BookingService`** (changes D-022). A
  separate class registered as a singleton did the same job with more to
  explain.
- **Small records sit next to the code that uses them**, and `GET /rooms`
  queries the database in its endpoint. Its only rule, the sort order
  (ROOM-01), is one line, so a service would add a file without making
  anything clearer.

## D-028 Each API test gets its own app and database

Every API test now starts its own copy of the app, with its own empty
SQLite file, and puts in only the bookings its case needs (replaces D-018).
Before, each test class shared one database, so tests had to use different
time slots to stay out of each other's way, and the review found 409s that
could come from the wrong booking.

It's a little slower, because each test starts the app. In return, every
test can be read on its own: its Arrange section is the case's "Given".

## D-029 One test per acceptance case, and nothing beyond the spec

The tests now follow the spec's acceptance table. Every one of the 48 cases
is checked over HTTP, with its number in a comment. Cases that differ only in
their input share one `[Theory]` (3 to 7, 13 and 14, and 15, 16, 17 and 47),
and a theory may add a few inputs the spec's wording rules in or out. The
tests are grouped in five files by what the client does: create, invalid
input, conflicts, reading and cancelling. `TimeRange` keeps its unit tests,
because it's pure logic. We went from 19 files and 1,339 lines to 7 files and
784 lines.

What we dropped, and what it costs:

- **The validator's unit tests.** Their main cases now run over HTTP, along
  with the edge cases that guard the parser change in D-027: seven digits
  after the point, a negative offset, no seconds, a space instead of `T`, a
  trailing newline, +15:00, and an end without an offset. These edge cases
  are no longer tested: a start one tick before now, a past start written
  with an offset, start and end equal but written with different offsets, an
  end one tick after the start, a name of only non-breaking spaces, and an
  unreadable end while the start is still checked against now.
- **The OpenAPI test** (D-026). It checked Swagger, which isn't in the
  spec. If an endpoint loses its `ProducesProblem`, no test will notice.
- **The tests that ran in Production**: case 29 in Production, and an
  unexpected error giving a 500 problem details. The tests run in
  Development. `ThrowOnBadRequest = false` makes BOOK-15 behave the same in
  both, and `UseExceptionHandler()` still turns unexpected errors into
  problem details, but no test checks either any more.

To show that new tests that passed at once really check something, we broke
the code on purpose: touching bookings counted as overlapping, "now" refused
as a start, names not trimmed, lists sorted by creation, no lock, numbers
read from strings, and a different "room not found" message. Each time, the
cases for that rule failed. Case 31 (two overlapping requests at once)
depends on timing: it failed 6 times out of 6 when run alone without the
lock, but can pass by chance when every test runs together. Case 30, with
twenty requests, caught it every time.

The second review found that the first version of these tests had dropped
checks along the way: the `"roomId": "1"` input that guards
`NumberHandling = Strict`, problem details on the 415, the empty body on a
204, and several `detail` texts. They are back.
