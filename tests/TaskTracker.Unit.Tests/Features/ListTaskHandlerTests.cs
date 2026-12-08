using AwesomeAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using TaskTracker.Application.Domain.Entities;
using TaskTracker.Application.Domain.Enums;
using TaskTracker.Application.Features.ListTask;
using TaskTracker.Application.Features.Shared;
using TaskTracker.Unit.Tests.Fakes;

using Xunit;

namespace TaskTracker.Unit.Tests.Features;

public sealed class ListTaskHandlerTests
{
    private readonly InMemoryTaskItemRepository _repository = new();

    private ListTaskHandler CreateHandler()
    {
        return new ListTaskHandler(
            _repository,
            NullLogger<ListTaskHandler>.Instance);
    }

    [Fact]
    public async Task HandleAsync_WithNoTasks_ReturnsEmptyList()
    {
        var result = await CreateHandler().HandleAsync(
            new ListTaskRequest(TaskFilter.All));

        result.IsError.Should().BeFalse();
        result.Value.Should().BeEmpty();
    }

    [Fact]
    public async Task HandleAsync_WithAllFilter_ReturnsEveryTask()
    {
        await SeedAsync();

        var result = await CreateHandler().HandleAsync(
            new ListTaskRequest(TaskFilter.All));

        result.IsError.Should().BeFalse();
        result.Value.Should().HaveCount(3);
    }

    [Theory]
    [InlineData(TaskFilter.Todo, 1)]
    [InlineData(TaskFilter.InProgress, 1)]
    [InlineData(TaskFilter.Done, 1)]
    [InlineData(TaskFilter.NotDone, 2)]
    public async Task HandleAsync_WithFilter_ReturnsMatchingTasks(
        TaskFilter filter,
        int expectedCount)
    {
        await SeedAsync();

        var result = await CreateHandler().HandleAsync(
            new ListTaskRequest(filter));

        result.IsError.Should().BeFalse();
        result.Value.Should().HaveCount(expectedCount);
    }

    [Fact]
    public async Task HandleAsync_WithInvalidFilter_ReturnsValidationError()
    {
        var result = await CreateHandler().HandleAsync(
            new ListTaskRequest((TaskFilter)999));

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should()
            .Be("task_item.filter.invalid");
    }

    private async Task SeedAsync()
    {
        await _repository.AddAsync(new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = "Todo task",
            Status = TaskItemStatus.NotStarted
        });

        await _repository.AddAsync(new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = "Active task",
            Status = TaskItemStatus.InProgress
        });

        await _repository.AddAsync(new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = "Finished task",
            Status = TaskItemStatus.Completed
        });
    }
}
