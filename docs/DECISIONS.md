# Decisions

Short log of choices between real alternatives. Newest last. Each entry:
what we chose, what else we considered, and why.

## D-001 Half-open time slots

**Chose** `[start, end)`. **Considered** closed `[start, end]`.
**Why** back-to-back meetings (09–10, 10–11) must not conflict, and half-open
intervals make that fall out of one simple comparison.

## D-002 Offsets required, UTC stored

**Chose** refuse times without an offset; store and return UTC.
**Considered** reading offset-less times as server-local time.
**Why** the meaning of a booking must not depend on where the server runs.
Storing UTC makes comparison and ordering plain.

## D-003 Cancel deletes

**Chose** hard delete. **Considered** a `Cancelled` status.
**Why** nothing in scope needs the history; a status would add a filter to
every query and a new class of bugs (forgetting the filter).

## D-004 Enforcing "no overlap" under concurrent requests (BOOK-11)

**Chose** one `SemaphoreSlim(1, 1)` in the booking service, held around
"check for overlap + insert".
**Considered**
- A serializable database transaction. Correct across instances, but SQLite
  locking behaviour with EF Core needs care and makes the code less obvious.
- A database constraint. SQLite has no exclusion constraint for ranges
  (PostgreSQL does: `EXCLUDE USING gist`).
**Why** the API runs as one instance (out of scope: scaling out), so an
in-process lock is enough, easy to read and easy to test. **Limit:** with more
than one instance this stops working; the move then is PostgreSQL with an
exclusion constraint, and the lock goes away.

## D-005 SQLite

**Chose** SQLite through EF Core. **Considered** EF in-memory provider, SQL Server.
**Why** a real relational database with no install. The EF in-memory provider
does not behave like a real database (no transactions), so tests could pass
for the wrong reason.

## D-006 Swagger UI on the built-in OpenAPI document

**Chose** `Microsoft.AspNetCore.OpenApi` for the document and
`Swashbuckle.AspNetCore.SwaggerUI` only for the page.
**Considered** full Swashbuckle; Scalar.
**Why** the built-in package is what the .NET template uses now; Swagger UI is
the page most people know.

## D-007 Room ids are ints, booking ids are Guids

**Why** rooms are fixed seed data and readable ids help when trying the API
(`/rooms/1/bookings`). Bookings are created by clients, so ids should not be
guessable or depend on insert order.

## D-008 Package versions pinned to the .NET 10 line

**Chose** `Microsoft.AspNetCore.OpenApi`, `Microsoft.EntityFrameworkCore.Sqlite`
and `Microsoft.AspNetCore.Mvc.Testing` at 10.0.15, the latest .NET 10 patch.
`Swashbuckle.AspNetCore.SwaggerUI` and `Microsoft.Extensions.TimeProvider.Testing`
are left at 11.0.1, because both ship a net10.0 build.
**Considered** suppressing NU1903, which hides a real vulnerability; adding a
direct reference to a patched `Microsoft.OpenApi`, which adds a package;
moving to .NET 11, which is not the agreed stack.
**Why** the template's OpenApi 10.0.8 depends on `Microsoft.OpenApi` 2.0.0
(GHSA-v5pm-xwqc-g5wc, fixed in 2.7.5), and with warnings as errors the restore
fails. OpenApi 10.0.15 requires `Microsoft.OpenApi` 2.13.0 or later. Without a
version, `dotnet add package` picks EF Core and Mvc.Testing 11.0.0, which only
support net11.0.
