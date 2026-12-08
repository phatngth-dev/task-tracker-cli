using AwesomeAssertions;

using Xunit;

namespace TaskTracker.Cli.Tests;

public sealed class MessageLabelTests
{
    [Fact]
    public async Task AddSuccess_IsPrefixedWithSuccessLabel()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync("add", "Buy groceries");

        result.ExitCode.Should().Be(0);
        result.Output.Should().StartWith("[SUCCESS] ");
    }

    [Fact]
    public async Task ValidationFailure_IsPrefixedWithErrorLabel()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync("add", "ab");

        result.ExitCode.Should().Be(1);
        result.Error.Should().StartWith("[ERROR] ");
    }

    [Fact]
    public async Task InvalidFilter_IsPrefixedWithUsageLabel()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync("list", "archived");

        result.ExitCode.Should().Be(2);
        result.Error.Should().StartWith("[USAGE] ");
    }

    [Fact]
    public async Task InvalidTaskId_IsPrefixedWithUsageLabel()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync("delete", "not-a-guid");

        result.ExitCode.Should().Be(2);
        result.Error.Should().StartWith("[USAGE] ");
    }

    [Fact]
    public async Task EmptyList_IsPrefixedWithSuccessLabel()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync("list");

        result.ExitCode.Should().Be(0);
        result.Output.Should().StartWith("[SUCCESS] No tasks found.");
    }

    [Fact]
    public async Task UpdateSuccess_IsPrefixedWithSuccessLabel()
    {
        var context = new CliTestContext();
        await context.RunAsync("add", "Original title");
        var id = context.Repository.Items[0].Id;

        var result = await context.RunAsync(
            "update",
            id.ToString(),
            "--title",
            "Updated title");

        result.ExitCode.Should().Be(0);
        result.Output.Should().StartWith("[SUCCESS] ");
    }
}
