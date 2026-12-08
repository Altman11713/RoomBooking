# 001 – Room booking API

| | |
|---|---|
| Status | Draft |
| Rule prefixes | `ROOM`, `BOOK`, `LIST`, `CANCEL` |
| Last changed | 2026-12-08 |

## Summary

An HTTP API for booking meeting rooms by time. People list rooms, book a room
for a time slot, see a room's bookings and cancel a booking. The API refuses a
booking that overlaps another booking for the same room.

## Scope

**In scope**
- Listing rooms (rooms are fixed seed data)
- Creating, reading, listing and cancelling bookings
- Refusing overlapping bookings, including two requests arriving at once

**Out of scope**
- Users, login and permissions: anyone can book or cancel. Not needed to show
  the booking rules, and a large topic of its own.
- Creating, editing or deleting rooms: rooms are seeded at startup.
- Changing a booking: cancel and book again.
- Recurring bookings, room capacity checks, working hours, a frontend.
- Running more than one instance of the API (see BOOK-11 and D-004).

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
| `bookedBy` | string | free text name, 1–100 characters |
| `createdAt` | DateTimeOffset | UTC, from `TimeProvider` |

**Time slots are half-open: `[start, end)`.** A booking from 09:00 to 10:00
covers 09:00 up to, but not including, 10:00. Two slots overlap when
`a.start < b.end && b.start < a.end`.

## Rules

### Rooms

| ID | Rule | On violation |
|---|---|---|
| ROOM-01 | `GET /rooms` returns all rooms, ordered by name (ordinal, ascending). | – |

### Creating and reading bookings

| ID | Rule | On violation |
|---|---|---|
| BOOK-01 | `start` must be strictly before `end`. | 400, error on `end` |
| BOOK-02 | `start` and `end` must include a UTC offset (`Z` or `±hh:mm`). A time without an offset is refused, not guessed. | 400, error on the field |
| BOOK-03 | `start` must not be before the current time (`TimeProvider`). `start` equal to now is allowed. | 400, error on `start` |
| BOOK-04 | A booking lasts at most 8 hours (`end - start <= 8h`). | 400, error on `end` |
| BOOK-05 | `bookedBy` is required. It is trimmed, and the trimmed value must be 1–100 characters. The trimmed value is stored. | 400, error on `bookedBy` |
| BOOK-06 | `roomId` must refer to an existing room. | 404 |
| BOOK-07 | A booking is refused if it overlaps any existing booking for the same room (half-open rule above). The response lists every conflicting booking, ordered by `start`. | 409 |
| BOOK-08 | Back-to-back bookings are allowed: a booking may start exactly when another ends, or end exactly when another starts. | – |
| BOOK-09 | Bookings in different rooms never conflict. | – |
| BOOK-10 | Times are compared as instants, whatever offset they were sent with. `10:30+01:00` and `09:30Z` are the same time. Times are returned in UTC (`Z`). | – |
| BOOK-11 | When two or more overlapping requests for the same room arrive at the same time, exactly one succeeds; the others get 409. Overlapping bookings are never stored. | 409 |
| BOOK-12 | A created booking returns 201 with a `Location: /bookings/{id}` header and the booking in the body. `createdAt` is the current time. | – |
| BOOK-13 | Checks run in this order, and the first failing step decides the response: (1) input validation, BOOK-01 to BOOK-05, all field errors returned together; (2) room exists, BOOK-06; (3) overlap, BOOK-07. | – |
| BOOK-14 | `GET /bookings/{id}` returns the booking. | 404 if unknown |

### Listing a room's bookings

| ID | Rule | On violation |
|---|---|---|
| LIST-01 | `GET /rooms/{roomId}/bookings` returns the room's bookings, ordered by `start` ascending. | – |
| LIST-02 | Optional `from` and `to` query parameters limit the result to bookings that overlap the window `[from, to)`. With only `from`, bookings that end after `from`. With only `to`, bookings that start before `to`. | – |
| LIST-03 | When both are given, `from` must be strictly before `to`. | 400 |
| LIST-04 | `from` and `to` follow BOOK-02: an offset is required. | 400 |
| LIST-05 | `roomId` must refer to an existing room. | 404 |

### Cancelling

| ID | Rule | On violation |
|---|---|---|
| CANCEL-01 | `DELETE /bookings/{id}` removes the booking and returns 204. | – |
| CANCEL-02 | Cancelling an unknown or already cancelled booking returns 404. | 404 |
| CANCEL-03 | A cancelled booking no longer blocks its time slot. | – |

## API contract

All bodies are JSON. Property names are camelCase. Errors use problem details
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

`201`, `Location: /bookings/3f2c…`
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

