using ErrorOr;

using System.Globalization;

using TaskTracker.Application.Common.Constants;
using TaskTracker.Application.Domain.Enums;
using TaskTracker.Application.Features.AddTask;
using TaskTracker.Application.Features.ChangeTaskStatus;
using TaskTracker.Application.Features.DeleteTask;
using TaskTracker.Application.Features.ListTask;
using TaskTracker.Application.Features.Shared;
using TaskTracker.Application.Features.UpdateTask;
using TaskTracker.Cli.Formatting;
using TaskTracker.Cli.Parsing;

namespace TaskTracker.Cli.Commands;

/// <summary>
/// Executes parsed CLI commands, renders the result and maps it to an exit code.
/// </summary>
public sealed class TaskCliCommandHandler
{
    private readonly AddTaskHandler _addTaskHandler;
    private readonly ListTaskHandler _listTaskHandler;
    private readonly UpdateTaskHandler _updateTaskHandler;
    private readonly DeleteTaskHandler _deleteTaskHandler;
    private readonly ChangeTaskStatusHandler _changeTaskStatusHandler;
    private readonly ITaskItemRepository _taskItemRepository;

    public TaskCliCommandHandler(
        AddTaskHandler addTaskHandler,
        ListTaskHandler listTaskHandler,
        UpdateTaskHandler updateTaskHandler,
        DeleteTaskHandler deleteTaskHandler,
        ChangeTaskStatusHandler changeTaskStatusHandler,
        ITaskItemRepository taskItemRepository)
    {
        _addTaskHandler = addTaskHandler;
        _listTaskHandler = listTaskHandler;
        _updateTaskHandler = updateTaskHandler;
        _deleteTaskHandler = deleteTaskHandler;
        _changeTaskStatusHandler = changeTaskStatusHandler;
        _taskItemRepository = taskItemRepository;
    }

    // ================================================
    // ADD
    // ================================================

    public async Task<int> AddAsync(
        string title,
        string? description,
        TextWriter output,
        TextWriter error,
        CancellationToken cancellationToken = default)
    {
        var result = await _addTaskHandler.Handle(
            new AddTaskRequest
            {
                Title = title,
                Description = description ?? string.Empty
            },
            cancellationToken);

        return result.Match(
            task =>
            {
                WriteSuccess(
                    output,
                    TaskItemConstants.Messages.TaskAdded,
                    task.Id);

                return ExitCodes.Success;
            },
            errors => WriteErrors(errors, error));
    }

    // ================================================
    // LIST
    // ================================================

    public async Task<int> ListAsync(
        string? filterValue,
        TextWriter output,
        TextWriter error,
        CancellationToken cancellationToken = default)
    {
        if (!TaskFilterParser.TryParse(filterValue, out var filter))
        {
            WriteUsageError(
                error,
                TaskItemConstants.Messages.InvalidFilter,
                filterValue);

            return ExitCodes.Usage;
        }

        var result = await _listTaskHandler.HandleAsync(
            new ListTaskRequest(filter),
            cancellationToken);

        return result.Match(
            tasks =>
            {
                TaskItemFormatter.WriteTable(tasks, output);
                return ExitCodes.Success;
            },
            errors => WriteErrors(errors, error));
    }

    // ================================================
    // UPDATE
    // ================================================

    public async Task<int> UpdateAsync(
        string? idValue,
        string? title,
        string? description,
        TextWriter output,
        TextWriter error,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseTaskId(idValue, out var taskId))
        {
            WriteUsageError(
                error,
                TaskItemConstants.Messages.InvalidTaskId,
                idValue);

            return ExitCodes.Usage;
        }

        if (title is null && description is null)
        {
            WriteUsageError(
                error,
                TaskItemConstants.Messages.UpdateRequiresField);

            return ExitCodes.Usage;
        }

        var existingResult =
            await _taskItemRepository.GetByIdAsync(
                taskId,
                cancellationToken);

        if (existingResult.IsError)
        {
            return WriteErrors(existingResult.Errors, error);
        }

        var existing = existingResult.Value;

        var result = await _updateTaskHandler.HandleAsync(
            new UpdateTaskRequest(
                taskId,
                title ?? existing.Title,
                description ?? existing.Description),
            cancellationToken);

