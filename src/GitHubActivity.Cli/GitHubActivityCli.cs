using System.CommandLine;

using GitHubActivity.Application.Features.GetUserActivity;
using GitHubActivity.Cli.Commands;

namespace GitHubActivity.Cli;

/// <summary>
/// Builds the <see cref="System.CommandLine"/> command tree and wires it to the
/// CLI command handlers. Business logic lives in the application layer.
/// </summary>
public sealed class GitHubActivityCli
{
    private readonly ActivityCommandHandlers _handlers;
    private readonly TextWriter _output;

    public GitHubActivityCli(ActivityCommandHandlers handlers, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(handlers);
        ArgumentNullException.ThrowIfNull(output);

        _handlers = handlers;
        _output = output;
    }

    public RootCommand BuildRootCommand()
    {
        var usernameArgument = new Argument<string>("username")
        {
            Description = "The GitHub username to look up."
        };

        var limitOption = new Option<int?>("--limit")
        {
            Description = $"Maximum number of events to fetch (1-{GetUserActivityRequest.MaxLimit})."
        };

        var typeOption = new Option<string?>("--type")
        {
            Description = "Filter by event type, for example push, issues, pull-request, watch or fork."
        };

        var rootCommand = new RootCommand(
            "Fetch and display a GitHub user's recent public activity.");
        rootCommand.Arguments.Add(usernameArgument);
        rootCommand.Options.Add(limitOption);
        rootCommand.Options.Add(typeOption);

        rootCommand.SetAction(async (parseResult, cancellationToken) =>
        {
            var username = parseResult.GetValue(usernameArgument) ?? string.Empty;
            var limit = parseResult.GetValue(limitOption) ?? GetUserActivityRequest.DefaultLimit;
            var eventType = parseResult.GetValue(typeOption);

            return await _handlers.ShowAsync(username, limit, eventType, cancellationToken);
        });

        rootCommand.Subcommands.Add(BuildHelpCommand());

        return rootCommand;
    }

    private Command BuildHelpCommand()
    {
        var command = new Command("help", "Show help and usage information.");
        command.SetAction(_ =>
        {
            WriteHelp();
            return 0;
        });

        return command;
    }

    private void WriteHelp()
    {
        _output.WriteLine("Fetch and display a GitHub user's recent public activity.");
        _output.WriteLine();
        _output.WriteLine("Usage:");
        _output.WriteLine("  github-activity <username> [--limit <count>] [--type <event>]");
        _output.WriteLine("  github-activity help");
        _output.WriteLine();
        _output.WriteLine("Arguments:");
        _output.WriteLine("  <username>        The GitHub username to look up.");
        _output.WriteLine();
        _output.WriteLine("Options:");
        _output.WriteLine($"  --limit <count>   Maximum number of events to fetch (1-{GetUserActivityRequest.MaxLimit}, default {GetUserActivityRequest.DefaultLimit}).");
        _output.WriteLine("  --type <event>    Filter by event type: push, issues, pull-request, watch, fork,");
        _output.WriteLine("                    create, delete, release, public, member, comment, wiki, all,");
        _output.WriteLine("                    or a GitHub event name such as PushEvent.");
        _output.WriteLine("  --help            Show help and usage information.");
        _output.WriteLine("  --version         Show version information.");
        _output.WriteLine();
        _output.WriteLine("Environment:");
        _output.WriteLine("  GITHUB_TOKEN      Optional GitHub token used to authenticate API requests.");
        _output.WriteLine();
        _output.WriteLine("Examples:");
        _output.WriteLine("  github-activity kamranahmedse");
        _output.WriteLine("  github-activity kamranahmedse --limit 10");
        _output.WriteLine("  github-activity kamranahmedse --type push");
    }
}