`400` (validation, all errors together)
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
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
{
  "title": "Booking conflict",
  "status": 409,
  "detail": "Room 1 is already booked for part of this time.",
  "conflicts": [
    {
      "id": "…",
      "roomId": 1,
      "start": "2026-12-10T09:00:00Z",
      "end": "2026-12-10T10:00:00Z",
      "bookedBy": "Anna",
      "createdAt": "2026-12-09T14:12:00Z"
    }
  ]
}
```

### `GET /bookings/{id}`

`200` with a booking as above, or `404`.

### `GET /rooms/{roomId}/bookings?from=&to=`

`200` with an array of bookings, `400` for a bad window, `404` for an unknown
room. Note: `+` in a query string means a space, so clients must send
`+01:00` as `%2B01:00`, or use `Z`.

### `DELETE /bookings/{id}`

`204` with no body, or `404`.

## Acceptance cases

Unless stated otherwise: the current time is **2026-12-10T08:00:00Z**, and room 1
has booking **A**, 09:00–10:00Z, booked by Anna.

| # | Given | When | Then | Rules |
|---|---|---|---|---|
| 1 | A | book room 1, 10:00–11:00Z | 201 | BOOK-08, BOOK-12 |
| 2 | A | book room 1, 08:00–09:00Z | 201 | BOOK-08, BOOK-03 |
| 3 | A | book room 1, 09:30–10:30Z | 409, conflicts = [A] | BOOK-07 |
| 4 | A | book room 1, 08:30–09:30Z | 409, conflicts = [A] | BOOK-07 |
| 5 | A | book room 1, 09:15–09:45Z (inside A) | 409 | BOOK-07 |
| 6 | A | book room 1, 08:30–10:30Z (covers A) | 409 | BOOK-07 |
| 7 | A | book room 1, 09:00–10:00Z (same as A) | 409 | BOOK-07 |
| 8 | A | book room 2, 09:00–10:00Z | 201 | BOOK-09 |
| 9 | A | book room 1, 10:30+01:00 – 11:00+01:00 | 409 (that is 09:30–10:00Z) | BOOK-10 |
| 10 | – | book room 1, start `10:00+01:00` | 201, response `start` is `09:00:00Z` | BOOK-10 |
| 11 | A, and B 10:00–11:00Z | book room 1, 09:30–10:30Z | 409, conflicts = [A, B] in that order | BOOK-07 |
| 12 | – | book with start = end | 400, error on `end` | BOOK-01 |
| 13 | – | book with end before start | 400, error on `end` | BOOK-01 |
| 14 | – | book with start `2026-12-10T11:00:00` (no offset) | 400, error on `start` | BOOK-02 |
| 15 | – | book with start 07:59Z | 400, error on `start` | BOOK-03 |
| 16 | – | book 08:00–08:30Z (start = now) | 201 | BOOK-03 |
| 17 | – | book 10:00–18:00Z (exactly 8h) | 201 | BOOK-04 |
| 18 | – | book 10:00–18:01Z | 400, error on `end` | BOOK-04 |
| 19 | – | `bookedBy` missing, `""` or `"   "` | 400, error on `bookedBy` | BOOK-05 |
| 20 | – | `bookedBy` of 101 characters | 400 | BOOK-05 |
| 21 | – | `bookedBy` = `"  Florin "` | 201, stored and returned as `"Florin"` | BOOK-05 |
| 22 | – | book room 99 | 404 | BOOK-06 |
| 23 | – | book room 99 with end before start and empty `bookedBy` | 400 with errors on `end` and `bookedBy` (validation first) | BOOK-13 |
| 24 | A | book room 99, 09:00–10:00Z | 404, not 409 | BOOK-13 |
| 25 | – | 20 requests for room 1, 12:00–13:00Z, sent in parallel | exactly one 201, nineteen 409, one booking stored | BOOK-11 |
| 26 | A | GET /bookings/{A.id} | 200, booking A | BOOK-14 |
| 27 | – | GET /bookings/{random guid} | 404 | BOOK-14 |
| 28 | A, B | list room 1 | [A, B] | LIST-01 |
| 29 | A, B | list room 1, from=09:30Z, to=10:00Z | [A] | LIST-02 |
| 30 | A, B | list room 1, from=10:00Z | [B] | LIST-02 |
| 31 | A, B | list room 1, to=09:00Z | [] | LIST-02 |
| 32 | – | list room 1, from=10:00Z, to=09:00Z | 400 | LIST-03 |
| 33 | – | list room 1, from=`2026-12-10T09:00:00` (no offset) | 400 | LIST-04 |
| 34 | – | list room 99 | 404 | LIST-05 |
| 35 | A | DELETE /bookings/{A.id} | 204; GET A then gives 404 | CANCEL-01 |
| 36 | A | DELETE A twice | second call 404 | CANCEL-02 |
| 37 | A cancelled | book room 1, 09:00–10:00Z | 201 | CANCEL-03 |
| 38 | – | GET /rooms | Aalborg, Aarhus, Esbjerg, Odense | ROOM-01 |

## Decisions

- Half-open time slots, so back-to-back meetings work as people expect.
- A time without an offset is refused rather than read as server-local time.
  Guessing would make the result depend on where the server runs.
- Cancelling deletes the booking (no "cancelled" status). Nothing in scope needs
  the history.
- How BOOK-11 is enforced is an implementation choice: see D-004 in
  `docs/DECISIONS.md`.

## Open questions

None.
