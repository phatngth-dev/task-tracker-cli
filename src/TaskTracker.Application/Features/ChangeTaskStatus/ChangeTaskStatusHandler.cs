using Microsoft.Extensions.Logging;

using TaskTracker.Application.Features.Shared;

namespace TaskTracker.Application.Features.ChangeTaskStatus;

public record ChangeTaskStatusRequest(
    Guid TaskId,
    TaskItemStatus NewStatus);

public sealed class ChangeTaskStatusHandler
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly ILogger<ChangeTaskStatusHandler> _logger;

    public ChangeTaskStatusHandler(
        ITaskItemRepository taskItemRepository,
        ILogger<ChangeTaskStatusHandler> logger)
    {
        _taskItemRepository = taskItemRepository;
        _logger = logger;
    }

    public Task<ErrorOr<TaskItem>> HandleAsync(
        ChangeTaskStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        return ValidateRequest(request)
            .ThenAsync(_ =>
                _taskItemRepository.GetByIdAsync(
                    request.TaskId,
                    cancellationToken))
            .FailIf(
                taskItem => taskItem.Status == request.NewStatus,
                _ => TaskItemConstants.Status.UnChanged.Error)
            .Then(taskItem =>
            {
                taskItem.Status = request.NewStatus;
                taskItem.UpdatedAt = DateTime.UtcNow;

                return taskItem;
            })
            .ThenAsync(async taskItem =>
            {
                var updateResult = await _taskItemRepository.UpdateAsync(
                    taskItem,
                    cancellationToken);

                return updateResult.Then(_ => taskItem);
            })
            .ThenDo(taskItem =>
                _logger.LogTaskStatusChangeSuccess(
                    taskItem.Id,
                    taskItem.Status))
            .ElseDo(errors =>
                _logger.LogTaskStatusChangeFailure(
                    string.Join(
                        "; ",
                        errors.Select(error => error.Description))));
    }

    // ================================================
    // VALIDATION
    // ================================================

    private static ErrorOr<Success> ValidateRequest(
        ChangeTaskStatusRequest request)
    {

        if (request.TaskId == Guid.Empty)
        {
            return TaskItemConstants.Id.Required.Error;
        }

        if (!Enum.IsDefined(request.NewStatus))
        {
            return TaskItemConstants.Status.InRange.Error;
        }

        return Result.Success;
    }
}
