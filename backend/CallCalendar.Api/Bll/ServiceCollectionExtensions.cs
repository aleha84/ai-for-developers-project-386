using CallCalendar.Dal;

using Microsoft.Extensions.DependencyInjection;

namespace CallCalendar.Bll;

/// <summary>BLL service registration.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Registers business logic services and their dependencies.</summary>
    public static IServiceCollection AddBll(this IServiceCollection services)
    {
        services.AddDal();
        services.AddSingleton<IMeetingTypeService>(
            provider => new MeetingTypeService(provider.GetRequiredService<IMeetingTypeRepository>()));
        return services;
    }
}
