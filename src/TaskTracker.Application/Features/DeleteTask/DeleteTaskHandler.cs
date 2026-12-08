
using ErrorOr;
using Microsoft.Extensions.Logging;

using TaskTracker.Application.Features.Shared;

namespace TaskTracker.Application.Features.DeleteTask;

public record DeleteTaskRequest(Guid TaskId);

public sealed class DeleteTaskHandler
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly ILogger<DeleteTaskHandler> _logger;

    public DeleteTaskHandler(
        ITaskItemRepository taskItemRepository,
        ILogger<DeleteTaskHandler> logger)
    {
        _taskItemRepository = taskItemRepository;
        _logger = logger;
    }

    public Task<ErrorOr<Deleted>> HandleAsync(
        DeleteTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        return ValidateRequest(request)

            // 1. Retrieve existing task.
            .ThenAsync(_ =>
                _taskItemRepository.GetByIdAsync(
                    request.TaskId,
                    cancellationToken))

            // 2. Delete the task.
            .ThenAsync(async taskItem =>
            {
                var deleteResult =
                    await _taskItemRepository.DeleteAsync(
                        taskItem.Id,
                        cancellationToken);

                return deleteResult.Then(_ => Result.Deleted);
            })

            // 3. Log success.
            .ThenDo(_ =>
                _logger.LogTaskDeleteSuccess(request.TaskId))

            // 4. Log failure.
            .ElseDo(errors =>
                _logger.LogTaskDeleteFailure(
                    request.TaskId,
                    string.Join(
                        "; ",
                        errors.Select(error => error.Description))));
    }

    // ================================================
    // VALIDATION
    // ================================================

    private static ErrorOr<Success> ValidateRequest(
        DeleteTaskRequest request)
    {
        if (request.TaskId == Guid.Empty)
        {
            return TaskItemConstants.Id.Required.Error;
        }

        return Result.Success;
    }
}
