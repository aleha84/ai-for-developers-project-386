using CallCalendar.Dal.Abstractions;
using CallCalendar.Dal.Implementations;

using Microsoft.Extensions.DependencyInjection;

namespace CallCalendar.Dal;

/// <summary>DAL service registration.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Registers data access services.</summary>
    public static IServiceCollection AddDal(this IServiceCollection services)
    {
        services.AddSingleton<IMeetingTypeRepository, MeetingTypeRepository>();
        services.AddSingleton<IBookingRepository, BookingRepository>();
        return services;
    }
}
