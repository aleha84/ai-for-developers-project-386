using CallCalendar.Bll.Abstractions;
using CallCalendar.Bll.Implementations;
using CallCalendar.Dal;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CallCalendar.Bll;

/// <summary>BLL service registration.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Registers business logic services and their dependencies.</summary>
    public static IServiceCollection AddBll(this IServiceCollection services)
    {
        services.AddDal();
        services.AddLogging();
        services.TryAddSingleton(TimeProvider.System);
        services.AddTransient<IMeetingTypeService, MeetingTypeService>();
        services.AddTransient<IBookingWindowService, BookingWindowService>();
        services.AddTransient<IAvailabilityService, AvailabilityService>();
        services.AddTransient<IBookingService, BookingService>();
        return services;
    }
}
