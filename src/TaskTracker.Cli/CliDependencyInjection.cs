using Microsoft.Extensions.DependencyInjection;

using TaskTracker.Cli.Commands;

namespace TaskTracker.Cli;

public static class CliDependencyInjection
{
    public static IServiceCollection AddCli(
        this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<TaskCliCommandHandler>();
        services.AddSingleton<TaskTrackerCli>();

        return services;
    }
}
