using System.CommandLine;

using TaskTracker.Application.Domain.Enums;
using TaskTracker.Cli.Commands;

namespace TaskTracker.Cli;

/// <summary>
/// Builds the <c>task-cli</c> command tree and invokes it.
/// </summary>
public sealed class TaskTrackerCli
{
    public const string ExecutableName = "task-cli";

    private const string UsageText =
        """
        Usage:
          task-cli add <title> [--description <text>]
          task-cli list [all|todo|in-progress|done|not-done]
          task-cli update <id> [--title <title>] [--description <text>]
          task-cli delete <id>
          task-cli mark-in-progress <id>
          task-cli mark-done <id>
          task-cli storage [info]
          task-cli storage path
          task-cli storage init
          task-cli help

        Options:
          -h, --help       Show help and usage information.
          --version        Show version information.

        Environment:
          TASKTRACKER_DATA_FILE   Path to the JSON data file. Defaults to tasks.json
                                  in the current working directory. Relative paths and
                                  a leading ~ are resolved by the current OS.
        """;

    private readonly TaskCliCommandHandler _commandHandler;

    public TaskTrackerCli(TaskCliCommandHandler commandHandler)
    {
        _commandHandler = commandHandler;
        RootCommand = BuildCommandLine();
    }

    public RootCommand RootCommand { get; }

    /// <summary>
    /// Parses and runs the supplied arguments.
    /// </summary>
    public Task<int> InvokeAsync(
        string[] args,
        TextWriter? output = null,
        TextWriter? error = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(args);

        var invocationConfiguration = new InvocationConfiguration
        {
            Output = output ?? Console.Out,
            Error = error ?? Console.Error,
            EnableDefaultExceptionHandler = false
        };

        return RootCommand
            .Parse(args)
            .InvokeAsync(invocationConfiguration, cancellationToken);
    }

    // ================================================
    // COMMAND TREE
    // ================================================

    private RootCommand BuildCommandLine()
    {
        var rootCommand = new RootCommand(
            "A small command-line task tracker backed by a JSON file.");

        rootCommand.Subcommands.Add(BuildAddCommand());
        rootCommand.Subcommands.Add(BuildListCommand());
        rootCommand.Subcommands.Add(BuildUpdateCommand());
        rootCommand.Subcommands.Add(BuildDeleteCommand());
        rootCommand.Subcommands.Add(
            BuildChangeStatusCommand(
                "mark-in-progress",
                "Mark a task as in progress.",
                TaskItemStatus.InProgress));
        rootCommand.Subcommands.Add(
            BuildChangeStatusCommand(
                "mark-done",
                "Mark a task as done.",
                TaskItemStatus.Completed));
        rootCommand.Subcommands.Add(BuildStorageCommand());
        rootCommand.Subcommands.Add(BuildHelpCommand());

        rootCommand.SetAction(parseResult =>
        {
            WriteUsage(parseResult.InvocationConfiguration.Output);
            return ExitCodes.Success;
        });

        return rootCommand;
    }

    private Command BuildAddCommand()
    {
        var titleArgument = new Argument<string>("title")
        {
            Description = "Task title (3-100 characters)."
        };

        var descriptionOption = new Option<string>("--description", "-d")
        {
            Description = "Optional task description (up to 500 characters)."
        };

        var command = new Command("add", "Add a new task.");
        command.Arguments.Add(titleArgument);
        command.Options.Add(descriptionOption);

        command.SetAction((parseResult, cancellationToken) =>
            _commandHandler.AddAsync(
                parseResult.GetRequiredValue(titleArgument),
                parseResult.GetValue(descriptionOption),
                parseResult.InvocationConfiguration.Output,
                parseResult.InvocationConfiguration.Error,
                cancellationToken));

        return command;
    }

