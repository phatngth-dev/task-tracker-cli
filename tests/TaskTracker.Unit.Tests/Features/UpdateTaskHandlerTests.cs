using AwesomeAssertions;

using ErrorOr;

using Microsoft.Extensions.Logging.Abstractions;

using TaskTracker.Application.Common.Constants;
using TaskTracker.Application.Domain.Entities;
using TaskTracker.Application.Domain.Enums;
using TaskTracker.Application.Features.Shared;
using TaskTracker.Application.Features.UpdateTask;
using TaskTracker.Unit.Tests.Fakes;

using Xunit;

namespace TaskTracker.Unit.Tests.Features;

public sealed class UpdateTaskHandlerTests
{
    private static readonly DateTimeOffset Created =
        new(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset Updated =
        new(2026, 1, 2, 9, 30, 0, TimeSpan.Zero);

    private readonly InMemoryTaskItemRepository _repository = new();
    private readonly TestTimeProvider _timeProvider = new(Updated);

    private UpdateTaskHandler CreateHandler()
    {
        return new UpdateTaskHandler(
            _repository,
            NullLogger<UpdateTaskHandler>.Instance,
            _timeProvider);
    }

    private async Task<TaskItem> SeedTaskAsync()
    {
        var result = await _repository.AddAsync(new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = "Original title",
            Description = "Original description",
            Status = TaskItemStatus.NotStarted,
            CreatedAt = Created.UtcDateTime,
            UpdatedAt = Created.UtcDateTime
        });

        return result.Value;
    }

    [Fact]
    public async Task HandleAsync_WithValidRequest_UpdatesTask()
    {
        var task = await SeedTaskAsync();

        var result = await CreateHandler().HandleAsync(
            new UpdateTaskRequest(
                task.Id,
                "  Updated title  ",
                "  Updated description  "));

        result.IsError.Should().BeFalse();
        result.Value.Title.Should().Be("Updated title");
        result.Value.Description.Should().Be("Updated description");
        result.Value.Status.Should().Be(TaskItemStatus.NotStarted);
        result.Value.CreatedAt.Should().Be(Created.UtcDateTime);
        result.Value.UpdatedAt.Should().Be(Updated.UtcDateTime);

        var persisted = await _repository.GetByIdAsync(task.Id);
        persisted.Value.Title.Should().Be("Updated title");
        persisted.Value.Description.Should().Be("Updated description");
    }

    [Fact]
    public async Task HandleAsync_WithUnknownTask_ReturnsNotFound()
    {
        var result = await CreateHandler().HandleAsync(
            new UpdateTaskRequest(Guid.NewGuid(), "Title", "Description"));

        result.IsError.Should().BeTrue();
        result.FirstError.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task HandleAsync_WithEmptyId_ReturnsIdError()
    {
        var result = await CreateHandler().HandleAsync(
            new UpdateTaskRequest(Guid.Empty, "Title", "Description"));

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should().Be("task_item.id.empty");
    }

    [Fact]
    public async Task HandleAsync_WithMissingTitle_ReturnsRequiredError()
    {
        var task = await SeedTaskAsync();

        var result = await CreateHandler().HandleAsync(
            new UpdateTaskRequest(task.Id, "   ", "Description"));

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should().Be("task_item.title.empty");
    }

    [Fact]
    public async Task HandleAsync_WithShortTitle_ReturnsLengthError()
    {
        var task = await SeedTaskAsync();

        var result = await CreateHandler().HandleAsync(
            new UpdateTaskRequest(task.Id, "ab", "Description"));

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should().Be("task_item.title.length");
    }

    [Fact]
    public async Task HandleAsync_WithTooLongDescription_ReturnsLengthError()
    {
        var task = await SeedTaskAsync();

        var result = await CreateHandler().HandleAsync(
            new UpdateTaskRequest(
                task.Id,
                "Valid title",
                new string('d', TaskItemConstants.Description.Length.Max + 1)));

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should()
            .Be("task_item.description.length");
    }
}
