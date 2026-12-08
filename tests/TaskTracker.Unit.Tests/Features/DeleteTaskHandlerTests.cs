using AwesomeAssertions;

using ErrorOr;

using Microsoft.Extensions.Logging.Abstractions;

using TaskTracker.Application.Domain.Entities;
using TaskTracker.Application.Domain.Enums;
using TaskTracker.Application.Features.DeleteTask;
using TaskTracker.Unit.Tests.Fakes;

using Xunit;

namespace TaskTracker.Unit.Tests.Features;

public sealed class DeleteTaskHandlerTests
{
    private readonly InMemoryTaskItemRepository _repository = new();

    private DeleteTaskHandler CreateHandler()
    {
        return new DeleteTaskHandler(
            _repository,
            NullLogger<DeleteTaskHandler>.Instance);
    }

    private async Task<TaskItem> SeedTaskAsync()
    {
        var result = await _repository.AddAsync(new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = "Task to delete",
            Status = TaskItemStatus.NotStarted
        });

        return result.Value;
    }

    [Fact]
    public async Task HandleAsync_WithExistingTask_DeletesTask()
    {
        var task = await SeedTaskAsync();

        var result = await CreateHandler().HandleAsync(
            new DeleteTaskRequest(task.Id));

        result.IsError.Should().BeFalse();
        _repository.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task HandleAsync_WithUnknownTask_ReturnsNotFound()
    {
        var result = await CreateHandler().HandleAsync(
            new DeleteTaskRequest(Guid.NewGuid()));

        result.IsError.Should().BeTrue();
        result.FirstError.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task HandleAsync_WithEmptyId_ReturnsIdError()
    {
        var result = await CreateHandler().HandleAsync(
            new DeleteTaskRequest(Guid.Empty));

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should().Be("task_item.id.empty");
    }

    [Fact]
    public async Task HandleAsync_DeletingTwice_ReturnsNotFoundSecondTime()
    {
        var task = await SeedTaskAsync();
        var handler = CreateHandler();

        var first = await handler.HandleAsync(
            new DeleteTaskRequest(task.Id));

        var second = await handler.HandleAsync(
            new DeleteTaskRequest(task.Id));

        first.IsError.Should().BeFalse();
        second.IsError.Should().BeTrue();
        second.FirstError.Type.Should().Be(ErrorType.NotFound);
    }
}
