using CallCalendar.Api.Models;
using CallCalendar.Bll.Models;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CallCalendar.Api.Problems;

/// <summary>Writes a problem details response with the standard media type.</summary>
public sealed class ProblemResult(ProblemDetails problem) : IResult
{
    /// <summary>Problem details body.</summary>
    public ProblemDetails Problem { get; } = problem;

    /// <summary>Creates a validation problem details response.</summary>
    public static ProblemResult Validation(
        HttpContext context,
        IReadOnlyList<ProblemErrorResponse> errors)
    {
        return new ProblemResult(ProblemEnvelope.Create(
            context,
            "validation_failed",
            "Одно или несколько полей заполнены неверно.",
            errors));
    }

    /// <summary>Creates a problem details response from a failed business result.</summary>
    public static ProblemResult FromResult<T>(Result<T> result, HttpContext context)
    {
        if (result.Exception is not null)
        {
            var logger = context.RequestServices.GetRequiredService<ILogger<ProblemResult>>();
            ProblemLog.UnexpectedBusinessResult(
                logger,
                result.Exception,
                result.ErrorCode ?? "internal_error");

            return new ProblemResult(ProblemEnvelope.Create(context, "internal_error"));
        }

        return new ProblemResult(ProblemEnvelope.Create(
            context,
            result.ErrorCode ?? "internal_error",
            result.Message));
    }

    /// <inheritdoc />
    public async Task ExecuteAsync(HttpContext httpContext)
    {
        httpContext.Response.StatusCode =
            Problem.Status ?? StatusCodes.Status500InternalServerError;

        await httpContext.Response.WriteAsJsonAsync(
            Problem,
            options: null,
            contentType: "application/problem+json",
            httpContext.RequestAborted);
    }
}

/// <summary>Result-to-HTTP helpers.</summary>
public static class ProblemResultExtensions
{
    /// <summary>Converts a failed business result into a problem details response.</summary>
    public static ProblemResult ToProblemResult<T>(this Result<T> result, HttpContext context)
    {
        return ProblemResult.FromResult(result, context);
    }
}
