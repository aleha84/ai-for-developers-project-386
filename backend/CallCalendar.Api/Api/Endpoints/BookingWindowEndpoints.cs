using CallCalendar.Api.Mappings;
using CallCalendar.Bll.Abstractions;

namespace CallCalendar.Api.Endpoints;

/// <summary>Booking window endpoints.</summary>
public static class BookingWindowEndpoints
{
    private const string BookingWindowPath = "/api/booking-window";

    /// <summary>Maps the public booking window endpoint.</summary>
    public static IEndpointRouteBuilder MapBookingWindowEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(
                BookingWindowPath,
                (IBookingWindowService service) => Results.Ok(service.GetWindow().ToResponse()))
            .WithName("getBookingWindow");

        return app;
    }
}
