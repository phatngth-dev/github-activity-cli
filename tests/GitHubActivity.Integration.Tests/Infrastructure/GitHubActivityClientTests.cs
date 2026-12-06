using System.Net;

using GitHubActivity.Application.Infrastructure;
using GitHubActivity.IntegrationTests.TestSupport;

namespace GitHubActivity.IntegrationTests.Infrastructure;

public class GitHubActivityClientTests
{
    private const string EventsJson = """
        [
          {
            "id": "1",
            "type": "PushEvent",
            "actor": { "login": "octocat" },
            "repo": { "name": "octocat/hello-world" },
            "payload": {
              "ref": "refs/heads/main",
              "size": 3
            },
            "created_at": "2026-01-02T03:04:05Z"
          },
          {
            "id": "2",
            "type": "IssuesEvent",
            "actor": { "login": "octocat" },
            "repo": { "name": "octocat/hello-world" },
            "payload": {
              "action": "opened",
              "issue": { "number": 12, "title": "Fix login" }
            },
            "created_at": "2026-01-02T02:00:00Z"
          },
          {
            "id": "3",
            "type": "PullRequestEvent",
            "actor": { "login": "octocat" },
            "repo": { "name": "octocat/hello-world" },
            "payload": {
              "action": "closed",
              "pull_request": { "number": 7, "title": "Add feature", "merged": true }
            },
            "created_at": "2026-01-01T12:00:00Z"
          },
          {
            "id": "4",
            "type": "WatchEvent",
            "actor": { "login": "octocat" },
            "repo": { "name": "octocat/hello-world" },
            "payload": { "action": "started" },
            "created_at": "2026-01-01T11:00:00Z"
          },
          {
            "id": "5",
            "type": "ForkEvent",
            "actor": { "login": "octocat" },
            "repo": { "name": "octocat/hello-world" },
            "payload": { "forkee": { "full_name": "someone/hello-world" } },
            "created_at": "2026-01-01T10:00:00Z"
          },
          {
            "id": "6",
            "type": "CreateEvent",
            "actor": { "login": "octocat" },
            "repo": { "name": "octocat/hello-world" },
            "payload": { "ref": "v1.0.0", "ref_type": "tag" },
            "created_at": "2026-01-01T09:00:00Z"
          },
          {
            "id": "7",
            "type": "ReleaseEvent",
            "actor": { "login": "octocat" },
            "repo": { "name": "octocat/hello-world" },
            "payload": {
              "action": "published",
              "release": { "tag_name": "v1.0.0", "name": "Version 1.0.0" }
            },
            "created_at": "2026-01-01T08:00:00Z"
          },
          {
            "id": "8",
            "type": "MemberEvent",
            "actor": { "login": "octocat" },
            "repo": { "name": "octocat/hello-world" },
            "payload": { "action": "added", "member": { "login": "newbie" } },
            "created_at": "2026-01-01T07:00:00Z"
          },
          {
            "id": "9",
            "type": "PushEvent",
            "actor": { "login": "octocat" },
            "repo": { "name": "octocat/hello-world" },
            "payload": {
              "ref": "refs/heads/dev",
              "commits": [ {}, {} ]
            },
            "created_at": "2026-01-01T06:00:00Z"
          }
        ]
        """;

    [Fact]
    public async Task GetRecentEventsAsync_MapsGitHubResponseAndSendsExpectedRequest()
    {
        var handler = StubHttpMessageHandler.Json(EventsJson);
        using var httpClient = CreateHttpClient(handler);
        var client = new GitHubActivityClient(httpClient);

        var result = await client.GetRecentEventsAsync("octocat", 5);

        Assert.False(result.IsError);
        Assert.Equal(9, result.Value.Count);

        var push = result.Value[0];
        Assert.Equal("1", push.Id);
        Assert.Equal("PushEvent", push.Type);
        Assert.Equal("octocat", push.ActorLogin);
        Assert.Equal("octocat/hello-world", push.RepositoryName);
        Assert.Equal(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), push.CreatedAt);
        Assert.Equal(3, push.Payload.CommitCount);
        Assert.Equal("refs/heads/main", push.Payload.Ref);

        var issue = result.Value[1].Payload;
        Assert.Equal("opened", issue.Action);
        Assert.Equal(12, issue.Issue?.Number);
        Assert.Equal("Fix login", issue.Issue?.Title);

        var pullRequest = result.Value[2].Payload;
        Assert.True(pullRequest.PullRequest?.Merged);
        Assert.Equal(7, pullRequest.PullRequest?.Number);

        Assert.Equal("someone/hello-world", result.Value[4].Payload.Fork?.FullName);
        Assert.Equal("tag", result.Value[5].Payload.RefType);
        Assert.Equal("v1.0.0", result.Value[6].Payload.Release?.TagName);
        Assert.Equal("newbie", result.Value[7].Payload.Member?.Login);
        Assert.Equal(2, result.Value[8].Payload.CommitCount);

