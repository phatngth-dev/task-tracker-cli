using AwesomeAssertions;

using Xunit;

namespace TaskTracker.Cli.Tests;

public sealed class AddCommandTests
{
    [Fact]
    public async Task Add_WithValidTitle_AddsTaskAndReturnsSuccess()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync(
            "add",
            "Buy groceries",
            "--description",
            "Milk and eggs");

        result.ExitCode.Should().Be(0);
        result.Output.Should()
            .Contain("Task added successfully (ID:");
        result.Error.Should().BeEmpty();

        context.Repository.Items.Should().ContainSingle();

        var task = context.Repository.Items[0];
        task.Title.Should().Be("Buy groceries");
        task.Description.Should().Be("Milk and eggs");
    }

    [Fact]
    public async Task Add_WithDuplicateTitle_ReturnsFailure()
    {
        var context = new CliTestContext();

        var first = await context.RunAsync("add", "Buy groceries");
        var second = await context.RunAsync("add", "buy GROCERIES");

        first.ExitCode.Should().Be(0);
        second.ExitCode.Should().Be(1);
        second.Error.Should().Contain("already exists");
    }

    [Fact]
    public async Task Add_WithShortTitle_ReturnsFailure()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync("add", "ab");

        result.ExitCode.Should().Be(1);
        result.Error.Should().Contain("between 3 and 100");
        context.Repository.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Add_WithLongDescription_ReturnsFailure()
    {
        var context = new CliTestContext();

        var result = await context.RunAsync(
            "add",
            "Valid title",
            "--description",
            new string('d', 501));

        result.ExitCode.Should().Be(1);
        result.Error.Should().Contain("cannot exceed 500");
    }
}
