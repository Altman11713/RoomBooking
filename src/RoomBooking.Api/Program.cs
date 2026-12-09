using System.Text.Json.Serialization;

using Microsoft.EntityFrameworkCore;

using RoomBooking.Api.Bookings;
using RoomBooking.Api.Common;
using RoomBooking.Api.Data;
using RoomBooking.Api.Rooms;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();

// Errors, including a body that can't be read (BOOK-15), are sent as problem details.
builder.Services.AddProblemDetails();

// By default, Development throws on a body that can't be read and lets the developer
// exception page answer, while Production sends a bare 400. Turning the throw off gives
// both the same path: a bare 400, which UseStatusCodePages below turns into problem details.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

// A number sent as a string, such as "roomId": "1", is the wrong JSON type (BOOK-15).
// The web defaults would quietly accept it.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;

    // Times go out in UTC with a Z, not +00:00 (BOOK-10).
    options.SerializerOptions.Converters.Add(new UtcDateTimeOffsetJsonConverter());
});

builder.Services.AddSingleton(TimeProvider.System);

// The connection string is read when the first DbContext is made, so tests can swap it.
builder.Services.AddDbContext<RoomBookingDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("RoomBooking")));
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<RoomService>();

// One lock shared by every request (BOOK-11).
builder.Services.AddSingleton<BookingWriteLock>();

var app = builder.Build();

// Creates the database and its tables on first start, if they don't exist yet (D-017).
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<RoomBookingDbContext>().Database.EnsureCreated();
}

// An unexpected error becomes a 500 problem details, not an empty response.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Room Booking API"));
}

app.MapBookingEndpoints();
app.MapRoomEndpoints();

app.Run();
