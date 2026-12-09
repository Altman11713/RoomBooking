# 001 – Room booking API

| | |
|---|---|
| Status | Implemented |
| Rule prefixes | `ROOM`, `BOOK`, `LIST`, `CANCEL` |
| Last changed | 2026-12-09 |

## Summary

An HTTP API for booking meeting rooms. You can see which rooms there are,
book one for a period of time, look up a booking, see all the bookings for a
room, and cancel a booking. If a new booking overlaps one that already exists
for the same room, it is refused.

## Scope

**What's included**
- Listing the rooms. The rooms are fixed and created when the app starts.
- Making, looking up and cancelling a booking
- Seeing every booking for a room
- Refusing overlapping bookings, even when two requests arrive at the same
  moment

**Left out for now**

I left these out on purpose to keep the project small. Any of them could
come back later as a spec of its own.

| Feature | Why it's left out |
|---|---|
| Users, login and permissions | They aren't needed to show the booking rules, and they're a big topic of their own. For now, anyone can book or cancel. |
| Adding, editing or removing rooms | The rooms are fixed and created at startup. |
| Changing a booking | Cancel it and book again instead. |
| Filtering a room's bookings by time (`from` / `to`) | Dropped to keep the list simple. See D-005. |
| Recurring bookings | A series, and the exceptions to it, would need rules of their own. |
| Checking room capacity | `capacity` is there for information only. |
| Opening hours | Rooms can be booked at any time of day. |
| A maximum booking length | A booking can be as long as you like. See D-006. |
| Keeping cancelled bookings | Cancelling deletes the booking. See D-007. |
| Showing the clashing bookings in a 409 | The client can list the room's bookings instead. See D-009. |
| A frontend | The API is the product, and Swagger UI is the demo. |
| Running more than one copy of the API | The overlap check only holds up when a single copy is running (see BOOK-11). |

## Domain

**Room** (fixed, created at startup)

| Field | Type | Notes |
|---|---|---|
| `id` | int | |
| `name` | string | no two rooms share a name |
| `capacity` | int | for information only, never checked |

The rooms:

| id | name | capacity |
|---|---|---|
| 1 | Aarhus | 8 |
| 2 | Odense | 4 |
| 3 | Aalborg | 12 |
| 4 | Esbjerg | 2 |

**Booking**

| Field | Type | Notes |
|---|---|---|
| `id` | Guid | set by the server |
| `roomId` | int | |
| `start` | DateTimeOffset | stored in UTC |
| `end` | DateTimeOffset | stored in UTC; the booking runs up to this moment but doesn't include it |
| `bookedBy` | string | the name of whoever booked, as free text |
| `createdAt` | DateTimeOffset | when the booking was made, in UTC, taken from `TimeProvider` |

**How times work**

- A booking covers everything from its start up to, but not including, its
  end. This is called a half-open range, written `[start, end)`. So a
  booking from 09:00 to 10:00 is over just before 10:00, and the next one
  can start at 10:00. Two bookings overlap when
  `a.start < b.end && b.start < a.end`. See D-001.
- Clients must send times as ISO 8601 with an offset:
  `yyyy-MM-ddTHH:mm:ss`, optionally with fractions of a second (up to seven
  digits, which is as precise as .NET goes), then `Z` or `±hh:mm`. For example, `2026-12-10T10:00:00+01:00`. Anything else is
  refused rather than guessed at. That includes a time with no offset, and
  any format that depends on the server's language settings. See D-002.
- Fractions of a second are kept to the precision they were sent with.
  Trailing zeros may be dropped, so `.50` comes back as `.5`.
- Times are compared as moments in time, whatever offset they came with.
  They're stored in UTC and sent back in UTC with a `Z`, for example
  `2026-12-10T09:00:00Z`.

## Rules

### Making a booking: `POST /bookings`

