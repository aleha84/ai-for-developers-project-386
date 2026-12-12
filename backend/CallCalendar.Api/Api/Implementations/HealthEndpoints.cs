using CallCalendar.Api.Models;

namespace CallCalendar.Api.Implementations;

/// <summary>Health check endpoints.</summary>
public static class HealthEndpoints
{
    /// <summary>Maps the health check endpoint.</summary>
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", () => Results.Ok(new HealthResponse("ok")))
            .WithName("getHealth");

        return app;
    }
}
