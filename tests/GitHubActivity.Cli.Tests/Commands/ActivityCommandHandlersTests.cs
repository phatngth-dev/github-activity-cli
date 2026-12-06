using ErrorOr;

using GitHubActivity.Application.Features.GetUserActivity;
using GitHubActivity.Application.Features.Shared;
using GitHubActivity.Cli.Commands;
using GitHubActivity.Cli.Tests.Fakes;

namespace GitHubActivity.Cli.Tests.Commands;

public class ActivityCommandHandlersTests
{
    [Fact]
    public async Task ShowAsync_WithActivities_DisplaysHeaderAndFormattedRows()
    {
        var older = GitHubActivityFactory.Create(
            type: "PushEvent",
            createdAt: new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero),
            payload: new GitHubEventPayload { CommitCount = 2 });
        var newer = GitHubActivityFactory.Create(
            type: "WatchEvent",
            createdAt: new DateTimeOffset(2026, 1, 2, 11, 0, 0, TimeSpan.Zero));
        var context = CreateContext(older, newer);

        var exitCode = await context.Handlers.ShowAsync("octocat", 30, null);

        var output = context.Output.ToString();
        Assert.Equal(0, exitCode);
        Assert.Contains("Recent activity for 'octocat' (2 events):", output);
        Assert.Contains("2026-01-02 11:00:00  Starred octocat/hello-world", output);
        Assert.Contains("2026-01-01 10:00:00  Pushed 2 commits to octocat/hello-world", output);
        Assert.True(
            output.IndexOf("Starred", StringComparison.Ordinal) <
            output.IndexOf("Pushed", StringComparison.Ordinal),
            "Activities should be displayed newest first.");
        Assert.Equal(string.Empty, context.Error.ToString());
    }

    [Fact]
    public async Task ShowAsync_WithOneActivity_UsesSingularEventLabel()
    {
        var context = CreateContext(GitHubActivityFactory.Create(type: "WatchEvent"));

        var exitCode = await context.Handlers.ShowAsync("octocat", 30, null);

        Assert.Equal(0, exitCode);
        Assert.Contains("Recent activity for 'octocat' (1 event):", context.Output.ToString());
    }

    [Fact]
    public async Task ShowAsync_WithNoActivities_WritesNoActivityMessage()
    {
        var context = CreateContext();

        var exitCode = await context.Handlers.ShowAsync("octocat", 30, null);

        Assert.Equal(0, exitCode);
        Assert.Equal(
            "No recent activity found for 'octocat'.",
            context.Output.ToString().Trim());
    }

    [Fact]
    public async Task ShowAsync_WithFilterThatMatchesNothing_WritesFilteredMessage()
    {
        var context = CreateContext(GitHubActivityFactory.Create(type: "WatchEvent"));

        var exitCode = await context.Handlers.ShowAsync("octocat", 30, "push");

        Assert.Equal(0, exitCode);
        Assert.Equal(
            "No recent activity of type 'PushEvent' found for 'octocat'.",
            context.Output.ToString().Trim());
    }

    [Fact]
    public async Task ShowAsync_WithEventTypeFilter_DisplaysOnlyMatchingActivities()
    {
        var push = GitHubActivityFactory.Create(type: "PushEvent");
        var watch = GitHubActivityFactory.Create(type: "WatchEvent");
        var context = CreateContext(push, watch);

        var exitCode = await context.Handlers.ShowAsync("octocat", 30, "watch");

        var output = context.Output.ToString();
        Assert.Equal(0, exitCode);
        Assert.Contains("Starred octocat/hello-world", output);
        Assert.DoesNotContain("Pushed", output);
    }

    [Fact]
    public async Task ShowAsync_WithInvalidEventType_ReturnsUsageExitCode()
    {
        var context = CreateContext();

        var exitCode = await context.Handlers.ShowAsync("octocat", 30, "archived");

        Assert.Equal(2, exitCode);
        Assert.Contains("Error: Invalid event type 'archived'.", context.Error.ToString());
        Assert.Equal(0, context.Client.CallCount);
    }

    [Fact]
    public async Task ShowAsync_WhenClientFails_WritesErrorAndReturnsFailureExitCode()
    {
        var client = new StubGitHubActivityClient(
            Error.Custom(502, "github.api.failed", "The GitHub API returned 500 (Internal Server Error)."));
        var context = CreateContext(client);

        var exitCode = await context.Handlers.ShowAsync("octocat", 30, null);

        Assert.Equal(1, exitCode);
        Assert.Contains(
            "Error: The GitHub API returned 500 (Internal Server Error).",
            context.Error.ToString());
    }

    [Fact]
    public async Task ShowAsync_ForwardsTrimmedUsernameAndLimitToClient()
    {
        var context = CreateContext(GitHubActivityFactory.Create());

        var exitCode = await context.Handlers.ShowAsync("  octocat  ", 7, null);

        Assert.Equal(0, exitCode);
        Assert.Equal("octocat", context.Client.LastUsername);
        Assert.Equal(7, context.Client.LastLimit);
    }

    [Fact]
    public async Task ShowAsync_WithWhitespaceUsername_WritesValidationError()
    {
        var context = CreateContext();

        var exitCode = await context.Handlers.ShowAsync("   ", 30, null);

        Assert.Equal(1, exitCode);
        Assert.Contains("Error: GitHub username cannot be empty.", context.Error.ToString());
        Assert.Equal(0, context.Client.CallCount);
    }

    private static TestContext CreateContext(params GitHubUserActivity[] activities)
    {
        return CreateContext(new StubGitHubActivityClient(activities));
    }

    private static TestContext CreateContext(StubGitHubActivityClient client)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var handlers = new ActivityCommandHandlers(
            new GetUserActivityHandler(client),
            output,
            error);

        return new TestContext(handlers, client, output, error);
    }

    private sealed record TestContext(
        ActivityCommandHandlers Handlers,
        StubGitHubActivityClient Client,
        StringWriter Output,
        StringWriter Error);
}