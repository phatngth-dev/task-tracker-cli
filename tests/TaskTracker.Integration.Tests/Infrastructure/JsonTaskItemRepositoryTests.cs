using System.Text.Json;

using AwesomeAssertions;

using ErrorOr;

using TaskTracker.Application.Domain.Entities;
using TaskTracker.Application.Domain.Enums;
using TaskTracker.Application.Features.Shared;
using TaskTracker.Application.Infrastructure.Persistence;

using Xunit;

namespace TaskTracker.Integration.Tests.Infrastructure;

public sealed class JsonTaskItemRepositoryTests : IDisposable
{
    private readonly string _directory;

    public JsonTaskItemRepositoryTests()
    {
        _directory = Path.Combine(
            Path.GetTempPath(),
            "task-tracker-tests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_directory);
    }

    private string FilePath =>
        Path.Combine(_directory, "tasks.json");

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private JsonTaskItemRepository CreateRepository()
    {
        return new JsonTaskItemRepository(FilePath);
    }

    private static TaskItem CreateTask(
        string title = "Task",
        TaskItemStatus status = TaskItemStatus.NotStarted)
    {
        return new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = title,
            Description = $"{title} description",
            Status = status,
            CreatedAt = new DateTime(
                2026,
                1,
                1,
                0,
                0,
                0,
                DateTimeKind.Utc),
            UpdatedAt = new DateTime(
                2026,
                1,
                1,
                0,
                0,
                0,
                DateTimeKind.Utc)
        };
    }

    [Fact]
    public async Task AddAsync_PersistsTaskAndReloadsFromDisk()
    {
        var task = CreateTask("Persisted task");

        var addResult = await CreateRepository().AddAsync(task);

        addResult.IsError.Should().BeFalse();
        File.Exists(FilePath).Should().BeTrue();

        var reloaded = CreateRepository();
        var getResult = await reloaded.GetByIdAsync(addResult.Value.Id);

        getResult.IsError.Should().BeFalse();
        getResult.Value.Title.Should().Be("Persisted task");
        getResult.Value.Description.Should().Be("Persisted task description");
        getResult.Value.Status.Should().Be(TaskItemStatus.NotStarted);
        getResult.Value.CreatedAt.Should().Be(task.CreatedAt);
        getResult.Value.UpdatedAt.Should().Be(task.UpdatedAt);
    }

    [Fact]
    public async Task AddAsync_AssignsIdAndTimestampsWhenMissing()
    {
        var task = new TaskItem
        {
            Title = "Task without id"
        };

        var result = await CreateRepository().AddAsync(task);

        result.IsError.Should().BeFalse();
        result.Value.Id.Should().NotBeEmpty();
        result.Value.CreatedAt.Should().NotBe(default);
        result.Value.UpdatedAt.Should().NotBe(default);
    }

    [Fact]
    public async Task AddAsync_WithDuplicateId_ReturnsConflict()
    {
        var task = CreateTask();
        var repository = CreateRepository();

        var first = await repository.AddAsync(task);
        var second = await repository.AddAsync(task);

        first.IsError.Should().BeFalse();
        second.IsError.Should().BeTrue();
        second.FirstError.Type.Should().Be(ErrorType.Conflict);
    }

