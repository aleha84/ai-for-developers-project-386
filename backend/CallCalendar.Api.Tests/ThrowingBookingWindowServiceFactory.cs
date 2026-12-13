using CallCalendar.Bll.Abstractions;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CallCalendar.Api.Tests;

/// <summary>Factory that replaces the booking window service with a throwing one.</summary>
internal sealed class ThrowingBookingWindowServiceFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IBookingWindowService>();
            services.AddSingleton<IBookingWindowService, ThrowingBookingWindowService>();
        });
    }

    private sealed class ThrowingBookingWindowService : IBookingWindowService
    {
        public IReadOnlyList<DateOnly> GetWindow()
        {
            throw new InvalidOperationException("boom");
        }
    }
}
