# 001 – Room booking API

| | |
|---|---|
| Status | Approved |
| Rule prefixes | `ROOM`, `BOOK`, `LIST`, `CANCEL` |
| Last changed | 2026-12-08 |

## Summary

An HTTP API for booking meeting rooms by time. People list rooms, book a
room for a time slot, look up a booking, see a room's bookings and cancel a
booking. A booking that overlaps another booking for the same room is
refused.

## Scope

**In scope**
- Listing rooms (rooms are fixed seed data)
- Creating, reading and cancelling a booking
- Listing all bookings of a room
- Refusing overlapping bookings, including two requests arriving at once

**Out of scope, possible future features**

Left out on purpose to keep the project small. Each could be proposed later
as its own spec.

| Feature | Why it is out for now |
|---|---|
| Users, login and permissions | Not needed to show the booking rules; a large topic of its own. Anyone can book or cancel. |
| Creating, editing or deleting rooms | Rooms are seed data, created at startup. |
| Changing a booking | Cancel and book again. |
| Filtering a room's bookings by time window (`from` / `to`) | Removed to keep listing simple; see D-005. |
| Recurring bookings | Needs its own rules for series and exceptions. |
| Room capacity checks | `capacity` is informational only. |
| Opening hours | Any time of day can be booked. |
| Maximum booking length | Any length is allowed; see D-006. |
| History of cancelled bookings | Cancelling deletes the booking; see D-007. |
| Listing the conflicting bookings in a 409 | The client can list the room's bookings instead; see D-009. |
| A frontend | The API is the product; Swagger UI is the demo. |
| Running more than one instance of the API | The overlap check relies on a single instance (BOOK rules, concurrency). |

## Domain

**Room** (seed data, created at startup)

| Field | Type | Notes |
|---|---|---|
| `id` | int | |
| `name` | string | unique |
| `capacity` | int | informational only, not checked |

Seed rooms:

| id | name | capacity |
|---|---|---|
| 1 | Aarhus | 8 |
| 2 | Odense | 4 |
| 3 | Aalborg | 12 |
| 4 | Esbjerg | 2 |

**Booking**

| Field | Type | Notes |
|---|---|---|
| `id` | Guid | assigned by the server |
| `roomId` | int | |
| `start` | DateTimeOffset | stored in UTC |
| `end` | DateTimeOffset | stored in UTC, exclusive |
| `bookedBy` | string | free-text name |
| `createdAt` | DateTimeOffset | UTC, from `TimeProvider` |

**Time model**

- Time slots are **half-open: `[start, end)`**. A booking from 09:00 to 10:00
  covers 09:00 up to, but not including, 10:00. Two slots overlap when
  `a.start < b.end && b.start < a.end`. See D-001.
- Times sent by clients **must be ISO 8601 with an offset**:
  `yyyy-MM-ddTHH:mm:ss`, optional fractional seconds, then `Z` or `±hh:mm`,
  for example `2026-12-10T10:00:00+01:00`. Anything else, including a time
  without an offset or a format that depends on the server's language
  settings, is refused, not guessed. See D-002.
- Fractional seconds are kept as sent.
- Times are compared as instants, stored in UTC and returned in UTC with `Z`,
  for example `2026-12-10T09:00:00Z`.

## Rules

### Creating a booking: `POST /bookings`

| ID | Rule | On violation |
|---|---|---|
| BOOK-01 | `roomId` is required. | 400, error on `roomId` |
| BOOK-02 | `start` must be strictly before `end`. | 400, error on `end` |
| BOOK-03 | `start` and `end` are required and must be ISO 8601 times with an offset (see *Time model*). | 400, error on the field |
| BOOK-04 | `start` must not be before the current time. `start` equal to the current time is allowed. | 400, error on `start` |
| BOOK-05 | `bookedBy` is required. It is trimmed of all whitespace at both ends (`string.Trim()`), the trimmed value must be 1–100 characters long (`string.Length`), and the trimmed value is stored. | 400, error on `bookedBy` |
| BOOK-06 | `roomId` must refer to an existing room. | 404 |
| BOOK-07 | A booking is refused if it overlaps any existing booking for the same room (see *Time model*). The response is a problem details message; it does not list the conflicting bookings. | 409 |
| BOOK-08 | Back-to-back bookings are allowed: a booking may start exactly when another ends, or end exactly when another starts. | – |
| BOOK-09 | Bookings in different rooms never conflict. | – |
| BOOK-10 | Times are compared as instants, whatever offset they were sent with: `10:30+01:00` and `09:30Z` are the same time. Times are returned in UTC (`Z`). | – |
| BOOK-11 | When several overlapping requests for the same room arrive at the same time, for the same slot or for different slots that overlap, exactly one succeeds and the others get 409. Overlapping bookings are never stored. | 409 |
| BOOK-12 | A created booking returns 201, a `Location: /bookings/{id}` header and the booking in the body. `createdAt` is the current time. | – |
| BOOK-13 | Checks run in this order, and the first failing step decides the response: (0) the body can be read, BOOK-15; (1) input, BOOK-01 to BOOK-05, with all field errors returned together; (2) room exists, BOOK-06; (3) overlap, BOOK-07. Within step 1, BOOK-02 and BOOK-04 are checked only when the times they compare passed BOOK-03. | – |
| BOOK-15 | A body that is empty, is not valid JSON, or has a field of the wrong JSON type (for example `"roomId": "one"`) gives 400 problem details. Errors are not reported per field. Unknown properties, including `id` and `createdAt`, are ignored. | 400 |

