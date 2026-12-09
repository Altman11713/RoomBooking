using Microsoft.EntityFrameworkCore;

using RoomBooking.Api.Bookings;
using RoomBooking.Api.Rooms;

namespace RoomBooking.Api.Data;

public class RoomBookingDbContext(DbContextOptions<RoomBookingDbContext> options) : DbContext(options)
{
    public DbSet<Room> Rooms => Set<Room>();

    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Room>(room =>
        {
            room.HasIndex(r => r.Name).IsUnique();

            // The rooms from the spec's Domain section, created with the database.
            room.HasData(
                new Room { Id = 1, Name = "Aarhus", Capacity = 8 },
                new Room { Id = 2, Name = "Odense", Capacity = 4 },
                new Room { Id = 3, Name = "Aalborg", Capacity = 12 },
                new Room { Id = 4, Name = "Esbjerg", Capacity = 2 });
        });

        // Every booking belongs to a room that exists.
        modelBuilder.Entity<Booking>()
            .HasOne<Room>()
            .WithMany()
            .HasForeignKey(b => b.RoomId);
    }
}
