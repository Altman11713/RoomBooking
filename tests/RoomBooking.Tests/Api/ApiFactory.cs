using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace RoomBooking.Tests.Api;

/// <summary>
/// Starts the API in memory for tests over HTTP. Each instance has its own SQLite
/// database file, so each test class starts with no bookings (D-018). The clock is
/// fixed at 2026-12-10T08:00:00Z, the "now" of the spec's acceptance cases.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"roombooking-tests-{Guid.NewGuid():N}.db");

    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:RoomBooking", $"Data Source={_databasePath}");
        builder.ConfigureServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Time)));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            // SQLite keeps pooled connections open, which would lock the file on Windows.
            SqliteConnection.ClearAllPools();
            File.Delete(_databasePath);
        }
    }
}