### Reading a booking: `GET /bookings/{id}`

| ID | Rule | On violation |
|---|---|---|
| BOOK-14 | Returns the booking. An unknown id, or one that is not a valid Guid, gives 404. | 404 |

### Listing a room's bookings: `GET /rooms/{roomId}/bookings`

| ID | Rule | On violation |
|---|---|---|
| LIST-01 | Returns all of the room's bookings, past and future, ordered by `start` ascending. A room with no bookings gives an empty list. | – |
| LIST-02 | `roomId` must refer to an existing room. A `roomId` that is not an integer also gives 404. | 404 |

### Cancelling a booking: `DELETE /bookings/{id}`

| ID | Rule | On violation |
|---|---|---|
| CANCEL-01 | Deletes the booking and returns 204 with no body. Past bookings can be cancelled too. | – |
| CANCEL-02 | An unknown id, one that is not a valid Guid, or one already cancelled gives 404. | 404 |
| CANCEL-03 | A cancelled booking no longer blocks its time slot. | – |

### Rooms: `GET /rooms`

| ID | Rule | On violation |
|---|---|---|
| ROOM-01 | Returns all rooms, ordered by name (ordinal, ascending). | – |

## API contract

All bodies are JSON with camelCase property names. Errors are problem details
(RFC 9457).

### `GET /rooms`

`200`
```json
[
  { "id": 3, "name": "Aalborg", "capacity": 12 },
  { "id": 1, "name": "Aarhus", "capacity": 8 },
  { "id": 4, "name": "Esbjerg", "capacity": 2 },
  { "id": 2, "name": "Odense", "capacity": 4 }
]
```

### `POST /bookings`

Request
```json
{
  "roomId": 1,
  "start": "2026-12-10T10:00:00+01:00",
  "end": "2026-12-10T11:00:00+01:00",
  "bookedBy": "Florin"
}
```

`201`, header `Location: /bookings/3f2c9a4e-8d1b-4c3e-9a77-1b2f3c4d5e6f`
```json
{
  "id": "3f2c9a4e-8d1b-4c3e-9a77-1b2f3c4d5e6f",
  "roomId": 1,
  "start": "2026-12-10T09:00:00Z",
  "end": "2026-12-10T10:00:00Z",
  "bookedBy": "Florin",
  "createdAt": "2026-12-10T08:00:00Z"
}
```

