using System.Globalization;

namespace TaskTracker.Application.Common.Constants;

/// <summary>
/// Single source of truth for task validation errors, status-code labels and
/// user-facing CLI messages.
/// </summary>
public static class TaskItemConstants
{
    // ==================================================
    // STATUS-CODE LABELS
    // ==================================================

    public static class Labels
    {
        public const string Success = "[SUCCESS]";
        public const string Failure = "[ERROR]";
        public const string Usage = "[USAGE]";

        public static string ForStatusCode(int statusCode)
        {
            return statusCode switch
            {
                CliStatusCodes.Success => Success,
                CliStatusCodes.Failure => Failure,
                CliStatusCodes.Usage => Usage,
                _ => Failure
            };
        }
    }

    /// <summary>
    /// Process exit status codes shared by the CLI and the message formatter.
    /// </summary>
    public static class CliStatusCodes
    {
        public const int Success = 0;
        public const int Failure = 1;
        public const int Usage = 2;
    }

    // ==================================================
    // USER-FACING MESSAGES
    // ==================================================

    public static class Messages
    {
        public const string TaskAdded =
            "Task added successfully (ID: {0}).";

        public const string NoTasksFound =
            "No tasks found.";

        public const string TaskUpdated =
            "Task {0} updated.";

        public const string TaskDeleted =
            "Task {0} deleted.";

        public const string TaskMarkedAs =
            "Task {0} marked as {1}.";

        public const string Error =
            "{0}";

        public const string InvalidFilter =
            "Invalid filter '{0}'. " +
            "Use one of: all, todo, in-progress, done, not-done.";

        public const string InvalidTaskId =
            "Invalid task ID '{0}'. A task ID must be a GUID.";

        public const string UpdateRequiresField =
            "Provide at least one of --title or --description.";

        public const string StorageFile =
            "Storage file: {0}";

        public const string StorageDirectory =
            "  Directory: {0}";

        public const string StorageFileName =
            "  File name: {0}";

        public const string StorageExists =
            "  Exists: {0}";

        public const string StorageSize =
            "  Size: {0} bytes";

        public const string StorageLastModified =
            "  Last modified (UTC): {0}";

        public const string StorageNotCreated =
            "  The storage file has not been created yet.";

        public const string StorageInitialized =
            "Storage file created at {0}.";

        public const string StorageAlreadyExists =
            "Storage file already exists at {0}.";

        public const string Yes = "yes";

        public const string No = "no";

        /// <summary>
        /// Formats a message and prefixes it with the label that matches the
        /// supplied process status code.
        /// </summary>
        public static string Format(
            int statusCode,
            string template,
            params object?[] arguments)
        {
            var message = string.Format(
                CultureInfo.InvariantCulture,
                template,
                arguments);

            return string.Concat(
                Labels.ForStatusCode(statusCode),
                " ",
                message);
        }
    }

    // ==================================================
    // VALIDATION ERRORS
    // ==================================================

    public static class Request
    {
        public static class Required
        {
            public static Error Error => Error.Validation(
                code: "task.request.required",
                description: "The request is required.");
        }
    }

    /// <summary>
    /// Errors raised by repository implementations.
    /// </summary>
    public static class Repository
    {
        public static Error TaskItemRequired => Error.Validation(
            code: "task_item.required",
            description: "Task item cannot be null.");

        public static Error TitleRequired => Error.Validation(
            code: "task_item.title.empty",
            description: "Task title cannot be empty.");

        public static Error IdRequired => Error.Validation(
            code: "task_item.id.empty",
            description: "Task ID cannot be empty.");

        public static Error InvalidStatus => Error.Validation(
            code: "task_item.status.invalid",
            description: "Invalid task status.");

        public static Error NotFound(Guid id) => Error.NotFound(
            description: $"Task with ID '{id}' was not found.");

        public static Error DuplicateId(Guid id) => Error.Conflict(
            description: $"Task with ID '{id}' already exists.");
    }

    /// <summary>
    /// Messages for corrupted or invalid JSON data.
    /// </summary>
    public static class Storage
    {
        public const string NullTaskItem =
            "The JSON file contains a null task item.";

        public const string EmptyTaskId =
            "The JSON file contains a task with an empty ID.";

        public const string DuplicateTaskIds =
            "The JSON file contains duplicate task IDs.";
    }

    public static class Id
    {
        public static class Required
        {
            public static Error Error => Error.Validation(
                code: "task_item.id.empty",
                description: "The task ID cannot be empty.");
        }
    }

    public static class Title
    {
        public static class Required
        {
            public static Error Error => Error.Validation(
                code: "task_item.title.empty",
                description: "The title cannot be empty.");
        }

        public static class Length
        {
            public const int Min = 3;
            public const int Max = 100;

            public static Error Error => Error.Validation(
                code: "task_item.title.length",
                description: $"The title must be between {Min} and {Max} characters.");
        }

        public static class Unique
        {
            public static Error Error => Error.Conflict(
                code: "task_item.title.duplicate",
                description: "A task with the same title already exists.");
        }
    }

    public static class Description
    {
        public static class Length
        {
            public const int Max = 500;

            public static Error Error => Error.Validation(
                code: "task_item.description.length",
                description: $"The description cannot exceed {Max} characters.");
        }
    }

    public static class Status
    {
        public static class UnChanged
        {
            public static Error Error => Error.Conflict(
                code: "task_item.status.unchanged",
                description: "The task already has the requested status.");
        }

        public static class InRange
        {
            public static Error Error => Error.Validation(
                code: "task_item.status.invalid",
                description: "The status is invalid.");
        }
    }

    public static class Filter
    {
        public static class InRange
        {
            public static Error Error => Error.Validation(
                code: "task_item.filter.invalid",
                description: "The specified task filter is invalid.");
        }
    }
}
