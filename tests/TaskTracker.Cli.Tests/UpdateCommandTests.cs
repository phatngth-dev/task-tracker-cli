using AwesomeAssertions;

using Xunit;

namespace TaskTracker.Cli.Tests;

public sealed class UpdateCommandTests
{
    [Fact]
    public async Task Update_WithNewTitleAndDescription_UpdatesTask()
    {
        var context = new CliTestContext();
        await context.RunAsync("add", "Original title", "--description", "Old");
        var id = context.Repository.Items[0].Id;

        var result = await context.RunAsync(
            "update",
            id.ToString(),
            "--title",
            "Updated title",
            "--description",
            "New description");

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain($"Task {id} updated.");

        var task = context.Repository.Items[0];
        task.Title.Should().Be("Updated title");
        task.Description.Should().Be("New description");
    }

    [Fact]
    public async Task Update_WithOnlyTitle_PreservesDescription()
    {
        var context = new CliTestContext();
        await context.RunAsync("add", "Original title", "--description", "Old");
        var id = context.Repository.Items[0].Id;

        var result = await context.RunAsync(
            "update",
            id.ToString(),
            "--title",
            "Updated title");

        result.ExitCode.Should().Be(0);
        context.Repository.Items[0].Description.Should().Be("Old");
    }

    [Fact]
    public async Task Update_WithoutOptions_ReturnsUsageError()
    {
        var context = new CliTestContext();
        await context.RunAsync("add", "Original title");
        var id = context.Repository.Items[0].Id;

        var result = await context.RunAsync(
            "update",
            id.ToString());

        result.ExitCode.Should().Be(2);
        result.Error.Should().Contain("at least one");
    }

    [Fact]
    public async Task Update_WithMalformedId_ReturnsUsageError()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync(
            "update",
            "not-a-guid",
            "--title",
            "Updated title");

        result.ExitCode.Should().Be(2);
        result.Error.Should().Contain("Invalid task ID");
    }

    [Fact]
    public async Task Update_WithUnknownId_ReturnsFailure()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync(
            "update",
            Guid.NewGuid().ToString(),
            "--title",
            "Updated title");

        result.ExitCode.Should().Be(1);
        result.Error.Should().Contain("was not found");
    }

    [Fact]
    public async Task Update_WithInvalidTitle_ReturnsFailure()
    {
        var context = new CliTestContext();
        await context.RunAsync("add", "Original title");
        var id = context.Repository.Items[0].Id;

        var result = await context.RunAsync(
            "update",
            id.ToString(),
            "--title",
            "ab");

        result.ExitCode.Should().Be(1);
        result.Error.Should().Contain("between 3 and 100");
    }
}
