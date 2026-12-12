using CallCalendar.Api.Mappings;
using CallCalendar.Api.Models;
using CallCalendar.Api.Problems;
using CallCalendar.Api.Validators;
using CallCalendar.Bll.Abstractions;

namespace CallCalendar.Api.Endpoints;

/// <summary>Meeting type endpoints.</summary>
public static class MeetingTypeEndpoints
{
    private const string MeetingTypesPath = "/api/meeting-types";

    /// <summary>Maps public catalog and admin creation endpoints.</summary>
    public static IEndpointRouteBuilder MapMeetingTypeEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(
                MeetingTypesPath,
                (IMeetingTypeService service) => Results.Ok(
                    service.GetActiveMeetingTypes()
                        .Select(meetingType => meetingType.ToResponse())
                        .ToArray()))
            .WithName("listMeetingTypes");

        app.MapPost(
                "/api/admin/meeting-types",
                (
                    CreateMeetingTypeRequest request,
                    IMeetingTypeService service,
                    HttpContext context) =>
                {
                    var errors = CreateMeetingTypeRequestValidator.Validate(request);
                    if (errors.Count > 0)
                    {
                        return ProblemResult.Validation(context, errors);
                    }

                    var result = service.CreateMeetingType(request.ToCommand());
                    if (!result.Success)
                    {
                        return result.ToProblemResult(context);
                    }

                    return Results.Created(MeetingTypesPath, result.Payload.ToResponse());
                })
            .WithName("createMeetingType");

        return app;
    }
}
