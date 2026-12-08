using AwesomeAssertions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using TaskTracker.Application;
using TaskTracker.Application.Features.Shared;
using TaskTracker.Application.Infrastructure.Configuration;
using TaskTracker.Cli;

using Xunit;

namespace TaskTracker.Integration.Tests.Cli;

public sealed class CliWorkflowTests : IDisposable
{
    private readonly string _directory;

    public CliWorkflowTests()
    {
        _directory = Path.Combine(
            Path.GetTempPath(),
            "task-tracker-tests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_directory);
    }

    private string FilePath =>
        Path.Combine(_directory, "tasks.json");

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private ServiceProvider BuildProvider(string? dataFilePath = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    [TaskTrackerStorage.DataFileEnvironmentVariable] =
                        dataFilePath ?? FilePath
                })
            .Build();

        var services = new ServiceCollection();

        services.AddLogging();
        services.AddApplication(configuration);
        services.AddCli();

        return services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateOnBuild = true,
                ValidateScopes = true
            });
    }

    private static async Task<InvocationResult> RunAsync(
        TaskTrackerCli cli,
        params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exitCode = await cli.InvokeAsync(args, output, error);

        return new InvocationResult(
            exitCode,
            output.ToString(),
            error.ToString());
    }

    [Fact]
    public async Task FullWorkflow_ExercisesEveryCommand()
    {
        using var provider = BuildProvider();

        var cli = provider.GetRequiredService<TaskTrackerCli>();
        var repository = provider.GetRequiredService<ITaskItemRepository>();

        var add = await RunAsync(
            cli,
            "add",
            "Buy groceries",
            "--description",
            "Milk and eggs");

        add.ExitCode.Should().Be(0);
        add.Output.Should().Contain("Task added successfully (ID:");

        var stored = await repository.GetAllAsync(TaskFilter.All);
        stored.Value.Should().ContainSingle();

        var taskId = stored.Value[0].Id;

        var list = await RunAsync(cli, "list");

        list.ExitCode.Should().Be(0);
        list.Output.Should().Contain("Buy groceries");
        list.Output.Should().Contain("todo");

        var inProgress = await RunAsync(
            cli,
            "mark-in-progress",
            taskId.ToString());

        inProgress.ExitCode.Should().Be(0);
        inProgress.Output.Should().Contain("marked as in-progress");

        var done = await RunAsync(cli, "mark-done", taskId.ToString());

        done.ExitCode.Should().Be(0);
        done.Output.Should().Contain("marked as done");

        var doneList = await RunAsync(cli, "list", "done");

        doneList.ExitCode.Should().Be(0);
        doneList.Output.Should().Contain("Buy groceries");
        doneList.Output.Should().Contain("done");

        var update = await RunAsync(
            cli,
            "update",
            taskId.ToString(),
            "--title",
            "Buy groceries and cook",
            "--description",
            "Dinner");

        update.ExitCode.Should().Be(0);
        update.Output.Should().Contain($"Task {taskId} updated.");

        var updatedList = await RunAsync(cli, "list");

        updatedList.Output.Should().Contain("Buy groceries and cook");
        updatedList.Output.Should().Contain("Dinner");

        var delete = await RunAsync(cli, "delete", taskId.ToString());

        delete.ExitCode.Should().Be(0);
        delete.Output.Should().Contain($"Task {taskId} deleted.");

        var emptyList = await RunAsync(cli, "list");

        emptyList.ExitCode.Should().Be(0);
        emptyList.Output.Should().Contain("No tasks found.");
    }

    [Fact]
    public async Task DataPersists_AcrossProviderRestarts()
    {
        using (var firstProvider = BuildProvider())
        {
            var cli = firstProvider
                .GetRequiredService<TaskTrackerCli>();

            var add = await RunAsync(cli, "add", "Persisted task");

            add.ExitCode.Should().Be(0);
        }

        File.Exists(FilePath).Should().BeTrue();

        using (var secondProvider = BuildProvider())
        {
            var cli = secondProvider
                .GetRequiredService<TaskTrackerCli>();

            var list = await RunAsync(cli, "list");

            list.ExitCode.Should().Be(0);
            list.Output.Should().Contain("Persisted task");
        }
    }

    [Fact]
    public async Task CorruptedDataFile_SurfacesJsonException()
    {
        await File.WriteAllTextAsync(FilePath, "{ not valid json");

        using var provider = BuildProvider();

        var cli = provider.GetRequiredService<TaskTrackerCli>();

        using var output = new StringWriter();
        using var error = new StringWriter();

        var act = () => cli.InvokeAsync(["list"], output, error);

        await act.Should()
            .ThrowAsync<System.Text.Json.JsonException>();
    }

    // ================================================
    // STORAGE COMMAND
    // ================================================

    [Fact]
    public async Task StoragePath_PrintsResolvedPathAndSucceeds()
    {
        using var provider = BuildProvider();
        var cli = provider.GetRequiredService<TaskTrackerCli>();

        var result = await RunAsync(cli, "storage", "path");

        result.ExitCode.Should().Be(0);
        result.Output.Trim().Should().Be(Path.GetFullPath(FilePath));
        result.Error.Should().BeEmpty();
    }

    [Fact]
    public async Task StorageInfo_WhenFileMissing_ReportsNotCreated()
    {
        using var provider = BuildProvider();
        var cli = provider.GetRequiredService<TaskTrackerCli>();

        var result = await RunAsync(cli, "storage", "info");

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain($"Storage file: {Path.GetFullPath(FilePath)}");
        result.Output.Should().Contain($"Directory: {Path.GetDirectoryName(Path.GetFullPath(FilePath))}");
        result.Output.Should().Contain($"File name: {Path.GetFileName(FilePath)}");
        result.Output.Should().Contain("Exists: no");
        result.Output.Should().Contain("The storage file has not been created yet.");
    }

    [Fact]
    public async Task StorageWithoutSubcommand_ShowsInfo()
    {
        using var provider = BuildProvider();
        var cli = provider.GetRequiredService<TaskTrackerCli>();

        var result = await RunAsync(cli, "storage");

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain("Storage file:");
    }

    [Fact]
    public async Task StorageInit_CreatesParentDirectoryAndFile()
    {
        var nestedPath = Path.Combine(
            _directory,
            "nested",
            "data",
            "tasks.json");

        using var provider = BuildProvider(nestedPath);
        var cli = provider.GetRequiredService<TaskTrackerCli>();

        var init = await RunAsync(cli, "storage", "init");

        init.ExitCode.Should().Be(0);
        init.Output.Should().Contain("[SUCCESS] Storage file created at");
        File.Exists(nestedPath).Should().BeTrue();
        Directory.Exists(Path.GetDirectoryName(nestedPath)).Should().BeTrue();
        (await File.ReadAllTextAsync(nestedPath)).Should().Be("[]");

        var info = await RunAsync(cli, "storage", "info");

        info.ExitCode.Should().Be(0);
        info.Output.Should().Contain("Exists: yes");
        info.Output.Should().Contain("Size: 2 bytes");
    }

    [Fact]
    public async Task StorageInit_WhenFileExists_DoesNotOverwrite()
    {
        using var provider = BuildProvider();
        var cli = provider.GetRequiredService<TaskTrackerCli>();

        var first = await RunAsync(cli, "add", "Persisted task");
        first.ExitCode.Should().Be(0);

        var before = await File.ReadAllTextAsync(FilePath);

        var init = await RunAsync(cli, "storage", "init");

        init.ExitCode.Should().Be(0);
        init.Output.Should().Contain("[SUCCESS] Storage file already exists at");
        (await File.ReadAllTextAsync(FilePath)).Should().Be(before);
    }

    [Fact]
    public async Task StoragePath_WithRelativeConfiguration_ReturnsAbsolutePath()
    {
        var relativePath = Path.Combine(
            Path.GetFileName(_directory),
            "tasks.json");

        using var provider = BuildProvider(relativePath);
        var cli = provider.GetRequiredService<TaskTrackerCli>();

        var result = await RunAsync(cli, "storage", "path");

        result.ExitCode.Should().Be(0);
        Path.IsPathRooted(result.Output.Trim()).Should().BeTrue();
        result.Output.Trim().Should().Be(Path.GetFullPath(relativePath));
    }

    private sealed record InvocationResult(
        int ExitCode,
        string Output,
        string Error);
}
