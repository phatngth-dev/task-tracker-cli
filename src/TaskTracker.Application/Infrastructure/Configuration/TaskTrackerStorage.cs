using Microsoft.Extensions.Configuration;

namespace TaskTracker.Application.Infrastructure.Configuration;

/// <summary>
/// Resolves the location of the JSON file used by
/// <see cref="Persistence.JsonTaskItemRepository"/>.
/// </summary>
public static class TaskTrackerStorage
{
    public const string DataFileEnvironmentVariable = "TASKTRACKER_DATA_FILE";

    public const string DefaultDataFileName = "tasks.json";

    public static string GetDataFilePath(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var configuredPath =
            configuration[DataFileEnvironmentVariable];

        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            configuredPath = Path.Combine(
                Directory.GetCurrentDirectory(),
                DefaultDataFileName);
        }

        configuredPath = ExpandHomeDirectory(configuredPath.Trim());

        // Normalise separators and make the path absolute for the current OS.
        return Path.GetFullPath(configuredPath);
    }

    /// <summary>
    /// Expands a leading <c>~</c> to the current user's profile directory.
    /// Both <c>~/</c> and <c>~\</c> are accepted, and a mix of separators is
    /// handled, so configuration files stay portable between Unix-like
    /// systems and Windows.
    /// </summary>
    private static string ExpandHomeDirectory(string path)
    {
        if (path == "~")
        {
            return Environment.GetFolderPath(
                Environment.SpecialFolder.UserProfile);
        }

        if (path.Length < 2 ||
            path[0] != '~' ||
            (path[1] != '/' && path[1] != '\\'))
        {
            return path;
        }

        var homeDirectory = Environment.GetFolderPath(
            Environment.SpecialFolder.UserProfile);

        if (string.IsNullOrWhiteSpace(homeDirectory))
        {
            return path;
        }

        // Split on both separator styles so "~/data/tasks.json" and
        // "~\data\tasks.json" resolve to the same location on every OS.
        var segments = path[2..].Split(
            ['/', '\\'],
            StringSplitOptions.RemoveEmptyEntries);

        return segments.Length == 0
            ? homeDirectory
            : Path.Combine([homeDirectory, .. segments]);
    }
}
