using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using TaskTracker.Application;
using TaskTracker.Cli;

var builder = Host.CreateApplicationBuilder(
    new HostApplicationBuilderSettings
    {
        Args = []
    });

builder.Logging.ClearProviders();
builder.Logging.AddConsole(options =>
{
    // Keep stdout reserved for command output; diagnostics go to stderr.
    options.LogToStandardErrorThreshold = LogLevel.Trace;
});
builder.Logging.SetMinimumLevel(LogLevel.Warning);

builder.Services.AddApplication(builder.Configuration);
builder.Services.AddCli();

using var host = builder.Build();

var cli = host.Services.GetRequiredService<TaskTrackerCli>();

try
{
    return await cli.InvokeAsync(args);
}
catch (Exception exception)
{
    Console.Error.WriteLine($"Error: {exception.Message}");
    return ExitCodes.Failure;
}
