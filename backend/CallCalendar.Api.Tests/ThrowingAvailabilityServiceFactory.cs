using CallCalendar.Bll.Abstractions;
using CallCalendar.Bll.Models;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CallCalendar.Api.Tests;

/// <summary>Factory that replaces the availability service with a throwing one.</summary>
internal sealed class ThrowingAvailabilityServiceFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IAvailabilityService>();
            services.AddSingleton<IAvailabilityService, ThrowingAvailabilityService>();
        });
    }

    private sealed class ThrowingAvailabilityService : IAvailabilityService
    {
        public Result<IReadOnlyList<AvailabilitySlot>> GetAvailability(AvailabilityQuery query)
        {
            throw new InvalidOperationException("boom");
        }
    }
}
