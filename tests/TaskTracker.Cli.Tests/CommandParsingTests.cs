using AwesomeAssertions;

using Xunit;

namespace TaskTracker.Cli.Tests;

public sealed class CommandParsingTests
{
    [Fact]
    public void Parse_AddCommandWithTitle_HasNoErrors()
    {
        var context = new CliTestContext();

        var parseResult = context.Cli.RootCommand.Parse(
            ["add", "Buy milk"]);

        parseResult.Errors.Should().BeEmpty();
        parseResult.CommandResult.Command.Name.Should().Be("add");
    }

    [Fact]
    public void Parse_AddCommandWithoutTitle_HasErrors()
    {
        var context = new CliTestContext();

        var parseResult = context.Cli.RootCommand.Parse(["add"]);

        parseResult.Errors.Should().NotBeEmpty();
    }

    [Fact]
    public void Parse_ListCommandWithoutFilter_HasNoErrors()
    {
        var context = new CliTestContext();

        var parseResult = context.Cli.RootCommand.Parse(["list"]);

        parseResult.Errors.Should().BeEmpty();
        parseResult.CommandResult.Command.Name.Should().Be("list");
    }

    [Theory]
    [InlineData("add")]
    [InlineData("list")]
    [InlineData("update")]
    [InlineData("delete")]
    [InlineData("mark-in-progress")]
    [InlineData("mark-done")]
    [InlineData("help")]
    public void Parse_KnownCommand_ResolvesCommand(string commandName)
    {
        var context = new CliTestContext();

        var parseResult = context.Cli.RootCommand.Parse(
            commandName == "add" ? [commandName, "Buy milk"] : [commandName]);

        parseResult.CommandResult.Command.Name.Should().Be(commandName);
    }

    [Fact]
    public void Parse_UnknownCommand_HasErrors()
    {
        var context = new CliTestContext();

        var parseResult = context.Cli.RootCommand.Parse(["archive"]);

        parseResult.Errors.Should().NotBeEmpty();
    }
}
