using Microsoft.EntityFrameworkCore;

using RoomBooking.Api.Bookings;

namespace RoomBooking.Api.Data;

public class RoomBookingDbContext(DbContextOptions<RoomBookingDbContext> options) : DbContext(options)
{
    public DbSet<Booking> Bookings => Set<Booking>();
}
