using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using TaskTracker.Application.Features.AddTask;
using TaskTracker.Application.Features.ChangeTaskStatus;
using TaskTracker.Application.Features.DeleteTask;
using TaskTracker.Application.Features.ListTask;
using TaskTracker.Application.Features.UpdateTask;

namespace TaskTracker.Application.Features;

public static class FeaturesDependencyInjection
{
    public static IServiceCollection AddFeatures(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.TryAddSingleton<AddTaskHandler>();
        services.TryAddSingleton<ListTaskHandler>();
        services.TryAddSingleton<DeleteTaskHandler>();
        services.TryAddSingleton<UpdateTaskHandler>();
        services.TryAddSingleton<ChangeTaskStatusHandler>();

        return services;
    }
}