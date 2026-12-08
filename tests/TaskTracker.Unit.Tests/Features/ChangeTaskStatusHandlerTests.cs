using AwesomeAssertions;

using ErrorOr;

using Microsoft.Extensions.Logging.Abstractions;

using TaskTracker.Application.Domain.Entities;
using TaskTracker.Application.Domain.Enums;
using TaskTracker.Application.Features.ChangeTaskStatus;
using TaskTracker.Unit.Tests.Fakes;

using Xunit;

namespace TaskTracker.Unit.Tests.Features;

public sealed class ChangeTaskStatusHandlerTests
{
    private readonly InMemoryTaskItemRepository _repository = new();

    private ChangeTaskStatusHandler CreateHandler()
    {
        return new ChangeTaskStatusHandler(
            _repository,
            NullLogger<ChangeTaskStatusHandler>.Instance);
    }

    private async Task<TaskItem> SeedTaskAsync(
        TaskItemStatus status = TaskItemStatus.NotStarted)
    {
        var result = await _repository.AddAsync(new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = "Task to change",
            Status = status,
            CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });

        return result.Value;
    }

    [Fact]
    public async Task HandleAsync_WithNewStatus_ChangesStatus()
    {
        var task = await SeedTaskAsync();

        var result = await CreateHandler().HandleAsync(
            new ChangeTaskStatusRequest(
                task.Id,
                TaskItemStatus.InProgress));

        result.IsError.Should().BeFalse();
        result.Value.Status.Should().Be(TaskItemStatus.InProgress);

        var persisted = await _repository.GetByIdAsync(task.Id);
        persisted.Value.Status.Should().Be(TaskItemStatus.InProgress);
    }

    [Fact]
    public async Task HandleAsync_WithSameStatus_ReturnsConflict()
    {
        var task = await SeedTaskAsync(TaskItemStatus.InProgress);

        var result = await CreateHandler().HandleAsync(
            new ChangeTaskStatusRequest(
                task.Id,
                TaskItemStatus.InProgress));

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should()
            .Be("task_item.status.unchanged");
    }

    [Fact]
    public async Task HandleAsync_WithInvalidStatus_ReturnsValidationError()
    {
        var task = await SeedTaskAsync();

        var result = await CreateHandler().HandleAsync(
            new ChangeTaskStatusRequest(task.Id, (TaskItemStatus)999));

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should()
            .Be("task_item.status.invalid");
    }

    [Fact]
    public async Task HandleAsync_WithEmptyId_ReturnsIdError()
    {
        var result = await CreateHandler().HandleAsync(
            new ChangeTaskStatusRequest(
                Guid.Empty,
                TaskItemStatus.Completed));

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should().Be("task_item.id.empty");
    }

    [Fact]
    public async Task HandleAsync_WithUnknownTask_ReturnsNotFound()
    {
        var result = await CreateHandler().HandleAsync(
            new ChangeTaskStatusRequest(
                Guid.NewGuid(),
                TaskItemStatus.Completed));

        result.IsError.Should().BeTrue();
        result.FirstError.Type.Should().Be(ErrorType.NotFound);
    }
}
