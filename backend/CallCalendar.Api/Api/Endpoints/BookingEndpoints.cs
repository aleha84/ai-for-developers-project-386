using CallCalendar.Api.Mappings;
using CallCalendar.Api.Models;
using CallCalendar.Api.Problems;
using CallCalendar.Api.Validators;
using CallCalendar.Bll.Abstractions;

namespace CallCalendar.Api.Endpoints;

/// <summary>Guest booking endpoints.</summary>
public static class BookingEndpoints
{
    private const string BookingsPath = "/api/bookings";

    /// <summary>Maps the guest booking creation endpoint.</summary>
    public static IEndpointRouteBuilder MapBookingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost(
                BookingsPath,
                (
                    CreateBookingRequest request,
                    IBookingService service,
                    HttpContext context) =>
                {
                    var command = CreateBookingRequestValidator.Validate(request, out var errors);
                    if (command is null)
                    {
                        return ProblemResult.Validation(context, errors);
                    }

                    var result = service.CreateBooking(command);
                    if (!result.Success)
                    {
                        return result.ToProblemResult(context);
                    }

                    return Results.Created(BookingsPath, result.Payload.ToResponse());
                })
            .WithName("createBooking");

        return app;
    }
}
