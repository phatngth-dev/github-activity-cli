using ErrorOr;

using GitHubActivity.Application.Features.GetUserActivity;
using GitHubActivity.Application.Unit.Tests.Fakes;

namespace GitHubActivity.Application.Unit.Tests.Features.GetUserActivity;

public class GetUserActivityHandlerTests
{
    [Fact]
    public async Task HandleAsync_WithEmptyUsername_ReturnsValidationError()
    {
        var client = new StubGitHubActivityClient();
        var handler = new GetUserActivityHandler(client);

        var result = await handler.HandleAsync("   ");

        Assert.True(result.IsError);
        var error = Assert.Single(result.Errors);
        Assert.Equal("github.username.empty", error.Code);
        Assert.Equal(0, client.CallCount);
    }

    [Theory]
    [InlineData("-octocat")]
    [InlineData("octocat-")]
    [InlineData("octo_cat")]
    [InlineData("octo cat")]
    [InlineData("octo--cat")]
    public async Task HandleAsync_WithInvalidUsername_ReturnsValidationError(string username)
    {
        var client = new StubGitHubActivityClient();
        var handler = new GetUserActivityHandler(client);

        var result = await handler.HandleAsync(username);

        Assert.True(result.IsError);
        var error = Assert.Single(result.Errors);
        Assert.Equal("github.username.invalid", error.Code);
        Assert.Equal(0, client.CallCount);
    }

    [Fact]
    public async Task HandleAsync_WithUsernameLongerThanThirtyNineCharacters_ReturnsValidationError()
    {
        var client = new StubGitHubActivityClient();
        var handler = new GetUserActivityHandler(client);

        var result = await handler.HandleAsync(new string('a', 40));

        Assert.True(result.IsError);
        Assert.Equal("github.username.invalid", result.Errors[0].Code);
    }

    [Fact]
    public async Task HandleAsync_TrimsUsernameBeforeCallingClient()
    {
        var client = new StubGitHubActivityClient();
        var handler = new GetUserActivityHandler(client);

        var result = await handler.HandleAsync("  octocat  ");

        Assert.False(result.IsError);
        Assert.Equal("octocat", client.LastUsername);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public async Task HandleAsync_WithLimitOutOfRange_ReturnsValidationError(int limit)
    {
        var client = new StubGitHubActivityClient();
        var handler = new GetUserActivityHandler(client);

        var result = await handler.HandleAsync(
            "octocat",
            new GetUserActivityRequest { Limit = limit });

        Assert.True(result.IsError);
        var error = Assert.Single(result.Errors);
        Assert.Equal("github.limit.invalid", error.Code);
        Assert.Equal(0, client.CallCount);
    }

    [Fact]
    public async Task HandleAsync_WithoutRequest_UsesDefaultLimit()
    {
        var client = new StubGitHubActivityClient();
        var handler = new GetUserActivityHandler(client);

        var result = await handler.HandleAsync("octocat");

        Assert.False(result.IsError);
        Assert.Equal(GetUserActivityRequest.DefaultLimit, client.LastLimit);
    }

    [Fact]
    public async Task HandleAsync_WithoutFilter_ReturnsEveryActivity()
    {
        var activities = new[]
        {
            GitHubActivityFactory.Create(type: "PushEvent"),
            GitHubActivityFactory.Create(type: "WatchEvent")
        };
        var handler = new GetUserActivityHandler(new StubGitHubActivityClient(activities));

        var result = await handler.HandleAsync(
            "octocat",
            new GetUserActivityRequest { Limit = 10 });

        Assert.False(result.IsError);
        Assert.Equal(2, result.Value.Count);
    }

    [Fact]
    public async Task HandleAsync_WithEventTypeFilter_ReturnsOnlyMatchingActivities()
    {
        var push = GitHubActivityFactory.Create(type: "PushEvent");
        var watch = GitHubActivityFactory.Create(type: "WatchEvent");
        var handler = new GetUserActivityHandler(
            new StubGitHubActivityClient(push, watch));

        var result = await handler.HandleAsync(
            "octocat",
            new GetUserActivityRequest { Limit = 10, EventType = "watchevent" });

        Assert.False(result.IsError);
        var activity = Assert.Single(result.Value);
        Assert.Equal("WatchEvent", activity.Type);
    }

    [Fact]
    public async Task HandleAsync_WhenClientFails_PropagatesTheError()
    {
        var error = Error.Custom(503, "github.api.failed", "The GitHub API is unavailable.");
        var handler = new GetUserActivityHandler(new StubGitHubActivityClient(error));

        var result = await handler.HandleAsync("octocat");

        Assert.True(result.IsError);
        var returnedError = Assert.Single(result.Errors);
        Assert.Equal("github.api.failed", returnedError.Code);
        Assert.Equal("The GitHub API is unavailable.", returnedError.Description);
    }
}