    private Command BuildListCommand()
    {
        var filterArgument = new Argument<string>("filter")
        {
            Description =
                "Filter: all, todo, in-progress, done or not-done. Defaults to all.",
            DefaultValueFactory = _ => "all"
        };

        var command = new Command("list", "List tasks, optionally filtered.");
        command.Arguments.Add(filterArgument);

        command.SetAction((parseResult, cancellationToken) =>
            _commandHandler.ListAsync(
                parseResult.GetValue(filterArgument),
                parseResult.InvocationConfiguration.Output,
                parseResult.InvocationConfiguration.Error,
                cancellationToken));

        return command;
    }

    private Command BuildUpdateCommand()
    {
        var idArgument = new Argument<string>("id")
        {
            Description = "ID of the task to update."
        };

        var titleOption = new Option<string>("--title", "-t")
        {
            Description = "New task title."
        };

        var descriptionOption = new Option<string>("--description", "-d")
        {
            Description = "New task description."
        };

        var command = new Command(
            "update",
            "Update a task title and/or description.");
        command.Arguments.Add(idArgument);
        command.Options.Add(titleOption);
        command.Options.Add(descriptionOption);

        command.SetAction((parseResult, cancellationToken) =>
            _commandHandler.UpdateAsync(
                parseResult.GetRequiredValue(idArgument),
                parseResult.GetValue(titleOption),
                parseResult.GetValue(descriptionOption),
                parseResult.InvocationConfiguration.Output,
                parseResult.InvocationConfiguration.Error,
                cancellationToken));

        return command;
    }

    private Command BuildDeleteCommand()
    {
        var idArgument = new Argument<string>("id")
        {
            Description = "ID of the task to delete."
        };

        var command = new Command("delete", "Delete a task.");
        command.Arguments.Add(idArgument);

        command.SetAction((parseResult, cancellationToken) =>
            _commandHandler.DeleteAsync(
                parseResult.GetRequiredValue(idArgument),
                parseResult.InvocationConfiguration.Output,
                parseResult.InvocationConfiguration.Error,
                cancellationToken));

        return command;
    }

    private Command BuildChangeStatusCommand(
        string name,
        string description,
        TaskItemStatus newStatus)
    {
        var idArgument = new Argument<string>("id")
        {
            Description = "ID of the task to update."
        };

        var command = new Command(name, description);
        command.Arguments.Add(idArgument);

        command.SetAction((parseResult, cancellationToken) =>
            _commandHandler.ChangeStatusAsync(
                parseResult.GetRequiredValue(idArgument),
                newStatus,
                parseResult.InvocationConfiguration.Output,
                parseResult.InvocationConfiguration.Error,
                cancellationToken));

        return command;
    }

    private Command BuildStorageCommand()
    {
        var command = new Command(
            "storage",
            "Inspect or initialize the task storage file.");

        command.SetAction(parseResult =>
            _commandHandler.ShowStorageInfo(
                parseResult.InvocationConfiguration.Output));

        var infoCommand = new Command(
            "info",
            "Show storage file information.");

        infoCommand.SetAction(parseResult =>
            _commandHandler.ShowStorageInfo(
                parseResult.InvocationConfiguration.Output));

        command.Subcommands.Add(infoCommand);

        var pathCommand = new Command(
            "path",
            "Print the resolved storage file path.");

        pathCommand.SetAction(parseResult =>
            _commandHandler.ShowStoragePath(
                parseResult.InvocationConfiguration.Output));

        command.Subcommands.Add(pathCommand);

        var initCommand = new Command(
            "init",
            "Create the storage directory and file if they are missing.");

        initCommand.SetAction((parseResult, cancellationToken) =>
            _commandHandler.InitStorageAsync(
                parseResult.InvocationConfiguration.Output,
                cancellationToken));

        command.Subcommands.Add(initCommand);

        return command;
    }

    private static Command BuildHelpCommand()
    {
        var command = new Command("help", "Show usage information.");

        command.SetAction(parseResult =>
        {
            WriteUsage(parseResult.InvocationConfiguration.Output);
            return ExitCodes.Success;
        });

        return command;
    }

    private static void WriteUsage(TextWriter output)
    {
        output.WriteLine(UsageText);
    }
}
