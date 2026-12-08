# Task Tracker CLI

[![CI](https://github.com/phatngth-dev/task-tracker-cli/actions/workflows/ci.yml/badge.svg)](https://github.com/phatngth-dev/task-tracker-cli/actions/workflows/ci.yml)
[![Release](https://github.com/phatngth-dev/task-tracker-cli/actions/workflows/release.yml/badge.svg)](https://github.com/phatngth-dev/task-tracker-cli/actions/workflows/release.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

A small command-line task tracker built with .NET 11,
`System.CommandLine`, [`ErrorOr`](https://www.nuget.org/packages/ErrorOr) and
Microsoft dependency injection. Tasks are persisted in a local JSON file.

## Features

- Add tasks with an auto-generated GUID.
- List all tasks or filter by `all`, `todo`, `in-progress`, `done` or `not-done`.
- Update a task title and/or description.
- Delete a task.
- Mark tasks as in progress or done.
- Friendly validation, not-found, usage and corrupted-JSON errors.
- Layered design with a railway-oriented application API.
- Unit, CLI and integration test suites built with xUnit v3 and
  AwesomeAssertions.

## Requirements

- [.NET 11 SDK](https://dotnet.microsoft.com/) or later.

## Install

Download a self-contained single-file binary for Linux, macOS or Windows from
the [releases page](https://github.com/phatngth-dev/task-tracker-cli/releases).
Extract the archive and run `task-cli`.

The CLI is also packed as the `TaskTracker.Cli` .NET tool:

```bash
dotnet tool install --global TaskTracker.Cli
task-cli --version
```

GitHub Packages is configured by the release pipeline. See
[CONTRIBUTING.md](CONTRIBUTING.md#packages) for the package source setup.

## Build

```bash
dotnet restore task-tracker-cli.slnx
dotnet build task-tracker-cli.slnx
```

Run from source:

```bash
dotnet run --project src/TaskTracker.Cli -- add "Buy groceries"
```

Run the built executable:

```bash
dotnet src/TaskTracker.Cli/bin/Debug/net11.0/task-cli.dll help
```

## Test

```bash
dotnet test task-tracker-cli.slnx
```

The repository opts in to the Microsoft Testing Platform runner through
`global.json`. Test projects:

```text
tests/
  TaskTracker.Unit.Tests/          Application handler unit tests
  TaskTracker.Cli.Tests/           Command parsing, output and exit-code tests
  TaskTracker.Integration.Tests/   JSON repository, DI and CLI workflow tests
```

## Publish an executable

Framework-dependent publish:

```bash
dotnet publish src/TaskTracker.Cli/TaskTracker.Cli.csproj -c Release -o publish
./publish/task-cli help
```

Self-contained single-file publish (Linux x64 example):

```bash
dotnet publish src/TaskTracker.Cli/TaskTracker.Cli.csproj \
  -c Release \
  -r linux-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -o publish/linux-x64
./publish/linux-x64/task-cli help
```

The published executable is named `task-cli`.

## Usage

```text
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
```

### Examples

```bash
task-cli add "Buy groceries" --description "Milk and eggs"
# [SUCCESS] Task added successfully (ID: 5f0d...).

task-cli list
# ID                                    STATUS       CREATED (UTC)        UPDATED (UTC)        TITLE           DESCRIPTION
# ------------------------------------  -----------  -------------------  -------------------  --------------  ------------
# 5f0d...                               todo         2026-01-01 12:00:00  2026-01-01 12:00:00  Buy groceries   Milk and eggs

task-cli mark-in-progress 5f0d...
# [SUCCESS] Task 5f0d... marked as in-progress.

task-cli mark-done 5f0d...
# [SUCCESS] Task 5f0d... marked as done.

task-cli list done
# Lists every task whose status is done.

task-cli update 5f0d... --title "Buy groceries and cook" --description "Dinner"
# [SUCCESS] Task 5f0d... updated.

task-cli delete 5f0d...
# [SUCCESS] Task 5f0d... deleted.
```

### Built-in help

```bash
task-cli --help
task-cli add --help
task-cli --version
```

## Data storage

By default the CLI reads and writes `tasks.json` in the current working
directory. Override the path with `TASKTRACKER_DATA_FILE`:

```bash
TASKTRACKER_DATA_FILE=~/task-tracker/tasks.json task-cli list
```

Paths are resolved with `System.IO.Path`, so the same build works on Windows,
Linux and macOS:

- Relative paths resolve against the current working directory.
- Absolute paths are used as supplied.
- A leading `~` expands to the current user's profile directory.
- `~/data/tasks.json` and `~\data\tasks.json` are both accepted and mixed
  separators are normalised for the current OS.

Use the `storage` commands to inspect or prepare the data file:

```bash
task-cli storage          # Same as: task-cli storage info
task-cli storage info     # Path, directory, file name, existence, size, modified
task-cli storage path     # Raw absolute path, suitable for scripts
task-cli storage init     # Create the parent directory and file when missing
```

```text
$ TASKTRACKER_DATA_FILE=~/task-tracker/tasks.json task-cli storage
[SUCCESS] Storage file: /home/user/task-tracker/tasks.json
  Directory: /home/user/task-tracker
  File name: tasks.json
  Exists: no
  The storage file has not been created yet.

$ TASKTRACKER_DATA_FILE=~/task-tracker/tasks.json task-cli storage init
[SUCCESS] Storage file created at /home/user/task-tracker/tasks.json.
```

`storage init` is safe to run repeatedly: when the file already exists it
reports that and leaves the existing tasks untouched.

A missing or empty file is treated as an empty task list. The file is created
automatically the first time a task is written. Example:

```json
[
  {
    "id": "5f0d...",
    "title": "Buy groceries",
    "description": "Milk and eggs",
    "status": "InProgress",
    "createdAt": "2026-01-01T12:00:00Z",
    "updatedAt": "2026-01-01T12:05:00Z"
  }
]
```

Malformed JSON produces a storage error and does not overwrite the file.

## Exit codes

| Code | Meaning |
| ---- | ------- |
| `0`  | Success |
| `1`  | Validation, not-found, conflict or storage failure |
| `2`  | Invalid usage, such as an unknown filter or malformed task ID |

Command-line parse errors (missing arguments or unknown commands) are reported
by `System.CommandLine` with a non-zero exit code and usage text.

### Output labels

Messages are grouped in `TaskItemConstants.Messages` in the application layer and
are prefixed with a label derived from the exit status code:

| Status code | Label | Meaning |
| ----------- | ----- | ------- |
| `0` | `[SUCCESS]` | Command completed successfully |
| `1` | `[ERROR]` | Validation, not-found, conflict or storage failure |
| `2` | `[USAGE]` | Invalid usage, such as an unknown filter or malformed ID |

## Architecture

The codebase is organised as vertical slices. Each feature owns its request
handler, validation and business rule; the CLI only parses input, renders output
and composes the handlers.

```text
src/
  TaskTracker.Application/                  Business logic
    DependencyInjection.cs                  AddApplication composition root
    Common/
      Constants/TaskItemConstants.cs        Validation errors, labels, messages
      Logging/TaskItemLogger.cs             Source-generated log messages
    Domain/
      Entities/TaskItem.cs                  Task entity
      Enums/TaskItemStatus.cs               Task status enum
    Features/
      AddTask/AddTaskHandler                Create a task
      ListTask/ListTaskHandler              List and filter tasks
      UpdateTask/UpdateTaskHandler          Update a task
      DeleteTask/DeleteTaskHandler          Delete a task
      ChangeTaskStatus/ChangeTaskStatusHandler  Mark in-progress / done
      Shared/                               Repository contract, filter
    Infrastructure/
      Configuration/TaskTrackerStorage.cs   Cross-platform data-file path resolution
      Persistence/JsonTaskItemRepository.cs JSON persistence adapter
      DependencyInjection.cs                AddInfrastructure registration
  TaskTracker.Cli/                          Presentation only
    TaskTrackerCli.cs                       System.CommandLine command tree
    CliDependencyInjection.cs               CLI service registration
    ExitCodes.cs                            Exit codes shared with labels
    Commands/TaskCliCommandHandler.cs       Calls slices, formats output, storage commands
    Formatting/TaskItemFormatter.cs         Renders the task table
    Parsing/TaskFilterParser.cs             Parses CLI filter names
    Program.cs                              Startup, configuration and DI
tests/
  TaskTracker.Unit.Tests/                   Handler behavior with fakes
  TaskTracker.Cli.Tests/                    Command routing, output and exit codes
  TaskTracker.Integration.Tests/            JSON repository, DI and CLI workflows
```

### Responsibilities

| Concern | Location |
| ------- | -------- |
| Parse commands and read arguments | `TaskTracker.Cli` with `System.CommandLine` |
| Show help and display tasks/errors | `TaskTracker.Cli` |
| Validate title, description and IDs | Each application feature handler |
| Generate task IDs | `AddTaskHandler` |
| Create, list, update, delete and change status | Feature slices under `Features/` |
| Define repository interface and models | `TaskTracker.Application/Features/Shared` and `Domain/Entities` |
| Serialize/deserialize JSON | `TaskTracker.Application/Infrastructure/Persistence/JsonTaskItemRepository` |
| Resolve storage paths cross-platform | `TaskTracker.Application/Infrastructure/Configuration/TaskTrackerStorage` |
| Inspect/init the storage file | `storage` commands in `TaskTracker.Cli` |
| Group labels and user-facing messages | `TaskTracker.Application/Common/Constants/TaskItemConstants` |
| Wire dependencies at startup | `ApplicationDependencyInjection.AddApplication` and `CliDependencyInjection.AddCli` |

Slice handlers return `ErrorOr<T>` instead of throwing for expected failures.
The CLI composes and renders those results, while unexpected failures are
surfaced at the process boundary.

## CI/CD

| Workflow | Trigger | What it does |
| -------- | ------- | ------------ |
| `CI` | Push or PR to `main`, `develop`, `release/**`, `hotfix/**`, `admin` | Format check, release build and tests on Ubuntu, Windows and macOS, then packs and smoke-tests the .NET tool |
| `Release` | Tag `v*.*.*` or manual dispatch | Builds, tests, publishes self-contained single-file binaries for six runtime identifiers, generates `SHA256SUMS` and creates a GitHub release |
| `Package` | Tag `v*.*.*` or manual dispatch | Packs and pushes `TaskTracker.Cli` to GitHub Packages, and to NuGet.org when `NUGET_API_KEY` is configured |

Create a release by pushing a semantic-version tag:

```bash
git tag v0.1.0
git push origin v0.1.0
```

Branch and release conventions are documented in
[CONTRIBUTING.md](CONTRIBUTING.md).

## License

[MIT](LICENSE)
