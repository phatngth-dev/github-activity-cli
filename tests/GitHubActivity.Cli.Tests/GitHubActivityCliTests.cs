using GitHubActivity.Application.Features.GetUserActivity;
using GitHubActivity.Application.Features.Shared;
using GitHubActivity.Cli.Commands;
using GitHubActivity.Cli.Tests.Fakes;

namespace GitHubActivity.Cli.Tests;

public class GitHubActivityCliTests
{
    [Fact]
    public void Username_InvokesApplicationAndDisplaysActivity()
    {
        var context = CreateContext(GitHubActivityFactory.Create(type: "WatchEvent"));

        var exitCode = context.RootCommand.Parse(["octocat"]).Invoke();

        Assert.Equal(0, exitCode);
        Assert.Contains("Starred octocat/hello-world", context.Output.ToString());
        Assert.Equal("octocat", context.Client.LastUsername);
        Assert.Equal(GetUserActivityRequest.DefaultLimit, context.Client.LastLimit);
    }

    [Fact]
    public void LimitOption_IsForwardedToApplication()
    {
        var context = CreateContext();

        var exitCode = context.RootCommand.Parse(["octocat", "--limit", "5"]).Invoke();

        Assert.Equal(0, exitCode);
        Assert.Equal(5, context.Client.LastLimit);
    }

    [Fact]
    public void TypeOption_FiltersDisplayedActivity()
    {
        var context = CreateContext(
            GitHubActivityFactory.Create(type: "PushEvent"),
            GitHubActivityFactory.Create(type: "WatchEvent"));

        var exitCode = context.RootCommand.Parse(["octocat", "--type", "watch"]).Invoke();

        var output = context.Output.ToString();
        Assert.Equal(0, exitCode);
        Assert.Contains("Starred octocat/hello-world", output);
        Assert.DoesNotContain("Pushed", output);
    }

    [Fact]
    public void HelpCommand_ShowsUsage()
    {
        var context = CreateContext();

        var exitCode = context.RootCommand.Parse(["help"]).Invoke();

        var output = context.Output.ToString();
        Assert.Equal(0, exitCode);
        Assert.Contains("Usage:", output);
        Assert.Contains("github-activity <username>", output);
        Assert.Contains("--limit", output);
        Assert.Contains("--type", output);
    }

    [Fact]
    public void NoArguments_ProducesParseError()
    {
        var context = CreateContext();

        var parseResult = context.RootCommand.Parse([]);

        Assert.NotEmpty(parseResult.Errors);
    }

    [Fact]
    public void NonNumericLimit_ProducesParseError()
    {
        var context = CreateContext();

        var parseResult = context.RootCommand.Parse(["octocat", "--limit", "many"]);

        Assert.NotEmpty(parseResult.Errors);
    }

    [Fact]
    public void OutOfRangeLimit_ReturnsValidationExitCode()
    {
        var context = CreateContext();

        var exitCode = context.RootCommand.Parse(["octocat", "--limit", "0"]).Invoke();

        Assert.Equal(1, exitCode);
        Assert.Contains("Error: Limit must be between 1 and 100.", context.Error.ToString());
        Assert.Equal(0, context.Client.CallCount);
    }

    [Fact]
    public void InvalidEventType_ReturnsUsageExitCode()
    {
        var context = CreateContext();

        var exitCode = context.RootCommand.Parse(["octocat", "--type", "archived"]).Invoke();

        Assert.Equal(2, exitCode);
        Assert.Contains("Error: Invalid event type 'archived'.", context.Error.ToString());
        Assert.Equal(0, context.Client.CallCount);
    }

    private static TestContext CreateContext(params GitHubUserActivity[] activities)
    {
        var client = new StubGitHubActivityClient(activities);
        var output = new StringWriter();
        var error = new StringWriter();
        var handlers = new ActivityCommandHandlers(
            new GetUserActivityHandler(client),
            output,
            error);
        var cli = new GitHubActivityCli(handlers, output);

        return new TestContext(cli.BuildRootCommand(), client, output, error);
    }

    private sealed record TestContext(
        System.CommandLine.RootCommand RootCommand,
        StubGitHubActivityClient Client,
        StringWriter Output,
        StringWriter Error);
}