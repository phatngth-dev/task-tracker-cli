using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using TaskTracker.Application.Features.Shared;
using TaskTracker.Application.Infrastructure.Configuration;
using TaskTracker.Application.Infrastructure.Persistence;

namespace TaskTracker.Application.Infrastructure;

public static class InfrastructureDependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        
        services.TryAddSingleton<ITaskItemRepository>(_ =>
            new JsonTaskItemRepository(
                TaskTrackerStorage.GetDataFilePath(configuration)));

        return services;
    }
}
