using CallCalendar.Api.Mappings;
using CallCalendar.Api.Problems;
using CallCalendar.Api.Validators;
using CallCalendar.Bll.Abstractions;

namespace CallCalendar.Api.Endpoints;

/// <summary>Availability endpoints.</summary>
public static class AvailabilityEndpoints
{
    private const string AvailabilityPath = "/api/availability";

    /// <summary>Maps the public availability endpoint.</summary>
    public static IEndpointRouteBuilder MapAvailabilityEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(
                AvailabilityPath,
                (
                    string? meetingTypeId,
                    string? date,
                    IAvailabilityService service,
                    HttpContext context) =>
                {
                    var query = AvailabilityRequestValidator.Validate(
                        meetingTypeId,
                        date,
                        out var errors);

                    if (query is null)
                    {
                        return ProblemResult.Validation(context, errors);
                    }

                    var result = service.GetAvailability(query);
                    if (!result.Success)
                    {
                        return result.ToProblemResult(context);
                    }

                    return Results.Ok(
                        result.Payload
                            .Select(slot => slot.ToResponse())
                            .ToArray());
                })
            .WithName("getAvailability");

        return app;
    }
}
