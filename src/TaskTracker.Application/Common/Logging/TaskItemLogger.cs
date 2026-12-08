using Microsoft.Extensions.Logging;

using TaskTracker.Application.Features.Shared;

namespace TaskTracker.Application.Common.Logging;

public static partial class TaskItemLogger
{
    [LoggerMessage(
        EventId = 1001,
        Level = LogLevel.Information,
        Message = "Task created successfully. TaskId: {TaskId}, Title: {Title}")]
    public static partial void LogTaskCreationSuccess(
        this ILogger logger,
        Guid taskId,
        string title);

    [LoggerMessage(
        EventId = 1002,
        Level = LogLevel.Warning,
        Message = "Task creation failed. Errors: {Errors}")]
    public static partial void LogTaskCreationFailure(
        this ILogger logger,
        string errors);

    [LoggerMessage(
        EventId = 1003,
        Level = LogLevel.Information,
        Message = "Task status changed successfully. TaskId: {TaskId}, NewStatus: {NewStatus}")]
    public static partial void LogTaskStatusChangeSuccess(
        this ILogger logger,
        Guid taskId,
        TaskItemStatus newStatus);

    [LoggerMessage(
        EventId = 1004,
        Level = LogLevel.Warning,
        Message = "Task status change failed. Errors: {Errors}")]
    public static partial void LogTaskStatusChangeFailure(
        this ILogger logger,
        string errors);

    [LoggerMessage(
        EventId = 1005,
        Level = LogLevel.Information,
        Message = "Task deleted successfully. TaskId: {TaskId}")]
    public static partial void LogTaskDeleteSuccess(
        this ILogger logger,
        Guid taskId);

    [LoggerMessage(
        EventId = 1006,
        Level = LogLevel.Warning,
        Message = "Task delete failed. TaskId: {TaskId}, Errors: {Errors}")]
    public static partial void LogTaskDeleteFailure(
        this ILogger logger,
        Guid taskId,
        string errors);

    [LoggerMessage(
        EventId = 1007,
        Level = LogLevel.Information,
        Message = "Task list retrieved successfully. Filter: {Filter}, Count: {Count}")]
    public static partial void LogTaskListSuccess(
        this ILogger logger,
        TaskFilter filter,
        int count);

    [LoggerMessage(
        EventId = 1008,
        Level = LogLevel.Warning,
        Message = "Task list retrieval failed. Filter: {Filter}, Errors: {Errors}")]
    public static partial void LogTaskListFailure(
        this ILogger logger,
        TaskFilter filter,
        string errors);

    [LoggerMessage(
        EventId = 1009,
        Level = LogLevel.Information,
        Message = "Task updated successfully. TaskId: {TaskId}")]
    public static partial void LogTaskUpdateSuccess(
        this ILogger logger,
        Guid taskId);

    [LoggerMessage(
        EventId = 1010,
        Level = LogLevel.Warning,
        Message = "Task update failed. TaskId: {TaskId}, Errors: {Errors}")]
    public static partial void LogTaskUpdateFailure(
        this ILogger logger,
        Guid taskId,
        string errors);
}