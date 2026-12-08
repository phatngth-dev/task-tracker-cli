using AwesomeAssertions;

using TaskTracker.Application.Features.Shared;
using TaskTracker.Cli.Parsing;

using Xunit;

namespace TaskTracker.Cli.Tests;

public sealed class TaskFilterParserTests
{
    [Theory]
    [InlineData(null, TaskFilter.All)]
    [InlineData("", TaskFilter.All)]
    [InlineData("all", TaskFilter.All)]
    [InlineData("ALL", TaskFilter.All)]
    [InlineData("todo", TaskFilter.Todo)]
    [InlineData("Todo", TaskFilter.Todo)]
    [InlineData("in-progress", TaskFilter.InProgress)]
    [InlineData("IN-PROGRESS", TaskFilter.InProgress)]
    [InlineData("inprogress", TaskFilter.InProgress)]
    [InlineData("done", TaskFilter.Done)]
    [InlineData("not-done", TaskFilter.NotDone)]
    [InlineData("notdone", TaskFilter.NotDone)]
    [InlineData("  done  ", TaskFilter.Done)]
    public void TryParse_WithKnownValue_ReturnsTrue(
        string? value,
        TaskFilter expected)
    {
        var parsed = TaskFilterParser.TryParse(value, out var filter);

        parsed.Should().BeTrue();
        filter.Should().Be(expected);
    }

    [Theory]
    [InlineData("archived")]
    [InlineData("completed")]
    [InlineData("in progress")]
    public void TryParse_WithUnknownValue_ReturnsFalse(string value)
    {
        var parsed = TaskFilterParser.TryParse(value, out _);

        parsed.Should().BeFalse();
    }

    [Theory]
    [InlineData(TaskFilter.All, "all")]
    [InlineData(TaskFilter.Todo, "todo")]
    [InlineData(TaskFilter.InProgress, "in-progress")]
    [InlineData(TaskFilter.Done, "done")]
    [InlineData(TaskFilter.NotDone, "not-done")]
    public void ToDisplayName_ReturnsCliName(
        TaskFilter filter,
        string expected)
    {
        TaskFilterParser.ToDisplayName(filter).Should().Be(expected);
    }
}
