using Microsoft.AspNetCore.Hosting;

namespace RoomBooking.Tests.Api;

/// <summary>
/// The API as it runs in Production. <see cref="ApiFactory"/> runs it in Development,
/// where the framework handles some errors differently (the developer exception page).
/// </summary>
public class ProductionApiFactory : ApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseEnvironment("Production");
    }
}
