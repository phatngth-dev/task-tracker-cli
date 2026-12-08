using System.Globalization;

using TaskTracker.Application.Common.Constants;
using TaskTracker.Application.Domain.Entities;
using TaskTracker.Application.Domain.Enums;

namespace TaskTracker.Cli.Formatting;

/// <summary>
/// Renders domain values for the command line.
/// </summary>
public static class TaskItemFormatter
{
    private const int IdWidth = 36;
    private const int StatusWidth = 11;
    private const int TimestampWidth = 19;
    private const string TimestampFormat = "yyyy-MM-dd HH:mm:ss";

    public static string ToDisplayName(TaskItemStatus status)
    {
        return status switch
        {
            TaskItemStatus.NotStarted => "todo",
            TaskItemStatus.InProgress => "in-progress",
            TaskItemStatus.Completed => "done",
            _ => status.ToString()
        };
    }

    public static void WriteTable(
        IReadOnlyList<TaskItem> tasks,
        TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(output);

        if (tasks.Count == 0)
        {
            output.WriteLine(TaskItemConstants.Messages.Format(
                TaskItemConstants.CliStatusCodes.Success,
                TaskItemConstants.Messages.NoTasksFound));

            return;
        }

        var format =
            "{0,-" + IdWidth + "}  " +
            "{1,-" + StatusWidth + "}  " +
            "{2,-" + TimestampWidth + "}  " +
            "{3,-" + TimestampWidth + "}  " +
            "{4}  {5}";

        output.WriteLine(string.Format(
            CultureInfo.InvariantCulture,
            format,
            "ID",
            "STATUS",
            "CREATED (UTC)",
            "UPDATED (UTC)",
            "TITLE",
            "DESCRIPTION"));

        output.WriteLine(string.Join(
            "  ",
            new string('-', IdWidth),
            new string('-', StatusWidth),
            new string('-', TimestampWidth),
            new string('-', TimestampWidth),
            new string('-', 16),
            new string('-', 24)));

        foreach (var task in tasks)
        {
            output.WriteLine(string.Format(
                CultureInfo.InvariantCulture,
                format,
                task.Id,
                ToDisplayName(task.Status),
                FormatTimestamp(task.CreatedAt),
                FormatTimestamp(task.UpdatedAt),
                task.Title,
                task.Description));
        }
    }

    private static string FormatTimestamp(DateTime value)
    {
        return value.ToUniversalTime().ToString(
            TimestampFormat,
            CultureInfo.InvariantCulture);
    }
}
