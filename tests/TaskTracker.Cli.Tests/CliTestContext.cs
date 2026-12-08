using Microsoft.Extensions.Logging.Abstractions;

using TaskTracker.Application.Features.AddTask;
using TaskTracker.Application.Features.ChangeTaskStatus;
using TaskTracker.Application.Features.DeleteTask;
using TaskTracker.Application.Features.ListTask;
using TaskTracker.Application.Features.UpdateTask;
using TaskTracker.Cli.Commands;
using TaskTracker.Cli.Tests.Fakes;

namespace TaskTracker.Cli.Tests;

public sealed record InvocationResult(
    int ExitCode,
    string Output,
    string Error);

/// <summary>
/// Builds a fully wired <see cref="TaskTrackerCli"/> backed by an in-memory
/// repository and deterministic time.
/// </summary>
public sealed class CliTestContext
{
    private static readonly DateTimeOffset Now =
        new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    public CliTestContext()
    {
        Repository = new InMemoryTaskItemRepository();

        var timeProvider = new TestTimeProvider(Now);

        var commandHandler = new TaskCliCommandHandler(
            new AddTaskHandler(
                Repository,
                NullLogger<AddTaskHandler>.Instance,
                timeProvider),
            new ListTaskHandler(
                Repository,
                NullLogger<ListTaskHandler>.Instance),
            new UpdateTaskHandler(
                Repository,
                NullLogger<UpdateTaskHandler>.Instance,
                timeProvider),
            new DeleteTaskHandler(
                Repository,
                NullLogger<DeleteTaskHandler>.Instance),
            new ChangeTaskStatusHandler(
                Repository,
                NullLogger<ChangeTaskStatusHandler>.Instance),
            Repository);

        Cli = new TaskTrackerCli(commandHandler);
    }

    public InMemoryTaskItemRepository Repository { get; }

    public TaskTrackerCli Cli { get; }

    public async Task<InvocationResult> RunAsync(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exitCode = await Cli.InvokeAsync(args, output, error);

        return new InvocationResult(
            exitCode,
            output.ToString(),
            error.ToString());
    }
}
