
using ErrorOr;

using Microsoft.Extensions.Logging;

using TaskTracker.Application.Features.Shared;

namespace TaskTracker.Application.Features.ListTask;

public record ListTaskRequest(TaskFilter Filter);

public sealed class ListTaskHandler
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly ILogger<ListTaskHandler> _logger;

    public ListTaskHandler(
        ITaskItemRepository taskItemRepository,
        ILogger<ListTaskHandler> logger)
    {
        _taskItemRepository = taskItemRepository;
        _logger = logger;
    }

    public Task<ErrorOr<List<TaskItem>>> HandleAsync(
        ListTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        return ValidateRequest(request)

            .ThenAsync(_ =>
                _taskItemRepository.GetAllAsync(
                      request.Filter,
                    cancellationToken))

            .ThenDo(tasks =>
                _logger.LogTaskListSuccess(
                    request.Filter,
                    tasks.Count))

            .ElseDo(errors =>
                _logger.LogTaskListFailure(
                    request.Filter,
                    string.Join(
                        "; ",
                        errors.Select(error => error.Description))));
    }

    // ================================================
    // VALIDATION
    // ================================================

    private static ErrorOr<Success> ValidateRequest(
        ListTaskRequest request)
    {
        if (!Enum.IsDefined(request.Filter))
        {
            return TaskItemConstants.Filter.InRange.Error;
        }

        return Result.Success;
    }
}