| ID | Rule | If the rule is broken |
|---|---|---|
| BOOK-01 | The request must include `roomId`. | 400, with an error on `roomId` |
| BOOK-02 | `start` must come before `end`. They can't be equal. | 400, with an error on `end` |
| BOOK-03 | The request must include `start` and `end`, and both must be ISO 8601 times with an offset (see *How times work*). | 400, with an error on the field that's wrong |
| BOOK-04 | A booking can't start before the current time. Starting at exactly the current time is fine. | 400, with an error on `start` |
| BOOK-05 | The request must include `bookedBy`. Whitespace is trimmed from both ends (`string.Trim()`), and what's left must be 1 to 100 characters long (`string.Length`). The trimmed name is what gets stored. | 400, with an error on `bookedBy` |
| BOOK-06 | `roomId` must be a room that exists. | 404 |
| BOOK-07 | A booking is refused if it overlaps any existing booking for the same room (see *How times work*). The response is a problem details message, and it doesn't say which bookings it clashed with. | 409 |
| BOOK-08 | Back-to-back bookings are fine: a booking can start exactly when another one ends, or end exactly when another one starts. | – |
| BOOK-09 | Bookings in different rooms never clash. | – |
| BOOK-10 | Times are compared as moments in time, whatever offset they were sent with, so `10:30+01:00` and `09:30Z` are the same time. Times are always sent back in UTC, with a `Z`. | – |
| BOOK-11 | If several overlapping requests for the same room arrive at the same moment, exactly one of them succeeds and the rest get 409. This holds whether they ask for the same slot or for different slots that overlap. Two overlapping bookings are never stored. | 409 |
| BOOK-12 | A successful booking returns 201, a `Location: /bookings/{id}` header, and the new booking in the body. Its `createdAt` is the current time. | – |
| BOOK-13 | The checks run in this order, and the first one that fails decides the response: (0) the body can be read (BOOK-15); (1) the input is valid (BOOK-01 to BOOK-05), with all the field errors returned together; (2) the room exists (BOOK-06); (3) there's no overlap (BOOK-07). Within step 1, BOOK-02 and BOOK-04 are only checked once the times they compare have passed BOOK-03. | – |
| BOOK-15 | If the body is empty, isn't valid JSON, or has a field of the wrong JSON type (for example `"roomId": "one"`), the response is a 400 problem details with no per-field errors. Properties the API doesn't know about are ignored, and that includes `id` and `createdAt`. A body sent with a `Content-Type` other than `application/json` gives 415 problem details instead. | 400, or 415 for the wrong `Content-Type` |

### Looking up a booking: `GET /bookings/{id}`

| ID | Rule | If the rule is broken |
|---|---|---|
| BOOK-14 | Returns the booking. If no booking has that id, or the id isn't a valid Guid, the response is 404. | 404 |

### Seeing a room's bookings: `GET /rooms/{roomId}/bookings`

| ID | Rule | If the rule is broken |
|---|---|---|
| LIST-01 | Returns every booking for the room, past and future, sorted by `start` with the earliest first. A room with no bookings gives an empty list. | – |
| LIST-02 | `roomId` must be a room that exists. A `roomId` that isn't a whole number also gives 404. | 404 |

### Cancelling a booking: `DELETE /bookings/{id}`

| ID | Rule | If the rule is broken |
|---|---|---|
| CANCEL-01 | Deletes the booking and returns 204 with an empty body. Bookings in the past can be cancelled too. | – |
| CANCEL-02 | If no booking has that id, the id isn't a valid Guid, or the booking was already cancelled, the response is 404. | 404 |
| CANCEL-03 | Once a booking is cancelled, it no longer stops anyone booking that time. | – |

### Rooms: `GET /rooms`

| ID | Rule | If the rule is broken |
|---|---|---|
| ROOM-01 | Returns all the rooms, sorted by name from A to Z, using ordinal string comparison. | – |

## API contract

Every body is JSON, with camelCase property names. Errors are sent as
problem details (RFC 9457).