`400`, all field errors together
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "roomId": ["RoomId is required."],
    "end": ["End must be after start."],
    "bookedBy": ["BookedBy is required."]
  }
}
```

`404`
```json
{ "title": "Room not found", "status": 404, "detail": "Room 99 does not exist." }
```

`409`
```json
{ "title": "Booking conflict", "status": 409, "detail": "Room 1 is already booked for part of this time." }
```

`400` for an unreadable body (BOOK-15): problem details with `status` 400,
without an `errors` field.

### `GET /bookings/{id}`

`200` with a booking as in the `201` above, or `404`:
```json
{ "title": "Booking not found", "status": 404, "detail": "Booking 3f2c9a4e-8d1b-4c3e-9a77-1b2f3c4d5e6f does not exist." }
```

### `GET /rooms/{roomId}/bookings`

`200` with an array of bookings as above (possibly empty), or `404` with
`"title": "Room not found"`.

### `DELETE /bookings/{id}`

`204` with no body, or `404` with `"title": "Booking not found"`.

## Acceptance cases

Unless stated otherwise, the current time is **2026-12-10T08:00:00Z**. All
times are on 2026-12-10. The *Given* column lists every booking that exists
before the step; "no bookings" means none.

- **A**: room 1, 09:00–10:00Z, booked by Anna
- **B**: room 1, 10:00–11:00Z, booked by Bob

| # | Given | When | Then | Rules |
|---|---|---|---|---|
| 1 | A | book room 1, 10:00–11:00Z; the request also sends an `id` and a `createdAt` | 201, `Location` points to the new booking; the sent `id` and `createdAt` are ignored, `createdAt` is 08:00:00Z | BOOK-08, BOOK-12, BOOK-15 |
| 2 | A | book room 1, 08:00–09:00Z | 201 | BOOK-08, BOOK-04 |
| 3 | A | book room 1, 09:30–10:30Z (overlaps the end of A) | 409 | BOOK-07 |
| 4 | A | book room 1, 08:30–09:30Z (overlaps the start of A) | 409 | BOOK-07 |
| 5 | A | book room 1, 09:15–09:45Z (inside A) | 409 | BOOK-07 |
| 6 | A | book room 1, 08:30–10:30Z (covers A) | 409 | BOOK-07 |
| 7 | A | book room 1, 09:00–10:00Z (same as A) | 409 | BOOK-07 |
| 8 | A | book room 2, 09:00–10:00Z | 201 | BOOK-09 |
| 9 | A | book room 1, 10:30+01:00 to 11:00+01:00 (= 09:30–10:00Z) | 409 | BOOK-10 |
| 10 | no bookings | book room 1, 10:00+01:00 to 11:00+01:00 | 201, response `start` is `2026-12-10T09:00:00Z` and `end` is `2026-12-10T10:00:00Z` | BOOK-10 |
| 11 | no bookings | book room 1, `2026-12-10T10:00:00.5Z` to 11:00Z | 201, response `start` is `2026-12-10T10:00:00.5Z` | BOOK-10 |
| 12 | no bookings | book without `roomId` | 400, error on `roomId` | BOOK-01 |
| 13 | no bookings | book room 1, 10:00–10:00Z (start = end) | 400, error on `end` | BOOK-02 |
| 14 | no bookings | book room 1, 11:00–10:00Z (end before start) | 400, error on `end` | BOOK-02 |
| 15 | no bookings | book with start `2026-12-10T11:00:00` (no offset) | 400, error on `start` | BOOK-03 |
| 16 | no bookings | book with start `tomorrow` | 400, error on `start` | BOOK-03 |
| 17 | no bookings | book with start `12/10/2026 11:00 +01:00` (not ISO 8601) | 400, error on `start` | BOOK-03 |
| 18 | no bookings | book without `end` | 400, error on `end` | BOOK-03 |
| 19 | no bookings | book room 1, 07:59–08:30Z (start before now) | 400, error on `start` | BOOK-04 |
| 20 | no bookings | book room 1, 08:00–08:30Z (start = now) | 201 | BOOK-04 |
| 21 | no bookings | `bookedBy` missing, `""`, `"   "` or `"\t\n"` | 400, error on `bookedBy` | BOOK-05 |
| 22 | no bookings | `bookedBy` of 101 characters | 400, error on `bookedBy` | BOOK-05 |
| 23 | no bookings | `bookedBy` of exactly 100 characters | 201 | BOOK-05 |
| 24 | no bookings | `bookedBy` = `"  Florin "` | 201, stored and returned as `"Florin"` | BOOK-05 |
| 25 | no bookings | book room 99 | 404 | BOOK-06 |
| 26 | no bookings | book room 99, end before start, empty `bookedBy` | 400 with errors on `end` and `bookedBy`, not 404 | BOOK-13 |
| 27 | A | book room 1, 09:30–10:30Z, empty `bookedBy` | 400, not 409 | BOOK-13 |
| 28 | no bookings | book room 1, start `tomorrow`, end 10:00Z, empty `bookedBy` | 400 with errors on `start` and `bookedBy` only (no error from BOOK-02 or BOOK-04) | BOOK-13 |
| 29 | no bookings | body `not json`; body empty; body with `"roomId": "one"` | 400 each, no `errors` field | BOOK-15 |
| 30 | no bookings | 20 requests for room 1, 12:00–13:00Z, released together by one start signal | exactly one 201, nineteen 409, one booking stored | BOOK-11 |
| 31 | no bookings | two requests for room 1, 12:00–13:00Z and 12:30–13:30Z, released together | one 201, one 409, one booking stored | BOOK-11 |
| 32 | A | `GET /bookings/{A.id}` | 200, booking A | BOOK-14 |
| 33 | no bookings | `GET /bookings/{random Guid}` | 404 | BOOK-14 |
| 34 | no bookings | `GET /bookings/abc` | 404 | BOOK-14 |
| 35 | B created first, then A | list room 1 | [A, B] (by `start`, not by creation) | LIST-01 |
| 36 | A, current time moved to 12:00Z | list room 1 | [A] (past bookings are listed) | LIST-01 |
| 37 | A | list room 2 | [] | LIST-01 |
| 38 | no bookings | list room 99 | 404 | LIST-02 |
| 39 | no bookings | list room `abc` | 404 | LIST-02 |
| 40 | A | `DELETE /bookings/{A.id}` | 204; `GET` A then gives 404 | CANCEL-01 |
| 41 | A, current time moved to 12:00Z | `DELETE /bookings/{A.id}` | 204 (past bookings can be cancelled) | CANCEL-01 |
| 42 | A | `DELETE` A twice | second call gives 404 | CANCEL-02 |
| 43 | no bookings | `DELETE /bookings/{random Guid}` | 404 | CANCEL-02 |
| 44 | no bookings | `DELETE /bookings/abc` | 404 | CANCEL-02 |
| 45 | A cancelled | book room 1, 09:00–10:00Z | 201 | CANCEL-03 |
| 46 | no bookings | `GET /rooms` | Aalborg, Aarhus, Esbjerg, Odense | ROOM-01 |

## Decisions

See `docs/DECISIONS.md`.

## Open questions

None.
