using TaskTracker.Application.Features.Shared;

namespace TaskTracker.Cli.Parsing;

/// <summary>
/// Translates between the CLI filter names and <see cref="TaskFilter"/>.
/// </summary>
public static class TaskFilterParser
{
    public static bool TryParse(
        string? value,
        out TaskFilter filter)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case null or "" or "all":
                filter = TaskFilter.All;
                return true;

            case "todo":
                filter = TaskFilter.Todo;
                return true;

            case "in-progress" or "inprogress":
                filter = TaskFilter.InProgress;
                return true;

            case "done":
                filter = TaskFilter.Done;
                return true;

            case "not-done" or "notdone":
                filter = TaskFilter.NotDone;
                return true;

            default:
                filter = TaskFilter.All;
                return false;
        }
    }

    public static string ToDisplayName(TaskFilter filter)
    {
        return filter switch
        {
            TaskFilter.All => "all",
            TaskFilter.Todo => "todo",
            TaskFilter.InProgress => "in-progress",
            TaskFilter.Done => "done",
            TaskFilter.NotDone => "not-done",
            _ => filter.ToString()
        };
    }
}
