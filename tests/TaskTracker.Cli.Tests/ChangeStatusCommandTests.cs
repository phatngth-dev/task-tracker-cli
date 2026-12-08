using AwesomeAssertions;

using TaskTracker.Application.Domain.Entities;
using TaskTracker.Application.Domain.Enums;

using Xunit;

namespace TaskTracker.Cli.Tests;

public sealed class ChangeStatusCommandTests
{
    [Fact]
    public async Task MarkInProgress_ChangesStatus()
    {
        var context = new CliTestContext();
        await context.RunAsync("add", "A task");
        var id = context.Repository.Items[0].Id;

        var result = await context.RunAsync(
            "mark-in-progress",
            id.ToString());

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain($"Task {id} marked as in-progress.");
        context.Repository.Items[0].Status.Should()
            .Be(TaskItemStatus.InProgress);
    }

    [Fact]
    public async Task MarkDone_ChangesStatus()
    {
        var context = new CliTestContext();
        await context.RunAsync("add", "A task");
        var id = context.Repository.Items[0].Id;

        var result = await context.RunAsync("mark-done", id.ToString());

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain($"Task {id} marked as done.");
        context.Repository.Items[0].Status.Should()
            .Be(TaskItemStatus.Completed);
    }

    [Fact]
    public async Task MarkDone_Twice_ReturnsConflict()
    {
        var context = new CliTestContext();
        await context.RunAsync("add", "A task");
        var id = context.Repository.Items[0].Id;

        var first = await context.RunAsync("mark-done", id.ToString());
        var second = await context.RunAsync("mark-done", id.ToString());

        first.ExitCode.Should().Be(0);
        second.ExitCode.Should().Be(1);
        second.Error.Should().Contain("already has the requested status");
    }

    [Fact]
    public async Task MarkDone_WithMalformedId_ReturnsUsageError()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync("mark-done", "abc");

        result.ExitCode.Should().Be(2);
        result.Error.Should().Contain("Invalid task ID");
    }

    [Fact]
    public async Task MarkDone_WithUnknownId_ReturnsFailure()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync(
            "mark-done",
            Guid.NewGuid().ToString());

        result.ExitCode.Should().Be(1);
        result.Error.Should().Contain("was not found");
    }
}
