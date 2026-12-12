using CallCalendar.Dal.Abstractions;

using Microsoft.Extensions.DependencyInjection;

namespace CallCalendar.Dal.Implementations;

/// <summary>DAL service registration.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Registers data access services.</summary>
    public static IServiceCollection AddDal(this IServiceCollection services)
    {
        services.AddSingleton<IMeetingTypeRepository>(_ => new MeetingTypeRepository());
        return services;
    }
}
