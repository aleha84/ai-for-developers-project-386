using CallCalendar.Api.Endpoints;
using CallCalendar.Api.Problems;
using CallCalendar.Bll;

using Microsoft.AspNetCore.Routing;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddBll();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = ProblemEnvelope.Customize;
});
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapHealthEndpoints();
app.MapMeetingTypeEndpoints();
app.MapBookingWindowEndpoints();
app.MapAvailabilityEndpoints();
app.MapBookingEndpoints();
app.MapAdminBookingEndpoints();

app.Run();

public partial class Program { }
