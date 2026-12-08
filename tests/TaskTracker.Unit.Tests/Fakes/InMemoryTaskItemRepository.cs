using ErrorOr;

using TaskTracker.Application.Domain.Entities;
using TaskTracker.Application.Domain.Enums;
using TaskTracker.Application.Features.Shared;

namespace TaskTracker.Unit.Tests.Fakes;

/// <summary>
/// A synchronous in-memory implementation of <see cref="ITaskItemRepository"/>
/// used to test the application handlers without touching the file system.
/// </summary>
public sealed class InMemoryTaskItemRepository : ITaskItemRepository
{
    private readonly List<TaskItem> _items = [];

    public string FilePath => "(in-memory)";

    public IReadOnlyList<TaskItem> Items => _items;

    public Task<ErrorOr<TaskItem>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var item = _items.FirstOrDefault(x => x.Id == id);

        if (item is null)
        {
            ErrorOr<TaskItem> notFound = Error.NotFound(
                description: $"Task with ID '{id}' was not found.");

            return Task.FromResult(notFound);
        }

        return Task.FromResult<ErrorOr<TaskItem>>(Clone(item));
    }

    public Task<ErrorOr<List<TaskItem>>> GetAllAsync(
        TaskFilter filter,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<TaskItem> filtered = filter switch
        {
            TaskFilter.Todo => _items.Where(
                x => x.Status == TaskItemStatus.NotStarted),
            TaskFilter.InProgress => _items.Where(
                x => x.Status == TaskItemStatus.InProgress),
            TaskFilter.Done => _items.Where(
                x => x.Status == TaskItemStatus.Completed),
            TaskFilter.NotDone => _items.Where(
                x => x.Status != TaskItemStatus.Completed),
            _ => _items
        };

        return Task.FromResult<ErrorOr<List<TaskItem>>>(
            filtered.Select(Clone).ToList());
    }

    public Task<ErrorOr<List<TaskItem>>> GetByFilterAsync(
        TaskFilter filter,
        CancellationToken cancellationToken = default)
    {
        return GetAllAsync(filter, cancellationToken);
    }

    public Task<ErrorOr<TaskItem>> AddAsync(
        TaskItem taskItem,
        CancellationToken cancellationToken = default)
    {
        if (taskItem is null)
        {
            return Task.FromResult<ErrorOr<TaskItem>>(
                Error.Validation(description: "Task item cannot be null."));
        }

        if (string.IsNullOrWhiteSpace(taskItem.Title))
        {
            return Task.FromResult<ErrorOr<TaskItem>>(
                Error.Validation(description: "Task title cannot be empty."));
        }

        var stored = Clone(taskItem);

        if (stored.Id == Guid.Empty)
        {
            stored.Id = Guid.NewGuid();
        }

        if (_items.Any(x => x.Id == stored.Id))
        {
            return Task.FromResult<ErrorOr<TaskItem>>(
                Error.Conflict(
                    description:
                        $"Task with ID '{stored.Id}' already exists."));
        }

        if (stored.CreatedAt == default)
        {
            stored.CreatedAt = DateTime.UtcNow;
        }

        if (stored.UpdatedAt == default)
        {
            stored.UpdatedAt = stored.CreatedAt;
        }

        _items.Add(stored);

        return Task.FromResult<ErrorOr<TaskItem>>(Clone(stored));
    }

    public Task<ErrorOr<Updated>> UpdateAsync(
        TaskItem taskItem,
        CancellationToken cancellationToken = default)
    {
        if (taskItem is null || taskItem.Id == Guid.Empty)
        {
            return Task.FromResult<ErrorOr<Updated>>(
                Error.Validation(description: "Task ID cannot be empty."));
        }

        var index = _items.FindIndex(x => x.Id == taskItem.Id);

        if (index == -1)
        {
            return Task.FromResult<ErrorOr<Updated>>(
                Error.NotFound(
                    description:
                        $"Task with ID '{taskItem.Id}' was not found."));
        }

        var stored = Clone(taskItem);
        stored.CreatedAt = _items[index].CreatedAt;

        if (stored.UpdatedAt == default)
        {
            stored.UpdatedAt = DateTime.UtcNow;
        }

        _items[index] = stored;

        return Task.FromResult<ErrorOr<Updated>>(Result.Updated);
    }

    public Task<ErrorOr<Deleted>> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            return Task.FromResult<ErrorOr<Deleted>>(
                Error.Validation(description: "Task ID cannot be empty."));
        }

        var removed = _items.RemoveAll(x => x.Id == id);

        if (removed == 0)
        {
            return Task.FromResult<ErrorOr<Deleted>>(
                Error.NotFound(
                    description: $"Task with ID '{id}' was not found."));
        }

        return Task.FromResult<ErrorOr<Deleted>>(Result.Deleted);
    }

    private static TaskItem Clone(TaskItem taskItem)
    {
        return new TaskItem
        {
            Id = taskItem.Id,
            Title = taskItem.Title,
            Description = taskItem.Description,
            Status = taskItem.Status,
            CreatedAt = taskItem.CreatedAt,
            UpdatedAt = taskItem.UpdatedAt
        };
    }
}
