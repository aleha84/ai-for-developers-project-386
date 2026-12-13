using CallCalendar.Api.Mappings;
using CallCalendar.Bll.Abstractions;

namespace CallCalendar.Api.Endpoints;

/// <summary>Owner admin booking endpoints.</summary>
public static class AdminBookingEndpoints
{
    private const string AdminBookingsPath = "/api/admin/bookings";

    /// <summary>Maps the owner bookings list endpoint.</summary>
    public static IEndpointRouteBuilder MapAdminBookingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(
                AdminBookingsPath,
                (IBookingService service) => Results.Ok(
                    service.GetAllBookings()
                        .Select(booking => booking.ToResponse())
                        .ToArray()))
            .WithName("listAdminBookings");

        return app;
    }
}
