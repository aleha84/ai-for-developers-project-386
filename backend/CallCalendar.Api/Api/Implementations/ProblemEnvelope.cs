using System.Diagnostics;

using CallCalendar.Api.Models;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CallCalendar.Api.Implementations;

/// <summary>Builds RFC 9457 problem details for business and framework errors.</summary>
public static class ProblemEnvelope
{
    /// <summary>Creates a problem details body for an error code.</summary>
    public static ProblemDetails Create(
        HttpContext context,
        string code,
        string? detail = null,
        IReadOnlyList<ProblemErrorResponse>? errors = null)
    {
        var definition = ProblemCatalog.Get(code);
        var problem = new ProblemDetails
        {
            Type = $"/problems/{code}",
            Title = definition.Title,
            Status = definition.Status,
            Detail = detail ?? definition.Detail,
            Instance = context.Request.Path.Value ?? string.Empty,
        };

        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = CreateTraceId();

        if (errors is { Count: > 0 })
        {
            problem.Extensions["errors"] = errors;
        }

        return problem;
    }

    /// <summary>Rewrites a framework problem details body to the shared envelope.</summary>
    public static void Customize(ProblemDetailsContext context)
    {
        var status = context.ProblemDetails.Status ?? context.HttpContext.Response.StatusCode;
        var code = status switch
        {
            StatusCodes.Status400BadRequest => "invalid_request",
            StatusCodes.Status404NotFound => "not_found",
            StatusCodes.Status405MethodNotAllowed => "method_not_allowed",
            StatusCodes.Status415UnsupportedMediaType => "unsupported_media_type",
            _ => "internal_error",
        };

        Apply(context, code);
    }

    /// <summary>Rewrites a framework problem details body for a specific code.</summary>
    public static void Apply(ProblemDetailsContext context, string code)
    {
        var problem = Create(context.HttpContext, code);
        context.ProblemDetails.Type = problem.Type;
        context.ProblemDetails.Title = problem.Title;
        context.ProblemDetails.Status = problem.Status;
        context.ProblemDetails.Detail = problem.Detail;
        context.ProblemDetails.Instance = problem.Instance;
        context.ProblemDetails.Extensions.Clear();

        foreach (var extension in problem.Extensions)
        {
            context.ProblemDetails.Extensions[extension.Key] = extension.Value;
        }
    }

    private static string CreateTraceId()
    {
        return Activity.Current?.TraceId.ToHexString() ?? Guid.NewGuid().ToString("N");
    }
}
