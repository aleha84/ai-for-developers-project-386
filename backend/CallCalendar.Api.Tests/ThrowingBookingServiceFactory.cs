using CallCalendar.Bll.Abstractions;
using CallCalendar.Bll.Models;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace CallCalendar.Api.Tests;

/// <summary>Factory that replaces the booking service with a throwing one.</summary>
internal sealed class ThrowingBookingServiceFactory : WebApplicationFactory<Program>
{
    public TestLoggerProvider Logs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureLogging(logging =>
        {
            logging.ClearProviders();
            logging.AddProvider(Logs);
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IBookingService>();
            services.AddSingleton<IBookingService, ThrowingBookingService>();
        });
    }

    private sealed class ThrowingBookingService : IBookingService
    {
        public Result<Booking> CreateBooking(CreateBookingCommand command)
        {
            throw new InvalidOperationException("boom");
        }

        public IReadOnlyList<Booking> GetAllBookings()
        {
            throw new InvalidOperationException("boom");
        }
    }
}
