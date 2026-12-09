using Microsoft.EntityFrameworkCore;

using RoomBooking.Api.Data;

namespace RoomBooking.Api.Bookings;

/// <summary>The booking rules that need the database or the clock.</summary>
public class BookingService(RoomBookingDbContext db, TimeProvider time, BookingWriteLock writeLock)
{
    public async Task<CreateBookingResult> CreateAsync(CreateBookingRequest request, CancellationToken cancellationToken)
    {
        // Read the clock once: the same moment decides BOOK-04 and becomes createdAt (BOOK-12).
        var now = time.GetUtcNow();

        if (!CreateBookingValidator.TryValidate(request, now, out var input, out var errors))
        {
            return new BookingInvalid(errors);
        }

        // Only after the input checks: bad input gives 400 even for an unknown room (BOOK-13).
        if (!await db.Rooms.AnyAsync(room => room.Id == input.RoomId, cancellationToken))
        {
            return new RoomNotFound(input.RoomId);
        }

        // From the overlap check until the booking is stored, one request at a time.
        // Otherwise two overlapping requests could both pass the check (BOOK-11, D-022).
        await writeLock.WaitAsync(cancellationToken);
        try
        {
            // Load the room's bookings and check each one in memory, so the overlap rule
            // lives only in TimeRange.Overlaps and SQLite never compares times (D-020).
            var roomBookings = await db.Bookings
                .Where(booking => booking.RoomId == input.RoomId)
                .ToListAsync(cancellationToken);
            if (roomBookings.Any(booking => new TimeRange(booking.Start, booking.End).Overlaps(input.Time)))
            {
                return new BookingConflict(input.RoomId);
            }

            var booking = new Booking
            {
                Id = Guid.NewGuid(),
                RoomId = input.RoomId,
                Start = input.Time.Start.ToUniversalTime(),
                End = input.Time.End.ToUniversalTime(),
                BookedBy = input.BookedBy,
                CreatedAt = now,
            };
            db.Bookings.Add(booking);
            await db.SaveChangesAsync(cancellationToken);

            return new BookingCreated(BookingResponse.From(booking));
        }
        finally
        {
            writeLock.Release();
        }
    }

    /// <summary>
    /// All of a room's bookings, past and future, earliest first (LIST-01), or null if
    /// there is no such room (LIST-02).
    /// </summary>
    public async Task<List<BookingResponse>?> ListForRoomAsync(int roomId, CancellationToken cancellationToken)
    {
        if (!await db.Rooms.AnyAsync(room => room.Id == roomId, cancellationToken))
        {
            return null;
        }

        var bookings = await db.Bookings
            .Where(booking => booking.RoomId == roomId)
            .ToListAsync(cancellationToken);

        // Sorted in C#: SQLite can't sort DateTimeOffset values (D-023).
        return [.. bookings.OrderBy(booking => booking.Start).Select(BookingResponse.From)];
    }

    /// <summary>
    /// Deletes the booking (CANCEL-01), past or future. Returns false if there was no
    /// booking with this id. No write lock: deleting can't create an overlap.
    /// </summary>
    public async Task<bool> CancelAsync(Guid id, CancellationToken cancellationToken)
    {
        // One DELETE statement; it returns how many rows it removed.
        var deleted = await db.Bookings
            .Where(booking => booking.Id == id)
            .ExecuteDeleteAsync(cancellationToken);
        return deleted > 0;
    }

    /// <summary>The booking with this id, or null if there is none (BOOK-14).</summary>
    public async Task<BookingResponse?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var booking = await db.Bookings.FindAsync([id], cancellationToken);
        return booking is null ? null : BookingResponse.From(booking);
    }
}
