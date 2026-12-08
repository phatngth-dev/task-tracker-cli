using AwesomeAssertions;

using Xunit;

namespace TaskTracker.Cli.Tests;

public sealed class HelpAndUsageTests
{
    [Fact]
    public async Task HelpCommand_PrintsUsage()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync("help");

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain("Usage:");
        result.Output.Should().Contain("task-cli add");
        result.Output.Should().Contain("TASKTRACKER_DATA_FILE");
    }

    [Fact]
    public async Task NoArguments_PrintsUsage()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync();

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain("Usage:");
    }

    [Fact]
    public async Task HelpOption_PrintsUsage()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync("--help");

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain("Usage:");
    }

    [Fact]
    public async Task MissingRequiredArgument_ReturnsNonZeroExitCode()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync("add");

        result.ExitCode.Should().NotBe(0);
        result.Error.Should().NotBeEmpty();
    }
}
