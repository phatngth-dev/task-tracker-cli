using AwesomeAssertions;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using TaskTracker.Application;
using TaskTracker.Application.Features.AddTask;
using TaskTracker.Application.Features.ChangeTaskStatus;
using TaskTracker.Application.Features.DeleteTask;
using TaskTracker.Application.Features.ListTask;
using TaskTracker.Application.Features.Shared;
using TaskTracker.Application.Features.UpdateTask;
using TaskTracker.Application.Infrastructure.Configuration;
using TaskTracker.Application.Infrastructure.Persistence;
using TaskTracker.Cli;
using TaskTracker.Cli.Commands;

using Xunit;

namespace TaskTracker.Integration.Tests.DependencyInjection;

public sealed class DependencyInjectionTests : IDisposable
{
    private readonly string _directory;

    public DependencyInjectionTests()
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

    private IConfiguration BuildConfiguration(string? dataFilePath = null)
    {
        var values = new Dictionary<string, string?>();

        if (dataFilePath is not null)
        {
            values[TaskTrackerStorage.DataFileEnvironmentVariable] =
                dataFilePath;
        }

        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }

    private ServiceProvider BuildProvider(IConfiguration configuration)
    {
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

    [Fact]
    public void AddApplication_RegistersCompleteApplicationGraph()
    {
        using var provider = BuildProvider(BuildConfiguration(FilePath));

        provider.GetRequiredService<AddTaskHandler>().Should().NotBeNull();
        provider.GetRequiredService<ListTaskHandler>().Should().NotBeNull();
        provider.GetRequiredService<UpdateTaskHandler>().Should().NotBeNull();
        provider.GetRequiredService<DeleteTaskHandler>().Should().NotBeNull();
        provider.GetRequiredService<ChangeTaskStatusHandler>()
            .Should().NotBeNull();
        provider.GetRequiredService<TaskCliCommandHandler>()
            .Should().NotBeNull();
        provider.GetRequiredService<TaskTrackerCli>().Should().NotBeNull();
    }

    [Fact]
    public void AddInfrastructure_UsesConfiguredDataFile()
    {
        using var provider = BuildProvider(BuildConfiguration(FilePath));

        var repository = provider
            .GetRequiredService<ITaskItemRepository>();

        repository.Should().BeOfType<JsonTaskItemRepository>();
        repository.FilePath.Should().Be(Path.GetFullPath(FilePath));
    }

    [Fact]
    public void AddApplication_RegistersTimeProviderAsSingleton()
    {
        using var provider = BuildProvider(BuildConfiguration(FilePath));

        var first = provider.GetRequiredService<TimeProvider>();
        var second = provider.GetRequiredService<TimeProvider>();

        first.Should().BeSameAs(second);
        first.Should().BeSameAs(TimeProvider.System);
    }

    [Fact]
    public void AddInfrastructure_IsSingleton()
    {
        using var provider = BuildProvider(BuildConfiguration(FilePath));

        var first = provider.GetRequiredService<ITaskItemRepository>();
        var second = provider.GetRequiredService<ITaskItemRepository>();

        first.Should().BeSameAs(second);
    }

    [Fact]
    public void GetDataFilePath_WithoutConfiguration_DefaultsToCurrentDirectory()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        var path = TaskTrackerStorage.GetDataFilePath(configuration);

        var expected = Path.GetFullPath(Path.Combine(
            Directory.GetCurrentDirectory(),
            TaskTrackerStorage.DefaultDataFileName));

        path.Should().Be(expected);
    }

    [Fact]
    public void GetDataFilePath_WithRelativePath_ResolvesAgainstCurrentDirectory()
    {
        var configuration = BuildConfiguration(
            Path.Combine("relative", "tasks.json"));

        var path = TaskTrackerStorage.GetDataFilePath(configuration);

        var expected = Path.GetFullPath(
            Path.Combine("relative", "tasks.json"));

        path.Should().Be(expected);
    }

    [Theory]
    [InlineData("~/tasks.json")]
    [InlineData("~\\tasks.json")]
    public void GetDataFilePath_WithHomePrefix_ExpandsToUserProfile(
        string configuredPath)
    {
        var configuration = BuildConfiguration(configuredPath);

        var path = TaskTrackerStorage.GetDataFilePath(configuration);

        var homeDirectory = Environment.GetFolderPath(
            Environment.SpecialFolder.UserProfile);

        path.Should().Be(Path.Combine(homeDirectory, "tasks.json"));
        Path.IsPathRooted(path).Should().BeTrue();
    }

    [Theory]
    [InlineData("~/nested/data/tasks.json")]
    [InlineData("~\\nested\\data\\tasks.json")]
    [InlineData("~/nested\\data/tasks.json")]
    public void GetDataFilePath_WithNestedHomePath_NormalisesSeparators(
        string configuredPath)
    {
        var configuration = BuildConfiguration(configuredPath);

        var path = TaskTrackerStorage.GetDataFilePath(configuration);

        var homeDirectory = Environment.GetFolderPath(
            Environment.SpecialFolder.UserProfile);

        path.Should().Be(Path.Combine(
            homeDirectory,
            "nested",
            "data",
            "tasks.json"));
    }

    [Fact]
    public void GetDataFilePath_WithAbsolutePath_ReturnsFullPath()
    {
        var configuration = BuildConfiguration(FilePath);

        var path = TaskTrackerStorage.GetDataFilePath(configuration);

        path.Should().Be(Path.GetFullPath(FilePath));
    }
}
