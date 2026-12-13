using System.Diagnostics;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace CallCalendar.Api.Middleware;

/// <summary>
/// Logs request start and completion without reading the request body or headers.
/// </summary>
internal sealed partial class RequestLoggingMiddleware(
    RequestDelegate next,
    ILogger<RequestLoggingMiddleware> logger)
{
    private const string ApiPrefix = "/api";
    private const string HealthPath = "/health";

    /// <summary>Processes one HTTP request.</summary>
    public async Task InvokeAsync(HttpContext context)
    {
        var isInfrastructure = IsInfrastructureRequest(context.Request);
        var method = context.Request.Method;
        var path = context.Request.Path.Value ?? "/";
        var query = context.Request.QueryString.Value ?? string.Empty;
        var clientIp = ResolveClientIp(context);
        var traceId = Activity.Current?.TraceId.ToHexString() ?? context.TraceIdentifier;
        var requestId = context.TraceIdentifier;

        using var scope = logger.BeginScope(new Dictionary<string, object?>
        {
            ["traceId"] = traceId,
            ["requestId"] = requestId,
        });

        if (isInfrastructure)
        {
            LogRequestStartedDebug(logger, method, path, query, clientIp, traceId);
        }
        else
        {
            LogRequestStarted(logger, method, path, query, clientIp, traceId);
        }

        var startedAt = Stopwatch.GetTimestamp();
        try
        {
            await next(context);
        }
        finally
        {
            var elapsedMilliseconds = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
            var statusCode = context.Response.StatusCode;

            if (statusCode >= StatusCodes.Status500InternalServerError)
            {
                LogRequestFailed(
                    logger,
                    method,
                    path,
                    query,
                    statusCode,
                    elapsedMilliseconds,
                    clientIp,
                    traceId);
            }
            else if (isInfrastructure)
            {
                LogRequestCompletedDebug(
                    logger,
                    method,
                    path,
                    query,
                    statusCode,
                    elapsedMilliseconds,
                    clientIp,
                    traceId);
            }
            else
            {
                LogRequestCompleted(
                    logger,
                    method,
                    path,
                    query,
                    statusCode,
                    elapsedMilliseconds,
                    clientIp,
                    traceId);
            }
        }
    }

    private static bool IsInfrastructureRequest(HttpRequest request)
    {
        var path = request.Path;
        return path.StartsWithSegments(HealthPath)
            || (!path.StartsWithSegments(ApiPrefix) && System.IO.Path.HasExtension(path.Value));
    }

    private static string ResolveClientIp(HttpContext context)
    {
        var address = context.Connection.RemoteIpAddress;
        if (address is null)
        {
            return "unknown";
        }

        var normalized = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
        return normalized.ToString();
    }

    [LoggerMessage(
        EventId = 1001,
        Level = LogLevel.Information,
        Message = "HTTP request started: {Method} {Path}{Query} from {ClientIp} traceId={TraceId}")]
    private static partial void LogRequestStarted(
        ILogger logger,
        string method,
        string path,
        string query,
        string clientIp,
        string traceId);

    [LoggerMessage(
        EventId = 1003,
        Level = LogLevel.Debug,
        Message = "HTTP request started: {Method} {Path}{Query} from {ClientIp} traceId={TraceId}")]
    private static partial void LogRequestStartedDebug(
        ILogger logger,
        string method,
        string path,
        string query,
        string clientIp,
        string traceId);

    [LoggerMessage(
        EventId = 1002,
        Level = LogLevel.Information,
        Message = "HTTP request completed: {Method} {Path}{Query} -> {StatusCode} in {ElapsedMilliseconds:0.0} ms from {ClientIp} traceId={TraceId}")]
    private static partial void LogRequestCompleted(
        ILogger logger,
        string method,
        string path,
        string query,
        int statusCode,
        double elapsedMilliseconds,
        string clientIp,
        string traceId);

    [LoggerMessage(
        EventId = 1004,
        Level = LogLevel.Debug,
        Message = "HTTP request completed: {Method} {Path}{Query} -> {StatusCode} in {ElapsedMilliseconds:0.0} ms from {ClientIp} traceId={TraceId}")]
    private static partial void LogRequestCompletedDebug(
        ILogger logger,
        string method,
        string path,
        string query,
        int statusCode,
        double elapsedMilliseconds,
        string clientIp,
        string traceId);

    [LoggerMessage(
        EventId = 1005,
        Level = LogLevel.Error,
        Message = "HTTP request failed: {Method} {Path}{Query} -> {StatusCode} in {ElapsedMilliseconds:0.0} ms from {ClientIp} traceId={TraceId}")]
    private static partial void LogRequestFailed(
        ILogger logger,
        string method,
        string path,
        string query,
        int statusCode,
        double elapsedMilliseconds,
        string clientIp,
        string traceId);
}
