using AwesomeAssertions;

using Xunit;

namespace TaskTracker.Cli.Tests;

public sealed class StorageCommandTests
{
    [Fact]
    public async Task StoragePath_WritesRepositoryPath()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync("storage", "path");

        result.ExitCode.Should().Be(0);
        result.Output.Trim().Should().Be(context.Repository.FilePath);
        result.Error.Should().BeEmpty();
    }

    [Fact]
    public async Task StorageWithoutSubcommand_ShowsInfo()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync("storage");

        result.ExitCode.Should().Be(0);
        result.Output.Should().StartWith("[SUCCESS] Storage file:");
        result.Output.Should().Contain("  File name: (in-memory)");
        result.Output.Should().Contain("  Exists: no");
        result.Output.Should().Contain("The storage file has not been created yet.");
    }

    [Fact]
    public async Task StorageInfo_WritesInfo()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync("storage", "info");

        result.ExitCode.Should().Be(0);
        result.Output.Should().StartWith("[SUCCESS] Storage file:");
        result.Output.Should().Contain("  Exists: no");
    }
}
