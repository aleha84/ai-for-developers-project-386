using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace CallCalendar.Api.Middleware;

/// <summary>
/// Serves the SPA entry point for client-side routes without adding a catch-all endpoint.
/// Keeping it as middleware preserves API content negotiation and 415 responses.
/// </summary>
internal sealed class SpaFallbackMiddleware(
    RequestDelegate next,
    IWebHostEnvironment environment)
{
    private readonly string? _indexPath = ResolveIndexPath(environment);

    /// <summary>Processes one HTTP request.</summary>
    public async Task InvokeAsync(HttpContext context)
    {
        await next(context);

        if (_indexPath is null
            || context.Response.StatusCode != StatusCodes.Status404NotFound
            || context.Response.HasStarted
            || (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
            || context.Request.Path.StartsWithSegments("/api")
            || context.Request.Path.StartsWithSegments("/health")
            || System.IO.Path.HasExtension(context.Request.Path.Value))
        {
            return;
        }

        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.SendFileAsync(_indexPath);
    }

    private static string? ResolveIndexPath(IWebHostEnvironment environment)
    {
        var webRoot = environment.WebRootPath;
        if (string.IsNullOrEmpty(webRoot))
        {
            return null;
        }

        var indexPath = System.IO.Path.Combine(webRoot, "index.html");
        return File.Exists(indexPath) ? indexPath : null;
    }
}