        return result.Match(
            task =>
            {
                WriteSuccess(
                    output,
                    TaskItemConstants.Messages.TaskUpdated,
                    task.Id);

                return ExitCodes.Success;
            },
            errors => WriteErrors(errors, error));
    }

    // ================================================
    // DELETE
    // ================================================

    public async Task<int> DeleteAsync(
        string? idValue,
        TextWriter output,
        TextWriter error,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseTaskId(idValue, out var taskId))
        {
            WriteUsageError(
                error,
                TaskItemConstants.Messages.InvalidTaskId,
                idValue);

            return ExitCodes.Usage;
        }

        var result = await _deleteTaskHandler.HandleAsync(
            new DeleteTaskRequest(taskId),
            cancellationToken);

        return result.Match(
            _ =>
            {
                WriteSuccess(
                    output,
                    TaskItemConstants.Messages.TaskDeleted,
                    taskId);

                return ExitCodes.Success;
            },
            errors => WriteErrors(errors, error));
    }

    // ================================================
    // CHANGE STATUS
    // ================================================

    public async Task<int> ChangeStatusAsync(
        string? idValue,
        TaskItemStatus newStatus,
        TextWriter output,
        TextWriter error,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseTaskId(idValue, out var taskId))
        {
            WriteUsageError(
                error,
                TaskItemConstants.Messages.InvalidTaskId,
                idValue);

            return ExitCodes.Usage;
        }

        var result = await _changeTaskStatusHandler.HandleAsync(
            new ChangeTaskStatusRequest(taskId, newStatus),
            cancellationToken);

        return result.Match(
            task =>
            {
                WriteSuccess(
                    output,
                    TaskItemConstants.Messages.TaskMarkedAs,
                    task.Id,
                    TaskItemFormatter.ToDisplayName(task.Status));

                return ExitCodes.Success;
            },
            errors => WriteErrors(errors, error));
    }

    // ================================================
    // STORAGE
    // ================================================

    public int ShowStorageInfo(TextWriter output)
    {
        var path = _taskItemRepository.FilePath;
        var exists = File.Exists(path);
        var directory = Path.GetDirectoryName(path) ?? string.Empty;
        var fileName = Path.GetFileName(path);

        output.WriteLine(TaskItemConstants.Messages.Format(
            ExitCodes.Success,
            TaskItemConstants.Messages.StorageFile,
            path));

        WriteDetail(
            output,
            TaskItemConstants.Messages.StorageDirectory,
            directory);

        WriteDetail(
            output,
            TaskItemConstants.Messages.StorageFileName,
            fileName);

        WriteDetail(
            output,
            TaskItemConstants.Messages.StorageExists,
            exists
                ? TaskItemConstants.Messages.Yes
                : TaskItemConstants.Messages.No);

        if (!exists)
        {
            output.WriteLine(
                TaskItemConstants.Messages.StorageNotCreated);

            return ExitCodes.Success;
        }

        var fileInfo = new FileInfo(path);

        WriteDetail(
            output,
            TaskItemConstants.Messages.StorageSize,
            fileInfo.Length);

        WriteDetail(
            output,
            TaskItemConstants.Messages.StorageLastModified,
            fileInfo.LastWriteTimeUtc.ToString(
                "yyyy-MM-dd HH:mm:ss",
                CultureInfo.InvariantCulture));

        return ExitCodes.Success;
    }

    public int ShowStoragePath(TextWriter output)
    {
        // Raw path only, so the output is easy to consume in scripts on any OS.
        output.WriteLine(_taskItemRepository.FilePath);
        return ExitCodes.Success;
    }

    public async Task<int> InitStorageAsync(
        TextWriter output,
        CancellationToken cancellationToken = default)
    {
        var path = _taskItemRepository.FilePath;
        var directory = Path.GetDirectoryName(path);

        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        if (File.Exists(path))
        {
            WriteSuccess(
                output,
                TaskItemConstants.Messages.StorageAlreadyExists,
                path);

            return ExitCodes.Success;
        }

        await File.WriteAllTextAsync(
            path,
            "[]",
            cancellationToken);

        WriteSuccess(
            output,
            TaskItemConstants.Messages.StorageInitialized,
            path);

        return ExitCodes.Success;
    }

    // ================================================
    // HELPERS
    // ================================================

    private static void WriteDetail(
        TextWriter output,
        string template,
        object? value)
    {
        output.WriteLine(string.Format(
            CultureInfo.InvariantCulture,
            template,
            value));
    }

    private static bool TryParseTaskId(
        string? value,
        out Guid taskId)
    {
        return Guid.TryParse(value, out taskId);
    }

    private static void WriteSuccess(
        TextWriter output,
        string template,
        params object?[] arguments)
    {
        output.WriteLine(TaskItemConstants.Messages.Format(
            ExitCodes.Success,
            template,
            arguments));
    }

    private static int WriteErrors(
        IEnumerable<Error> errors,
        TextWriter error)
    {
        foreach (var current in errors)
        {
            error.WriteLine(TaskItemConstants.Messages.Format(
                ExitCodes.Failure,
                TaskItemConstants.Messages.Error,
                current.Description));
        }

        return ExitCodes.Failure;
    }

    private static void WriteUsageError(
        TextWriter error,
        string template,
        params object?[] arguments)
    {
        error.WriteLine(TaskItemConstants.Messages.Format(
            ExitCodes.Usage,
            template,
            arguments));
    }
}
