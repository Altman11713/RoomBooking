namespace RoomBooking.Api.Bookings;

/// <summary>
/// Lets only one request at a time check for overlaps and store a booking, so two
/// overlapping requests can't both pass the check (BOOK-11). Registered as a singleton,
/// so every request shares it. Works within one running copy of the API only: see the
/// spec's scope and D-022.
/// </summary>
public sealed class BookingWriteLock : IDisposable
{
    // A semaphore with one slot: a lock that can be awaited, which `lock` can't.
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public Task WaitAsync(CancellationToken cancellationToken) => _semaphore.WaitAsync(cancellationToken);

    public void Release() => _semaphore.Release();

    public void Dispose() => _semaphore.Dispose();
}
