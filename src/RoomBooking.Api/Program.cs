using System.Text.Json.Serialization;

using RoomBooking.Api.Bookings;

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
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);

builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();

app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Room Booking API"));
}

app.MapBookingEndpoints();

app.Run();
