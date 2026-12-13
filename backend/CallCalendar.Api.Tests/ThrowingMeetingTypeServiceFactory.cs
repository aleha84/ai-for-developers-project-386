using CallCalendar.Bll.Abstractions;
using CallCalendar.Bll.Models;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CallCalendar.Api.Tests;

/// <summary>Factory that replaces the meeting type service with a throwing one.</summary>
internal sealed class ThrowingMeetingTypeServiceFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IMeetingTypeService>();
            services.AddSingleton<IMeetingTypeService, ThrowingMeetingTypeService>();
        });
    }

    private sealed class ThrowingMeetingTypeService : IMeetingTypeService
    {
        public IReadOnlyList<MeetingType> GetActiveMeetingTypes()
        {
            throw new InvalidOperationException("boom");
        }

        public Result<MeetingType> CreateMeetingType(CreateMeetingTypeCommand command)
        {
            throw new InvalidOperationException("boom");
        }
    }
}
