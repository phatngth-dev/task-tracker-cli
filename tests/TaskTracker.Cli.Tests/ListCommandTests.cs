using AwesomeAssertions;

using Xunit;

namespace TaskTracker.Cli.Tests;

public sealed class ListCommandTests
{
    [Fact]
    public async Task List_WithNoTasks_PrintsEmptyMessage()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync("list");

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain("No tasks found.");
    }

    [Fact]
    public async Task List_WithTasks_PrintsTable()
    {
        var context = new CliTestContext();
        await context.RunAsync(
            "add",
            "Buy groceries",
            "--description",
            "Milk and eggs");

        var result = await context.RunAsync("list");

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain("ID");
        result.Output.Should().Contain("STATUS");
        result.Output.Should().Contain("Buy groceries");
        result.Output.Should().Contain("todo");
        result.Output.Should().Contain("Milk and eggs");
    }

    [Fact]
    public async Task List_WithInvalidFilter_ReturnsUsageError()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync("list", "archived");

        result.ExitCode.Should().Be(2);
        result.Error.Should().Contain("Invalid filter");
        result.Output.Should().BeEmpty();
    }

    [Fact]
    public async Task List_WithDoneFilter_ReturnsOnlyCompletedTasks()
    {
        var context = new CliTestContext();
        await context.RunAsync("add", "First task");
        await context.RunAsync("add", "Second task");

        var firstId = context.Repository.Items[0].Id;
        await context.RunAsync(
            "mark-done",
            firstId.ToString());

        var result = await context.RunAsync("list", "done");

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain("First task");
        result.Output.Should().NotContain("Second task");
        result.Output.Should().Contain("done");
    }

    [Fact]
    public async Task List_WithNotDoneFilter_ExcludesCompletedTasks()
    {
        var context = new CliTestContext();
        await context.RunAsync("add", "First task");
        await context.RunAsync("add", "Second task");

        await context.RunAsync(
            "mark-done",
            context.Repository.Items[0].Id.ToString());

        var result = await context.RunAsync("list", "not-done");

        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain("Second task");
        result.Output.Should().NotContain("First task");
    }
}
