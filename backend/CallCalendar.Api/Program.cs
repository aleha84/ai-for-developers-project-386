using CallCalendar.Api.Implementations;
using CallCalendar.Bll.Implementations;

using Microsoft.AspNetCore.Routing;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddBll();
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

app.Run();

public partial class Program { }
