# Decisions

Choices between real alternatives. Newest last. Each entry: what we chose,
what else we considered, and why.

## D-001 Half-open time slots

**Chose** `[start, end)`. **Considered** closed `[start, end]`.
**Why** back-to-back meetings (09–10, 10–11) must not conflict. With
half-open slots that follows from one comparison:
`a.start < b.end && b.start < a.end`.

## D-002 Offsets required; times stored and returned in UTC

**Chose** refuse times without an offset; use `DateTimeOffset`; store and
return UTC.
**Considered** reading a time without an offset as server-local time;
keeping the client's original offset.
**Why** a booking's meaning must not depend on where the server runs. UTC
makes comparing and ordering plain, and EF Core's SQLite provider cannot
compare `DateTimeOffset` values in SQL unless they are stored uniformly.

## D-003 Records for request and response types

**Chose** `record` types, separate from the EF entities.
**Considered** classes with `get; set;`; anonymous objects; returning the EF
entities.
**Why** they are immutable data carriers with value equality: short to
write, and tests can compare whole objects. Separate from entities so the
API shape does not depend on the database and clients cannot set fields such
as `id` or `createdAt`.

## D-004 `TimeProvider` for the current time

**Chose** inject `TimeProvider`; `FakeTimeProvider` in tests.
**Considered** calling `DateTimeOffset.UtcNow`; an own `IClock` interface.
**Why** rules that depend on "now" must be testable at exact boundaries
(start equal to now). `TimeProvider` is built into .NET and comes with a
ready-made fake.

## D-005 No time-window filter on a room's bookings

**Chose** `GET /rooms/{roomId}/bookings` returns all of the room's bookings.
**Considered** optional `from` / `to` query parameters.
**Why** keeps the project small: the filter adds three rules, its own
validation and an encoding trap (`+` in a query string reads as a space).
Listed as a possible future feature in the spec.

## D-006 No maximum booking length

**Chose** any length is allowed. **Considered** a maximum of 8 hours; "start
and end on the same day".
**Why** the task does not ask for it and it adds a rule. A limit would catch
typos (end a month too late), so it is listed as a possible future feature.
"Same day" was rejected because a day depends on the time zone.

## D-007 Cancelling deletes the booking

**Chose** hard delete. **Considered** a `Cancelled` status (soft delete).
**Why** nothing in scope needs the history. A status would have to be
filtered in every query (overlap check, list, get), and forgetting it once
means a cancelled booking still blocks its room.

## D-008 A missing `roomId` is a validation error

**Chose** a missing `roomId` gives 400 with an error on `roomId` (BOOK-01).
**Considered** treating it as an unknown room (404).
**Why** "you did not say which room" and "that room does not exist" are
different mistakes, and the client should see which one it made. Cost: the
request reads `roomId` as `int?`, plus one check.

## D-009 A conflict (409) returns a plain message

**Chose** the 409 is a problem details message such as "Room 1 is already
booked for part of this time." (BOOK-07).
**Considered** listing every conflicting booking; listing only their ids and
times.
**Why** simplest, and the client can find free slots with
`GET /rooms/{roomId}/bookings`. Hiding names would protect nothing, since
without login anyone can list a room's bookings. Listed as a possible future
feature.

## D-010 An unreadable request body gives one 400, not per-field errors

**Chose** a body that is empty, not JSON, or has a field of the wrong JSON
type gives a single 400 problem details, the framework's default (BOOK-15).
**Considered** reading every field leniently and reporting wrong types per
field in `errors`, like the other validation errors.
**Why** per-field reporting needs custom JSON handling for a case a normal
client never hits. Found by the spec-critic review.

## D-011 Code style: Microsoft's conventions, enforced by the build

**Chose** Microsoft's default `.editorconfig` (`dotnet new editorconfig`),
unchanged, plus a short project section that turns the rules we enforce into
warnings; warnings fail the build. Tests named `Method_Scenario_ExpectedResult`,
as in Microsoft's unit testing guidance.
**Considered** a hand-picked list of rules (first draft); house style.
**Why** a recognised standard needs no defending, and anyone can regenerate the
base file. Enforcing it in the build means conventions are checked, not hoped
for. Beyond Microsoft's defaults we only make braces mandatory (Microsoft
prefers them but does not enforce them).

## D-012 Package versions pinned

**Chose** every package added with an explicit version:
`Microsoft.AspNetCore.OpenApi`, `Microsoft.EntityFrameworkCore.Sqlite` and
`Microsoft.AspNetCore.Mvc.Testing` at 10.0.15 (latest .NET 10 patch);
`Swashbuckle.AspNetCore.SwaggerUI` and `Microsoft.Extensions.TimeProvider.Testing`
at 11.0.1 (both ship a net10.0 build).
**Considered** the template's versions and unpinned `dotnet package add`;
suppressing the vulnerability warning; moving to .NET 11.
**Why** the webapi template's OpenApi 10.0.8 depends on a vulnerable
`Microsoft.OpenApi` 2.0.0 (GHSA-v5pm-xwqc-g5wc), which fails restore with
warnings as errors. Unpinned, EF Core Sqlite and Mvc.Testing resolve to
11.0.0, which needs .NET 11. Pinning makes the setup repeatable.
