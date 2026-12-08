using AwesomeAssertions;

using Xunit;

namespace TaskTracker.Cli.Tests;

public sealed class DeleteCommandTests
{
    [Fact]
    public async Task Delete_WithExistingTask_RemovesTask()
    {
        var context = new CliTestContext();
        await context.RunAsync("add", "Task to delete");
        var id = context.Repository.Items[0].Id;

        var result = await context.RunAsync("delete", id.ToString());

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain($"Task {id} deleted.");
        context.Repository.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Delete_WithUnknownId_ReturnsFailure()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync(
            "delete",
            Guid.NewGuid().ToString());

        result.ExitCode.Should().Be(1);
        result.Error.Should().Contain("was not found");
    }

    [Fact]
    public async Task Delete_WithMalformedId_ReturnsUsageError()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync("delete", "123");

        result.ExitCode.Should().Be(2);
        result.Error.Should().Contain("Invalid task ID");
    }
}
