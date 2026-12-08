
using System.Text.Json;
using System.Text.Json.Serialization;

using TaskTracker.Application.Features.Shared;

namespace TaskTracker.Application.Infrastructure.Persistence;

public sealed class JsonTaskItemRepository : ITaskItemRepository
{
    public string FilePath { get; }

    private static readonly JsonSerializerOptions SerializerOptions =
        CreateSerializerOptions();

    private readonly SemaphoreSlim _semaphore = new(1, 1);

    // Null means the JSON file has not been loaded yet.
    private List<TaskItem>? _cache;

    public JsonTaskItemRepository(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException(
                "File path cannot be null or whitespace.",
                nameof(filePath));
        }

        FilePath = Path.GetFullPath(filePath);
    }

    // ==================================================
    // GET BY ID
    // ==================================================

    public async Task<ErrorOr<TaskItem>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            await EnsureLoadedAsync(cancellationToken);

            var taskItem = _cache!.FirstOrDefault(
                x => x.Id == id);

            if (taskItem is null)
            {
                return TaskItemConstants.Repository.NotFound(id);
            }

            return Clone(taskItem);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    // ==================================================
    // GET ALL
    // ==================================================

    public async Task<ErrorOr<List<TaskItem>>> GetAllAsync(
        TaskFilter filter,
        CancellationToken cancellationToken = default)
    {
        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            await EnsureLoadedAsync(cancellationToken);

            return ApplyFilter(_cache!, filter);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    // ==================================================
    // GET BY FILTER
    // ==================================================

    public async Task<ErrorOr<List<TaskItem>>> GetByFilterAsync(
        TaskFilter filter,
        CancellationToken cancellationToken = default)
    {
        return await GetAllAsync(filter, cancellationToken);
    }

    // ==================================================
    // ADD
    // ==================================================

    public async Task<ErrorOr<TaskItem>> AddAsync(
        TaskItem taskItem,
        CancellationToken cancellationToken = default)
    {
        if (taskItem is null)
        {
            return TaskItemConstants.Repository.TaskItemRequired;
        }

        if (string.IsNullOrWhiteSpace(taskItem.Title))
        {
            return TaskItemConstants.Repository.TitleRequired;
        }

        if (!Enum.IsDefined(taskItem.Status))
        {
            return TaskItemConstants.Repository.InvalidStatus;
        }

        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            await EnsureLoadedAsync(cancellationToken);

            var newTask = Clone(taskItem);

            if (newTask.Id == Guid.Empty)
            {
                newTask.Id = Guid.NewGuid();
            }

            if (_cache!.Any(x => x.Id == newTask.Id))
            {
                return TaskItemConstants.Repository.DuplicateId(
                    newTask.Id);
            }

            var now = DateTime.UtcNow;

            if (newTask.CreatedAt == default)
            {
                newTask.CreatedAt = now;
            }

            if (newTask.UpdatedAt == default)
            {
                newTask.UpdatedAt = newTask.CreatedAt;
            }

            var updatedItems = _cache!
                .Select(Clone)
                .ToList();

            updatedItems.Add(newTask);

            await SaveAsync(updatedItems, cancellationToken);

            return Clone(newTask);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    // ==================================================
    // UPDATE
    // ==================================================

    public async Task<ErrorOr<Updated>> UpdateAsync(
        TaskItem taskItem,
        CancellationToken cancellationToken = default)
    {
        if (taskItem is null)
        {
            return TaskItemConstants.Repository.TaskItemRequired;
        }

        if (taskItem.Id == Guid.Empty)
        {
            return TaskItemConstants.Repository.IdRequired;
        }

        if (string.IsNullOrWhiteSpace(taskItem.Title))
        {
            return TaskItemConstants.Repository.TitleRequired;
        }

        if (!Enum.IsDefined(taskItem.Status))
        {
            return TaskItemConstants.Repository.InvalidStatus;
        }

        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            await EnsureLoadedAsync(cancellationToken);

            var existingIndex = _cache!.FindIndex(
                x => x.Id == taskItem.Id);

            if (existingIndex == -1)
            {
                return TaskItemConstants.Repository.NotFound(
                    taskItem.Id);
            }

            var updatedTask = Clone(taskItem);

            // Preserve the original creation timestamp.
            updatedTask.CreatedAt =
                _cache[existingIndex].CreatedAt;

            // Keep the caller-supplied modification timestamp when present;
            // otherwise stamp the update now.
            if (updatedTask.UpdatedAt == default)
            {
                updatedTask.UpdatedAt = DateTime.UtcNow;
            }

            var updatedItems = _cache
                .Select(Clone)
                .ToList();

            updatedItems[existingIndex] = updatedTask;

            await SaveAsync(updatedItems, cancellationToken);

            return Result.Updated;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    // ==================================================
    // DELETE
    // ==================================================

    public async Task<ErrorOr<Deleted>> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
        {
            return TaskItemConstants.Repository.IdRequired;
        }

        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            await EnsureLoadedAsync(cancellationToken);

            var exists = _cache!.Any(
                x => x.Id == id);

            if (!exists)
            {
                return TaskItemConstants.Repository.NotFound(id);
            }

            var updatedItems = _cache!
                .Where(x => x.Id != id)
                .Select(Clone)
                .ToList();

            await SaveAsync(updatedItems, cancellationToken);

            return Result.Deleted;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    // ==================================================
    // LOAD JSON INTO MEMORY
    // ==================================================

    private async Task EnsureLoadedAsync(
        CancellationToken cancellationToken)
    {
        // Already loaded: use the in-memory cache.
        if (_cache is not null)
        {
            return;
        }

        var directory = Path.GetDirectoryName(FilePath);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        if (!File.Exists(FilePath))
        {
            _cache = new List<TaskItem>();
            return;
        }

        // An empty file is a valid empty task list.
        if (new FileInfo(FilePath).Length == 0)
        {
            _cache = new List<TaskItem>();
            return;
        }

        await using var stream = new FileStream(
            FilePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 4096,
            useAsync: true);

        var items =
            await JsonSerializer.DeserializeAsync<List<TaskItem>>(
                stream,
                SerializerOptions,
                cancellationToken);

        _cache = items ?? new List<TaskItem>();

        // Validate loaded data.
        if (_cache.Any(x => x is null))
        {
            throw new JsonException(
                TaskItemConstants.Storage.NullTaskItem);
        }

        if (_cache.Any(x => x.Id == Guid.Empty))
        {
            throw new JsonException(
                TaskItemConstants.Storage.EmptyTaskId);
        }

        if (_cache.GroupBy(x => x.Id).Any(g => g.Count() > 1))
        {
            throw new JsonException(
                TaskItemConstants.Storage.DuplicateTaskIds);
        }
    }

    // ==================================================
    // SAVE JSON TO DISK
    // ==================================================

    private async Task SaveAsync(
        List<TaskItem> items,
        CancellationToken cancellationToken)
    {
        var tempPath = FilePath + ".tmp";

        try
        {
            await using (var stream = new FileStream(
                tempPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                useAsync: true))
            {
                await JsonSerializer.SerializeAsync(
                    stream,
                    items,
                    SerializerOptions,
                    cancellationToken);

                await stream.FlushAsync(cancellationToken);
            }

            // Replace the original file after successful serialization.
            File.Move(
                tempPath,
                FilePath,
                overwrite: true);

            // Update memory only after persistence succeeds.
            _cache = items;
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    // ==================================================
    // APPLY FILTER
    // ==================================================

    private static List<TaskItem> ApplyFilter(
        IEnumerable<TaskItem> items,
        TaskFilter filter)
    {
        var filteredItems = filter switch
        {
            TaskFilter.All => items,

            TaskFilter.Todo => items.Where(
                x => x.Status == TaskItemStatus.NotStarted),

            TaskFilter.InProgress => items.Where(
                x => x.Status == TaskItemStatus.InProgress),

            TaskFilter.Done => items.Where(
                x => x.Status == TaskItemStatus.Completed),

            TaskFilter.NotDone => items.Where(
                x => x.Status != TaskItemStatus.Completed),

            _ => Enumerable.Empty<TaskItem>()
        };

        return filteredItems
            .Select(Clone)
            .ToList();
    }

    // ==================================================
    // CLONE TASK ITEM
    // ==================================================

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

    // ==================================================
    // JSON CONFIGURATION
    // ==================================================

    private static JsonSerializerOptions CreateSerializerOptions()
    {
        return new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition =
                JsonIgnoreCondition.WhenWritingNull,

            // Persist enums as strings.
            Converters =
            {
                new JsonStringEnumConverter()
            }
        };
    }
}
