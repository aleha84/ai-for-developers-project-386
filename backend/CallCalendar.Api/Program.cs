using CallCalendar.Api.Endpoints;
using CallCalendar.Api.Logging;
using CallCalendar.Api.Middleware;
using CallCalendar.Api.Problems;
using CallCalendar.Bll;

using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;

var builder = WebApplication.CreateBuilder(args);

var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
{
    if (!int.TryParse(port, out var parsedPort) || parsedPort is < 1 or > 65535)
    {
        throw new InvalidOperationException(
            $"PORT must be an integer between 1 and 65535, got '{port}'.");
    }

    builder.WebHost.UseUrls($"http://0.0.0.0:{parsedPort}");
}

builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options =>
{
    options.SingleLine = true;
    options.IncludeScopes = true;
    options.TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z' ";
    options.UseUtcTimestamp = true;
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    // The container is reachable only through the platform proxy (Render in production).
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddBll();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = ProblemEnvelope.Customize;
});
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

var app = builder.Build();

ApplicationLog.Starting(
    app.Logger,
    app.Environment.EnvironmentName,
    string.IsNullOrWhiteSpace(port) ? "default" : port);

app.Lifetime.ApplicationStarted.Register(() =>
{
    if (app.Logger.IsEnabled(LogLevel.Information))
    {
        var urls = string.Join(", ", app.Urls);
        ApplicationLog.Started(app.Logger, urls);
    }
});

app.Lifetime.ApplicationStopping.Register(() => ApplicationLog.Stopping(app.Logger));

app.UseForwardedHeaders();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseMiddleware<SpaFallbackMiddleware>();

app.MapHealthEndpoints();
app.MapMeetingTypeEndpoints();
app.MapBookingWindowEndpoints();
app.MapAvailabilityEndpoints();
app.MapBookingEndpoints();
app.MapAdminBookingEndpoints();

app.Run();

public partial class Program { }
