using System.Net;

using GitHubActivity.Application.Features.GetUserActivity;
using GitHubActivity.Application.Infrastructure;
using GitHubActivity.Cli;
using GitHubActivity.Cli.Commands;
using GitHubActivity.IntegrationTests.TestSupport;

namespace GitHubActivity.IntegrationTests.Cli;

public class CliIntegrationTests
{
    private const string EventsJson = """
        [
          {
            "id": "1",
            "type": "PushEvent",
            "actor": { "login": "octocat" },
            "repo": { "name": "octocat/hello-world" },
            "payload": { "ref": "refs/heads/main", "size": 2 },
            "created_at": "2026-01-02T03:04:05Z"
          },
          {
            "id": "2",
            "type": "WatchEvent",
            "actor": { "login": "octocat" },
            "repo": { "name": "octocat/hello-world" },
            "payload": { "action": "started" },
            "created_at": "2026-01-02T02:00:00Z"
          }
        ]
        """;

    [Fact]
    public void Cli_WithValidUser_DisplaysActivityUsingLimit()
    {
        var result = Run(StubHttpMessageHandler.Json(EventsJson), "octocat", "--limit", "2");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Recent activity for 'octocat' (2 events):", result.Output);
        Assert.Contains("Pushed 2 commits to octocat/hello-world", result.Output);
        Assert.Contains("Starred octocat/hello-world", result.Output);
        Assert.Equal(string.Empty, result.Error);
        Assert.Equal("/users/octocat/events?per_page=2", result.Handler.LastRequestUri?.PathAndQuery);
    }

    [Fact]
    public void Cli_WithNoEvents_DisplaysNoActivityMessage()
    {
        var result = Run(StubHttpMessageHandler.Json("[]"), "octocat");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("No recent activity found for 'octocat'.", result.Output);
    }

    [Fact]
    public void Cli_WithUnknownUser_ReportsNotFound()
    {
        var result = Run(StubHttpMessageHandler.Status(HttpStatusCode.NotFound), "ghost");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Error: GitHub user 'ghost' was not found.", result.Error);
    }

    [Fact]
    public void Cli_WhenRateLimited_ReportsRateLimitError()
    {
        var handler = StubHttpMessageHandler.Status(
            HttpStatusCode.Forbidden,
            response => response.Headers.Add("x-ratelimit-remaining", "0"));

        var result = Run(handler, "octocat");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Error: GitHub API rate limit exceeded.", result.Error);
    }

    [Fact]
    public void Cli_WithTypeFilter_DisplaysOnlyMatchingActivity()
    {
        var result = Run(
            StubHttpMessageHandler.Json(EventsJson),
            "octocat",
            "--type",
            "watch");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Starred octocat/hello-world", result.Output);
        Assert.DoesNotContain("Pushed", result.Output);
    }

    [Fact]
    public void Cli_WithInvalidType_ReportsUsageErrorWithoutCallingApi()
    {
        var result = Run(StubHttpMessageHandler.Json(EventsJson), "octocat", "--type", "archived");

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("Error: Invalid event type 'archived'.", result.Error);
        Assert.Equal(0, result.Handler.RequestCount);
    }

    [Fact]
    public void Cli_WithMalformedApiResponse_ReportsInvalidResponse()
    {
        var result = Run(StubHttpMessageHandler.Json("{ broken json"), "octocat");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Error: The GitHub API returned a response that could not be parsed.", result.Error);
    }

    [Fact]
    public void Cli_Help_ShowsUsageWithoutCallingApi()
    {
        var result = Run(StubHttpMessageHandler.Json(EventsJson), "help");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Usage:", result.Output);
        Assert.Equal(0, result.Handler.RequestCount);
    }

    private static CliResult Run(StubHttpMessageHandler handler, params string[] args)
    {
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.github.com/")
        };
        var output = new StringWriter();
        var error = new StringWriter();
        var handlers = new ActivityCommandHandlers(
            new GetUserActivityHandler(new GitHubActivityClient(httpClient)),
            output,
            error);
        var rootCommand = new GitHubActivityCli(handlers, output).BuildRootCommand();
        var exitCode = rootCommand.Parse(args).Invoke();

        return new CliResult(exitCode, output.ToString(), error.ToString(), handler);
    }

    private sealed record CliResult(
        int ExitCode,
        string Output,
        string Error,
        StubHttpMessageHandler Handler);
}