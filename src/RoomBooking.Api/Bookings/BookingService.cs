using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

using RoomBooking.Api.Data;

namespace RoomBooking.Api.Bookings;

/// <summary>The booking rules. Each method returns the HTTP response for its endpoint.</summary>
public class BookingService(RoomBookingDbContext db, TimeProvider time)
{
    // Only one request at a time may check for overlaps and store a booking. Otherwise two
    // overlapping requests could both pass the check (BOOK-11, D-022). SemaphoreSlim is a
    // lock that works with await.
    private static readonly SemaphoreSlim BookingLock = new(1, 1);

    public async Task<Results<Created<BookingResponse>, ValidationProblem, ProblemHttpResult>> CreateAsync(
        CreateBookingRequest request, CancellationToken cancellationToken)
    {
        // Read the clock once: the same moment decides BOOK-04 and becomes createdAt (BOOK-12).
        var now = time.GetUtcNow();

        var (booking, errors) = BookingValidator.TryCreateBooking(request, now);
        if (booking is null)
        {
            return TypedResults.ValidationProblem(errors);
        }

        // Only after the input checks: bad input gives 400 even for an unknown room (BOOK-13).
        if (!await RoomExistsAsync(booking.RoomId, cancellationToken))
        {
            return RoomNotFound(booking.RoomId);
        }

        await BookingLock.WaitAsync(cancellationToken);
        try
        {
            // Checked in C#, not SQL: SQLite can't compare these times (D-020).
            var roomBookings = await db.Bookings.Where(b => b.RoomId == booking.RoomId).ToListAsync(cancellationToken);
            if (roomBookings.Any(b => b.Time.Overlaps(booking.Time)))
            {
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Booking conflict",
                    detail: $"Room {booking.RoomId} is already booked for part of this time.");
            }

            db.Bookings.Add(booking);
            await db.SaveChangesAsync(cancellationToken);
            return TypedResults.Created($"/bookings/{booking.Id}", BookingResponse.From(booking));
        }
        finally
        {
            BookingLock.Release();
        }
    }

    public async Task<Results<Ok<BookingResponse>, ProblemHttpResult>> GetAsync(
        Guid id, CancellationToken cancellationToken)
    {
        var booking = await db.Bookings.FindAsync([id], cancellationToken);
        return booking is null ? BookingNotFound(id) : TypedResults.Ok(BookingResponse.From(booking));
    }

    /// <summary>All of a room's bookings, past and future, earliest first (LIST-01).</summary>
    public async Task<Results<Ok<List<BookingResponse>>, ProblemHttpResult>> ListForRoomAsync(
        int roomId, CancellationToken cancellationToken)
    {
        if (!await RoomExistsAsync(roomId, cancellationToken))
        {
            return RoomNotFound(roomId);
        }

        var bookings = await db.Bookings.Where(b => b.RoomId == roomId).ToListAsync(cancellationToken);

        // Sorted in C#: SQLite can't sort these times (D-023).
        return TypedResults.Ok(bookings.OrderBy(b => b.Start).Select(BookingResponse.From).ToList());
    }

    /// <summary>Deletes the booking, past or future (CANCEL-01). Deleting can't create an overlap, so no lock.</summary>
    public async Task<Results<NoContent, ProblemHttpResult>> CancelAsync(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await db.Bookings.Where(b => b.Id == id).ExecuteDeleteAsync(cancellationToken);
        return deleted > 0 ? TypedResults.NoContent() : BookingNotFound(id);
    }

    private Task<bool> RoomExistsAsync(int roomId, CancellationToken cancellationToken) =>
        db.Rooms.AnyAsync(room => room.Id == roomId, cancellationToken);

    private static ProblemHttpResult BookingNotFound(Guid id) => TypedResults.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Booking not found",
        detail: $"Booking {id} does not exist.");

    private static ProblemHttpResult RoomNotFound(int roomId) => TypedResults.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Room not found",
        detail: $"Room {roomId} does not exist.");
}
