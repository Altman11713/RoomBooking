using System.Text.Json.Serialization;

using Microsoft.EntityFrameworkCore;

using RoomBooking.Api.Bookings;
using RoomBooking.Api.Data;
using RoomBooking.Api.Rooms;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

// A body that can't be read gets a 400 problem details, in Development as in Production
// (BOOK-15). Without this, Development throws and shows its error page instead.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

// A number sent as a string, such as "roomId": "1", is the wrong JSON type (BOOK-15).
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<RoomBookingDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("RoomBooking")));
builder.Services.AddScoped<BookingService>();

var app = builder.Build();

// Creates the database and its rooms on first start (D-017).
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<RoomBookingDbContext>().Database.EnsureCreated();
}

// Every error is sent as problem details: unexpected ones (500), and the ones the
// framework answers before our code runs, like an unreadable body (400).
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Room Booking API"));
}

// The routes. {id:guid} and {roomId:int}: an id of the wrong kind matches no route, so it
// gets a plain 404 (D-024). ProducesProblem tells Swagger about the 404 and 409 answers
// (D-026), and WithTags groups the routes in Swagger.
app.MapGet("/rooms", async (RoomBookingDbContext db, CancellationToken cancellationToken) =>
{
    var rooms = await db.Rooms.ToListAsync(cancellationToken);

    // Sorted in C#, by exact character order, as the spec asks (ROOM-01, D-023).
    return TypedResults.Ok(rooms.OrderBy(room => room.Name, StringComparer.Ordinal).Select(RoomResponse.From).ToList());
}).WithTags("Rooms");

app.MapPost("/bookings", (CreateBookingRequest request, BookingService bookings, CancellationToken cancellationToken) =>
    bookings.CreateAsync(request, cancellationToken))
    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .WithTags("Bookings");

app.MapGet("/bookings/{id:guid}", (Guid id, BookingService bookings, CancellationToken cancellationToken) =>
    bookings.GetAsync(id, cancellationToken))
    .ProducesProblem(StatusCodes.Status404NotFound)
    .WithTags("Bookings");

app.MapDelete("/bookings/{id:guid}", (Guid id, BookingService bookings, CancellationToken cancellationToken) =>
    bookings.CancelAsync(id, cancellationToken))
    .ProducesProblem(StatusCodes.Status404NotFound)
    .WithTags("Bookings");

app.MapGet("/rooms/{roomId:int}/bookings", (int roomId, BookingService bookings, CancellationToken cancellationToken) =>
    bookings.ListForRoomAsync(roomId, cancellationToken))
    .ProducesProblem(StatusCodes.Status404NotFound)
    .WithTags("Bookings");

app.Run();
