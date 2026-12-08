using AwesomeAssertions;

using TaskTracker.Application.Common.Constants;

using Xunit;

namespace TaskTracker.Unit.Tests.Common;

public sealed class TaskItemConstantsTests
{
    [Theory]
    [InlineData(TaskItemConstants.CliStatusCodes.Success, "[SUCCESS]")]
    [InlineData(TaskItemConstants.CliStatusCodes.Failure, "[ERROR]")]
    [InlineData(TaskItemConstants.CliStatusCodes.Usage, "[USAGE]")]
    [InlineData(99, "[ERROR]")]
    public void Labels_ForStatusCode_ReturnsMatchingLabel(
        int statusCode,
        string expected)
    {
        TaskItemConstants.Labels.ForStatusCode(statusCode)
            .Should().Be(expected);
    }

    [Fact]
    public void Messages_Format_PrefixesMessageWithStatusCodeLabel()
    {
        var taskId = Guid.NewGuid();

        var message = TaskItemConstants.Messages.Format(
            TaskItemConstants.CliStatusCodes.Success,
            TaskItemConstants.Messages.TaskAdded,
            taskId);

        message.Should().StartWith("[SUCCESS] ");
        message.Should().Contain(taskId.ToString());
        message.Should().Contain("Task added successfully");
    }

    [Fact]
    public void Messages_Format_UsageLabelForUsageErrors()
    {
        var message = TaskItemConstants.Messages.Format(
            TaskItemConstants.CliStatusCodes.Usage,
            TaskItemConstants.Messages.InvalidFilter,
            "archived");

        message.Should().StartWith("[USAGE] ");
        message.Should().Contain("Invalid filter 'archived'");
    }

    [Fact]
    public void Messages_AllUserFacingTemplatesAreAvailable()
    {
        TaskItemConstants.Messages.TaskAdded.Should().NotBeNullOrWhiteSpace();
        TaskItemConstants.Messages.NoTasksFound.Should().NotBeNullOrWhiteSpace();
        TaskItemConstants.Messages.TaskUpdated.Should().NotBeNullOrWhiteSpace();
        TaskItemConstants.Messages.TaskDeleted.Should().NotBeNullOrWhiteSpace();
        TaskItemConstants.Messages.TaskMarkedAs.Should().NotBeNullOrWhiteSpace();
        TaskItemConstants.Messages.Error.Should().NotBeNullOrWhiteSpace();
        TaskItemConstants.Messages.InvalidFilter.Should().NotBeNullOrWhiteSpace();
        TaskItemConstants.Messages.InvalidTaskId.Should().NotBeNullOrWhiteSpace();
        TaskItemConstants.Messages.UpdateRequiresField
            .Should().NotBeNullOrWhiteSpace();
    }
}