    [Fact]
    public async Task GetAllAsync_WithMissingFile_ReturnsEmptyList()
    {
        var result = await CreateRepository().GetAllAsync(TaskFilter.All);

        result.IsError.Should().BeFalse();
        result.Value.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAllAsync_WithEmptyFile_ReturnsEmptyList()
    {
        await File.WriteAllTextAsync(FilePath, string.Empty);

        var result = await CreateRepository().GetAllAsync(TaskFilter.All);

        result.IsError.Should().BeFalse();
        result.Value.Should().BeEmpty();
    }

    [Theory]
    [InlineData(TaskFilter.Todo, 1)]
    [InlineData(TaskFilter.InProgress, 1)]
    [InlineData(TaskFilter.Done, 1)]
    [InlineData(TaskFilter.NotDone, 2)]
    [InlineData(TaskFilter.All, 3)]
    public async Task GetAllAsync_AppliesFilter(
        TaskFilter filter,
        int expectedCount)
    {
        var repository = CreateRepository();

        await repository.AddAsync(
            CreateTask("Todo", TaskItemStatus.NotStarted));
        await repository.AddAsync(
            CreateTask("Active", TaskItemStatus.InProgress));
        await repository.AddAsync(
            CreateTask("Finished", TaskItemStatus.Completed));

        var result = await repository.GetAllAsync(filter);

        result.IsError.Should().BeFalse();
        result.Value.Should().HaveCount(expectedCount);
    }

    [Fact]
    public async Task UpdateAsync_PreservesCreatedAtAndPersistsChanges()
    {
        var repository = CreateRepository();
        var added = await repository.AddAsync(CreateTask("Original"));
        var task = added.Value;

        task.Title = "Updated";
        task.Description = "Updated description";
        task.UpdatedAt = task.UpdatedAt.AddMinutes(5);

        var updateResult = await repository.UpdateAsync(task);

        updateResult.IsError.Should().BeFalse();

        var reloaded = CreateRepository();
        var getResult = await reloaded.GetByIdAsync(task.Id);

        getResult.Value.Title.Should().Be("Updated");
        getResult.Value.Description.Should().Be("Updated description");
        getResult.Value.CreatedAt.Should().Be(task.CreatedAt);
        getResult.Value.UpdatedAt.Should().Be(task.UpdatedAt);
    }

    [Fact]
    public async Task UpdateAsync_WithUnknownTask_ReturnsNotFound()
    {
        var result = await CreateRepository().UpdateAsync(
            CreateTask("Unknown"));

        result.IsError.Should().BeTrue();
        result.FirstError.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task DeleteAsync_RemovesTaskFromDisk()
    {
        var repository = CreateRepository();
        var added = await repository.AddAsync(CreateTask());

        var deleteResult = await repository.DeleteAsync(added.Value.Id);

        deleteResult.IsError.Should().BeFalse();

        var reloaded = CreateRepository();
        var getResult = await reloaded.GetByIdAsync(added.Value.Id);

        getResult.IsError.Should().BeTrue();
        getResult.FirstError.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task DeleteAsync_WithUnknownId_ReturnsNotFound()
    {
        var result = await CreateRepository().DeleteAsync(Guid.NewGuid());

        result.IsError.Should().BeTrue();
        result.FirstError.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task GetAllAsync_WithMalformedJson_ThrowsJsonException()
    {
        await File.WriteAllTextAsync(FilePath, "{ this is not json");

        var repository = CreateRepository();

        await Assert.ThrowsAsync<JsonException>(
            () => repository.GetAllAsync(TaskFilter.All));
    }

    [Fact]
    public async Task GetAllAsync_WithDuplicateIds_ThrowsJsonException()
    {
        var id = Guid.NewGuid();

        var json =
            $$"""
            [
              {
                "id": "{{id}}",
                "title": "First",
                "description": "",
                "status": "NotStarted",
                "createdAt": "2026-01-01T00:00:00Z",
                "updatedAt": "2026-01-01T00:00:00Z"
              },
              {
                "id": "{{id}}",
                "title": "Second",
                "description": "",
                "status": "NotStarted",
                "createdAt": "2026-01-01T00:00:00Z",
                "updatedAt": "2026-01-01T00:00:00Z"
              }
            ]
            """;

        await File.WriteAllTextAsync(FilePath, json);

        var repository = CreateRepository();

        await Assert.ThrowsAsync<JsonException>(
            () => repository.GetAllAsync(TaskFilter.All));
    }

    [Fact]
    public async Task AddAsync_DoesNotLeaveTemporaryFileBehind()
    {
        await CreateRepository().AddAsync(CreateTask());

        File.Exists(FilePath + ".tmp").Should().BeFalse();
        Directory.GetFiles(_directory).Should().ContainSingle();
    }

    [Fact]
    public void Constructor_WithEmptyPath_Throws()
    {
        var act = () => new JsonTaskItemRepository("  ");

        act.Should().Throw<ArgumentException>();
    }
}
