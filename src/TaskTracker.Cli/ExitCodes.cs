using TaskTracker.Application.Common.Constants;

namespace TaskTracker.Cli;

/// <summary>
/// Process exit codes used by the CLI. Values are shared with
/// <see cref="TaskItemConstants.CliStatusCodes"/> so message labels always match.
/// </summary>
public static class ExitCodes
{
    /// <summary>The command completed successfully.</summary>
    public const int Success = TaskItemConstants.CliStatusCodes.Success;

    /// <summary>Validation, not-found, conflict or storage failure.</summary>
    public const int Failure = TaskItemConstants.CliStatusCodes.Failure;

    /// <summary>Invalid usage, such as an unknown filter or malformed task ID.</summary>
    public const int Usage = TaskItemConstants.CliStatusCodes.Usage;
}
