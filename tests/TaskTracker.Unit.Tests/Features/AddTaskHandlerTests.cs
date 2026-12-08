using AwesomeAssertions;

using Microsoft.Extensions.Logging.Abstractions;

using TaskTracker.Application.Common.Constants;
using TaskTracker.Application.Domain.Entities;
using TaskTracker.Application.Domain.Enums;
using TaskTracker.Application.Features.AddTask;
using TaskTracker.Unit.Tests.Fakes;

using Xunit;

namespace TaskTracker.Unit.Tests.Features;

public sealed class AddTaskHandlerTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    private readonly InMemoryTaskItemRepository _repository = new();
    private readonly TestTimeProvider _timeProvider = new(Now);

    private AddTaskHandler CreateHandler()
    {
        return new AddTaskHandler(
            _repository,
            NullLogger<AddTaskHandler>.Instance,
            _timeProvider);
    }

    [Fact]
    public async Task Handle_WithValidRequest_CreatesAndPersistsTask()
    {
        var result = await CreateHandler().Handle(
            new AddTaskRequest
            {
                Title = "  Buy groceries  ",
                Description = "  Milk and eggs  "
            });

        result.IsError.Should().BeFalse();

        var task = result.Value;
        task.Id.Should().NotBeEmpty();
        task.Title.Should().Be("Buy groceries");
        task.Description.Should().Be("Milk and eggs");
        task.Status.Should().Be(TaskItemStatus.NotStarted);
        task.CreatedAt.Should().Be(Now.UtcDateTime);
        task.UpdatedAt.Should().Be(Now.UtcDateTime);

        _repository.Items.Should().ContainSingle()
            .Which.Id.Should().Be(task.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_WithMissingTitle_ReturnsRequiredError(
        string title)
    {
        var result = await CreateHandler().Handle(
            new AddTaskRequest { Title = title });

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should()
            .Be("task_item.title.empty");
        _repository.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WithShortTitle_ReturnsLengthError()
    {
        var result = await CreateHandler().Handle(
            new AddTaskRequest { Title = "ab" });

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should()
            .Be("task_item.title.length");
    }

    [Fact]
    public async Task Handle_WithTooLongTitle_ReturnsLengthError()
    {
        var result = await CreateHandler().Handle(
            new AddTaskRequest
            {
                Title = new string('a', TaskItemConstants.Title.Length.Max + 1)
            });

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should()
            .Be("task_item.title.length");
    }

    [Fact]
    public async Task Handle_WithTooLongDescription_ReturnsLengthError()
    {
        var result = await CreateHandler().Handle(
            new AddTaskRequest
            {
                Title = "Valid title",
                Description = new string(
                    'd',
                    TaskItemConstants.Description.Length.Max + 1)
            });

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should()
            .Be("task_item.description.length");
    }

    [Fact]
    public async Task Handle_WithDuplicateTitleIgnoringCase_ReturnsConflict()
    {
        var handler = CreateHandler();

        var first = await handler.Handle(
            new AddTaskRequest { Title = "Buy groceries" });

        first.IsError.Should().BeFalse();

        var second = await handler.Handle(
            new AddTaskRequest { Title = "  buy GROCERIES  " });

        second.IsError.Should().BeTrue();
        second.FirstError.Code.Should()
            .Be("task_item.title.duplicate");
        _repository.Items.Should().ContainSingle();
    }

    [Fact]
    public async Task Handle_WithAllWhitespaceDescription_StoresEmptyString()
    {
        var result = await CreateHandler().Handle(
            new AddTaskRequest
            {
                Title = "Valid title",
                Description = "   "
            });

        result.IsError.Should().BeFalse();
        result.Value.Description.Should().BeEmpty();
    }

    [Fact]
    public async Task ValidateRequest_WithValidRequest_ReturnsSuccess()
    {
        var result = AddTaskHandler.ValidateRequest(
            new AddTaskRequest { Title = "A valid title" });

        result.IsError.Should().BeFalse();
    }
}