        Assert.Equal("/users/octocat/events?per_page=5", handler.LastRequestUri?.PathAndQuery);
        Assert.Contains("application/vnd.github+json", handler.LastAcceptHeader);
        Assert.Equal("2022-11-28", handler.LastApiVersion);
        Assert.Contains("github-activity-cli/1.0", handler.LastUserAgent);
        Assert.Equal(1, handler.RequestCount);
    }

    [Fact]
    public async Task GetRecentEventsAsync_WhenUserDoesNotExist_ReturnsNotFoundError()
    {
        var handler = StubHttpMessageHandler.Status(HttpStatusCode.NotFound);
        using var httpClient = CreateHttpClient(handler);
        var client = new GitHubActivityClient(httpClient);

        var result = await client.GetRecentEventsAsync("ghost", 30);

        Assert.True(result.IsError);
        var error = Assert.Single(result.Errors);
        Assert.Equal("github.user.not_found", error.Code);
        Assert.Equal(ErrorOr.ErrorType.NotFound, error.Type);
        Assert.Contains("GitHub user 'ghost' was not found.", error.Description);
    }

    [Fact]
    public async Task GetRecentEventsAsync_WhenRateLimited_ReturnsRateLimitError()
    {
        var handler = StubHttpMessageHandler.Status(
            HttpStatusCode.Forbidden,
            response =>
            {
                response.Headers.Add("x-ratelimit-remaining", "0");
                response.Headers.Add("x-ratelimit-reset", "1700000000");
            });
        using var httpClient = CreateHttpClient(handler);
        var client = new GitHubActivityClient(httpClient);

        var result = await client.GetRecentEventsAsync("octocat", 30);

        Assert.True(result.IsError);
        var error = Assert.Single(result.Errors);
        Assert.Equal("github.rate_limited", error.Code);
        Assert.Contains("rate limit exceeded", error.Description);
        Assert.Contains("2023-11-14 22:13:20 UTC", error.Description);
    }

    [Fact]
    public async Task GetRecentEventsAsync_WhenTooManyRequests_ReturnsRateLimitError()
    {
        var handler = StubHttpMessageHandler.Status(HttpStatusCode.TooManyRequests);
        using var httpClient = CreateHttpClient(handler);
        var client = new GitHubActivityClient(httpClient);

        var result = await client.GetRecentEventsAsync("octocat", 30);

        Assert.True(result.IsError);
        Assert.Equal("github.rate_limited", result.Errors[0].Code);
    }

    [Fact]
    public async Task GetRecentEventsAsync_WhenServerFails_ReturnsApiError()
    {
        var handler = StubHttpMessageHandler.Status(HttpStatusCode.InternalServerError);
        using var httpClient = CreateHttpClient(handler);
        var client = new GitHubActivityClient(httpClient);

        var result = await client.GetRecentEventsAsync("octocat", 30);

        Assert.True(result.IsError);
        var error = Assert.Single(result.Errors);
        Assert.Equal("github.api.failed", error.Code);
        Assert.Contains("500", error.Description);
    }

    [Fact]
    public async Task GetRecentEventsAsync_WithMalformedJson_ReturnsInvalidResponseError()
    {
        var handler = StubHttpMessageHandler.Json("{ broken json");
        using var httpClient = CreateHttpClient(handler);
        var client = new GitHubActivityClient(httpClient);

        var result = await client.GetRecentEventsAsync("octocat", 30);

        Assert.True(result.IsError);
        var error = Assert.Single(result.Errors);
        Assert.Equal("github.response.invalid", error.Code);
    }

    [Fact]
    public async Task GetRecentEventsAsync_WithNullJsonBody_ReturnsInvalidResponseError()
    {
        var handler = StubHttpMessageHandler.Json("null");
        using var httpClient = CreateHttpClient(handler);
        var client = new GitHubActivityClient(httpClient);

        var result = await client.GetRecentEventsAsync("octocat", 30);

        Assert.True(result.IsError);
        Assert.Equal("github.response.invalid", result.Errors[0].Code);
    }

    [Fact]
    public async Task GetRecentEventsAsync_WhenNetworkFails_ReturnsNetworkError()
    {
        var handler = StubHttpMessageHandler.Throws(new HttpRequestException("Connection refused."));
        using var httpClient = CreateHttpClient(handler);
        var client = new GitHubActivityClient(httpClient);

        var result = await client.GetRecentEventsAsync("octocat", 30);

        Assert.True(result.IsError);
        var error = Assert.Single(result.Errors);
        Assert.Equal("github.network.failed", error.Code);
        Assert.Contains("Connection refused.", error.Description);
    }

    [Fact]
    public async Task GetRecentEventsAsync_WhenRequestTimesOut_ReturnsTimeoutError()
    {
        var handler = StubHttpMessageHandler.Throws(
            new TaskCanceledException("The request timed out."));
        using var httpClient = CreateHttpClient(handler);
        var client = new GitHubActivityClient(httpClient);

        var result = await client.GetRecentEventsAsync("octocat", 30);

        Assert.True(result.IsError);
        var error = Assert.Single(result.Errors);
        Assert.Equal("github.timeout", error.Code);
    }

    [Fact]
    public async Task GetRecentEventsAsync_WhenCallerCancels_ThrowsOperationCanceledException()
    {
        var handler = StubHttpMessageHandler.Throws(new TaskCanceledException());
        using var httpClient = CreateHttpClient(handler);
        var client = new GitHubActivityClient(httpClient);
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => client.GetRecentEventsAsync("octocat", 30, cancellationSource.Token));
    }

    private static HttpClient CreateHttpClient(HttpMessageHandler handler)
    {
        return new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.github.com/")
        };
    }
}