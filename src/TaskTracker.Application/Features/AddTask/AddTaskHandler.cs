
using ErrorOr;
using Microsoft.Extensions.Logging;

using TaskTracker.Application.Features.Shared;

namespace TaskTracker.Application.Features.AddTask;

public sealed class AddTaskRequest
{
    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;
}

public sealed class AddTaskHandler
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly ILogger<AddTaskHandler> _logger;
    private readonly TimeProvider _timeProvider;

    public AddTaskHandler(
        ITaskItemRepository taskItemRepository,
        ILogger<AddTaskHandler> logger,
        TimeProvider timeProvider)
    {
        _taskItemRepository = taskItemRepository;
        _logger = logger;
        _timeProvider = timeProvider;
    }

    // ================================================
    // VALIDATION
    // ================================================

    public static ErrorOr<Success> ValidateRequest(
        AddTaskRequest request)
    {
        var title = request.Title?.Trim() ?? string.Empty;
        var description = request.Description?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(title))
        {
            return TaskItemConstants.Title.Required.Error;
        }

        if (title.Length < TaskItemConstants.Title.Length.Min ||
            title.Length > TaskItemConstants.Title.Length.Max)
        {
            return TaskItemConstants.Title.Length.Error;
        }

        if (description.Length >
            TaskItemConstants.Description.Length.Max)
        {
            return TaskItemConstants.Description.Length.Error;
        }

        return Result.Success;
    }

    // ================================================
    // HANDLE
    // ================================================

    public Task<ErrorOr<TaskItem>> Handle(
        AddTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        var title = request.Title?.Trim() ?? string.Empty;
        var description = request.Description?.Trim() ?? string.Empty;

        return ValidateRequest(request)
            .ThenAsync(_ =>
                _taskItemRepository.GetAllAsync(
                    TaskFilter.All,
                    cancellationToken))
            .FailIf(
                tasks => tasks.Any(task =>
                    string.Equals(
                        task.Title.Trim(),
                        title,
                        StringComparison.OrdinalIgnoreCase)),
                _ => TaskItemConstants.Title.Unique.Error)
            .Then(_ => CreateTaskItem(title, description))
            .ThenAsync(taskItem =>
                _taskItemRepository.AddAsync(
                    taskItem,
                    cancellationToken))
            .ThenDo(taskItem =>
                _logger.LogTaskCreationSuccess(taskItem.Id, taskItem.Title))
            .ElseDo(errors =>
                _logger.LogTaskCreationFailure(string.Join("; ", errors.Select(error => $"{error.Code}: {error.Description}"))));
    }

    // ================================================
    // CREATE TASK ENTITY
    // ================================================

    private TaskItem CreateTaskItem(
        string title,
        string description)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        return new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = title,
            Description = description,
            Status = TaskItemStatus.NotStarted,
            CreatedAt = now,
            UpdatedAt = now
        };
    }
}
