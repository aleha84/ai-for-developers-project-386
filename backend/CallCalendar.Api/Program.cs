using CallCalendar.Api;
using CallCalendar.Bll;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddBll();

var app = builder.Build();

app.MapHealthEndpoints();

app.Run();

public partial class Program { }