An id in the URL that isn't the right kind (not a Guid for a booking, not a
whole number for a room) doesn't match any endpoint. It still gets a 404
problem details, but with the general title "Not Found" and no `detail`,
rather than the "Booking not found" or "Room not found" shown below. See
D-024.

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

`201`, with the header `Location: /bookings/3f2c9a4e-8d1b-4c3e-9a77-1b2f3c4d5e6f`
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

`400`, with every field error at once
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

`400` when the body can't be read (BOOK-15): problem details with `status`
400 and no `errors` field.

### `GET /bookings/{id}`

`200` with the booking, in the same shape as the `201` above, or `404`:
```json
{ "title": "Booking not found", "status": 404, "detail": "Booking 3f2c9a4e-8d1b-4c3e-9a77-1b2f3c4d5e6f does not exist." }
```

### `GET /rooms/{roomId}/bookings`

`200` with a list of bookings in the same shape (the list may be empty), or
`404` with `"title": "Room not found"`.

### `DELETE /bookings/{id}`

`204` with an empty body, or `404` with `"title": "Booking not found"`.

## Acceptance cases

Unless a case says otherwise, the current time is **2026-12-10T08:00:00Z**
and every time below is on 2026-12-10. The *Given* column lists every
booking that exists before the case starts; "None" means there aren't any.

Two bookings come up again and again:

- **A**: room 1, 09:00–10:00Z, booked by Anna
- **B**: room 1, 10:00–11:00Z, booked by Bob

