using AwesomeAssertions;

using TaskTracker.Application.Domain.Entities;
using TaskTracker.Cli.Formatting;
using TaskTracker.Application.Domain.Enums;

using Xunit;

namespace TaskTracker.Cli.Tests;

public sealed class TaskItemFormatterTests
{
    [Theory]
    [InlineData(TaskItemStatus.NotStarted, "todo")]
    [InlineData(TaskItemStatus.InProgress, "in-progress")]
    [InlineData(TaskItemStatus.Completed, "done")]
    public void ToDisplayName_ReturnsCliName(
        TaskItemStatus status,
        string expected)
    {
        TaskItemFormatter.ToDisplayName(status).Should().Be(expected);
    }

    [Fact]
    public void WriteTable_WithNoTasks_WritesEmptyMessage()
    {
        using var output = new StringWriter();

        TaskItemFormatter.WriteTable([], output);

        output.ToString().Trim().Should().Be("[SUCCESS] No tasks found.");
    }

    [Fact]
    public void WriteTable_WithTasks_WritesHeaderAndRows()
    {
        using var output = new StringWriter();
        var task = new TaskItem
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Title = "Buy groceries",
            Description = "Milk and eggs",
            Status = TaskItemStatus.InProgress,
            CreatedAt = new DateTime(
                2026,
                1,
                2,
                3,
                4,
                5,
                DateTimeKind.Utc),
            UpdatedAt = new DateTime(
                2026,
                1,
                2,
                3,
                4,
                5,
                DateTimeKind.Utc)
        };

        TaskItemFormatter.WriteTable([task], output);

        var text = output.ToString();
        text.Should().Contain("ID");
        text.Should().Contain("STATUS");
        text.Should().Contain("CREATED (UTC)");
        text.Should().Contain("UPDATED (UTC)");
        text.Should().Contain(task.Id.ToString());
        text.Should().Contain("in-progress");
        text.Should().Contain("2026-01-02 03:04:05");
        text.Should().Contain("Buy groceries");
        text.Should().Contain("Milk and eggs");
    }
}
