using Microsoft.Extensions.Logging;

using TaskTracker.Application.Features.Shared;

namespace TaskTracker.Application.Features.UpdateTask;

public record UpdateTaskRequest(
    Guid TaskId,
    string Title,
    string Description);

public sealed class UpdateTaskHandler
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly ILogger<UpdateTaskHandler> _logger;
    private readonly TimeProvider _timeProvider;

    public UpdateTaskHandler(
        ITaskItemRepository taskItemRepository,
        ILogger<UpdateTaskHandler> logger,
        TimeProvider timeProvider)
    {
        _taskItemRepository = taskItemRepository;
        _logger = logger;
        _timeProvider = timeProvider;
    }

    public Task<ErrorOr<TaskItem>> HandleAsync(
        UpdateTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        return ValidateRequest(request)
            .ThenAsync(_ =>
                _taskItemRepository.GetByIdAsync(
                    request.TaskId,
                    cancellationToken))
            .Then(taskItem =>
            {
                taskItem.Title = request.Title.Trim();
                taskItem.Description = request.Description.Trim();
                taskItem.UpdatedAt = _timeProvider.GetUtcNow().UtcDateTime;

                return taskItem;
            })
            .ThenAsync(async taskItem =>
            {
                var updateResult =
                    await _taskItemRepository.UpdateAsync(
                        taskItem,
                        cancellationToken);

                return updateResult.Then(_ => taskItem);
            })
            .ThenDo(taskItem =>
                _logger.LogTaskUpdateSuccess(taskItem.Id))
            .ElseDo(errors =>
                _logger.LogTaskUpdateFailure(
                    request?.TaskId ?? Guid.Empty,
                    string.Join(
                        "; ",
                        errors.Select(error => error.Description))));
    }

    // ================================================
    // VALIDATION
    // ================================================

    private static ErrorOr<Success> ValidateRequest(
        UpdateTaskRequest request)
    {
        if (request is null)
        {
            return TaskItemConstants.Request.Required.Error;
        }

        if (request.TaskId == Guid.Empty)
        {
            return TaskItemConstants.Id.Required.Error;
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return TaskItemConstants.Title.Required.Error;
        }

        if (request.Title.Trim().Length <
                TaskItemConstants.Title.Length.Min ||
            request.Title.Trim().Length >
                TaskItemConstants.Title.Length.Max)
        {
            return TaskItemConstants.Title.Length.Error;
        }

        if (request.Description?.Length >
            TaskItemConstants.Description.Length.Max)
        {
            return TaskItemConstants.Description.Length.Error;
        }

        return Result.Success;
    }
}