| # | Given | When | Then | Rules |
|---|---|---|---|---|
| 1 | A | Book room 1 from 10:00 to 11:00Z, also sending an `id` and a `createdAt` | 201, and `Location` points to the new booking. The `id` and `createdAt` that were sent are ignored; `createdAt` is 08:00:00Z. | BOOK-08, BOOK-12, BOOK-15 |
| 2 | A | Book room 1 from 08:00 to 09:00Z | 201 | BOOK-08, BOOK-04 |
| 3 | A | Book room 1 from 09:30 to 10:30Z, overlapping the end of A | 409 | BOOK-07 |
| 4 | A | Book room 1 from 08:30 to 09:30Z, overlapping the start of A | 409 | BOOK-07 |
| 5 | A | Book room 1 from 09:15 to 09:45Z, inside A | 409 | BOOK-07 |
| 6 | A | Book room 1 from 08:30 to 10:30Z, covering all of A | 409 | BOOK-07 |
| 7 | A | Book room 1 from 09:00 to 10:00Z, exactly the same as A | 409 | BOOK-07 |
| 8 | A | Book room 2 from 09:00 to 10:00Z | 201 | BOOK-09 |
| 9 | A | Book room 1 from 10:30+01:00 to 11:00+01:00, which is 09:30–10:00Z | 409 | BOOK-10 |
| 10 | None | Book room 1 from 10:00+01:00 to 11:00+01:00 | 201. The response has `start` `2026-12-10T09:00:00Z` and `end` `2026-12-10T10:00:00Z`. | BOOK-10 |
| 11 | None | Book room 1 from `2026-12-10T10:00:00.5Z` to 11:00Z | 201. The response has `start` `2026-12-10T10:00:00.5Z`. | BOOK-10 |
| 12 | None | Book without a `roomId` | 400, with an error on `roomId` | BOOK-01 |
| 13 | None | Book room 1 from 10:00 to 10:00Z, so start and end are the same | 400, with an error on `end` | BOOK-02 |
| 14 | None | Book room 1 from 11:00 to 10:00Z, so end is before start | 400, with an error on `end` | BOOK-02 |
| 15 | None | Book with `start` `2026-12-10T11:00:00`, which has no offset | 400, with an error on `start` | BOOK-03 |
| 16 | None | Book with `start` `tomorrow` | 400, with an error on `start` | BOOK-03 |
| 17 | None | Book with `start` `12/10/2026 11:00 +01:00`, which isn't ISO 8601 | 400, with an error on `start` | BOOK-03 |
| 18 | None | Book without an `end` | 400, with an error on `end` | BOOK-03 |
| 19 | None | Book room 1 from 07:59 to 08:30Z, starting a minute ago | 400, with an error on `start` | BOOK-04 |
| 20 | None | Book room 1 from 08:00 to 08:30Z, starting right now | 201 | BOOK-04 |
| 21 | None | Book with `bookedBy` missing, `""`, `"   "` or `"\t\n"` | 400, with an error on `bookedBy` | BOOK-05 |
| 22 | None | Book with a `bookedBy` 101 characters long | 400, with an error on `bookedBy` | BOOK-05 |
| 23 | None | Book with a `bookedBy` exactly 100 characters long | 201 | BOOK-05 |
| 24 | None | Book with `bookedBy` set to `"  Florin "` | 201. It's stored and returned as `"Florin"`. | BOOK-05 |
| 25 | None | Book room 99 | 404 | BOOK-06 |
| 26 | None | Book room 99, with `end` before `start` and an empty `bookedBy` | 400 with errors on `end` and `bookedBy`, not 404 | BOOK-13 |
| 27 | A | Book room 1 from 09:30 to 10:30Z, with an empty `bookedBy` | 400, not 409 | BOOK-13 |
| 28 | None | Book room 1 with `start` `tomorrow`, `end` 10:00Z and an empty `bookedBy` | 400 with errors on `start` and `bookedBy` only. BOOK-02 and BOOK-04 add no errors. | BOOK-13 |
| 29 | None | Send a body of `not json`, an empty body, and a body with `"roomId": "one"` | 400 for each, with no `errors` field | BOOK-15 |
| 30 | None | Send 20 requests for room 1, 12:00 to 13:00Z, all released at once by one start signal | Exactly one 201 and nineteen 409s. One booking is stored. | BOOK-11 |
| 31 | None | Send two requests for room 1, one for 12:00–13:00Z and one for 12:30–13:30Z, released at once | One 201 and one 409. One booking is stored. | BOOK-11 |
| 32 | A | `GET /bookings/{A.id}` | 200 with booking A | BOOK-14 |
| 33 | None | `GET /bookings/{random Guid}` | 404 | BOOK-14 |
| 34 | None | `GET /bookings/abc` | 404 | BOOK-14 |
| 35 | B was created first, then A | List room 1 | [A, B]: sorted by `start`, not by when they were created | LIST-01 |
| 36 | A, and the clock has moved on to 12:00Z | List room 1 | [A]. Past bookings are still listed. | LIST-01 |
| 37 | A | List room 2 | [] | LIST-01 |
| 38 | None | List room 99 | 404 | LIST-02 |
| 39 | None | List room `abc` | 404 | LIST-02 |
| 40 | A | `DELETE /bookings/{A.id}` | 204. A `GET` for A then gives 404. | CANCEL-01 |
| 41 | A, and the clock has moved on to 12:00Z | `DELETE /bookings/{A.id}` | 204. Past bookings can be cancelled. | CANCEL-01 |
| 42 | A | `DELETE` A twice | The second call gives 404 | CANCEL-02 |
| 43 | None | `DELETE /bookings/{random Guid}` | 404 | CANCEL-02 |
| 44 | None | `DELETE /bookings/abc` | 404 | CANCEL-02 |
| 45 | A, since cancelled | Book room 1 from 09:00 to 10:00Z | 201 | CANCEL-03 |
| 46 | None | `GET /rooms` | Aalborg, Aarhus, Esbjerg, Odense, in that order | ROOM-01 |
| 47 | None | Book with `start` `2026-12-10T10:00:00.12345678Z`, which has eight digits after the point | 400, with an error on `start` | BOOK-03 |
| 48 | None | Send a valid booking as `text/plain` instead of `application/json` | 415 | BOOK-15 |

## Decisions

The choices behind this spec are in `docs/DECISIONS.md`.

## Open questions

None.
