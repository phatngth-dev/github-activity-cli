using GitHubActivity.Cli.Commands;

namespace GitHubActivity.Cli.Tests.Commands;

public class ActivityFilterParserTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("all")]
    [InlineData("ALL")]
    public void Parse_WithoutFilter_ReturnsAll(string? value)
    {
        var result = ActivityFilterParser.Parse(value);

        Assert.False(result.IsError);
        Assert.Null(result.Value);
    }

    [Theory]
    [InlineData("push", "PushEvent")]
    [InlineData("issues", "IssuesEvent")]
    [InlineData("issue", "IssuesEvent")]
    [InlineData("pr", "PullRequestEvent")]
    [InlineData("pull-request", "PullRequestEvent")]
    [InlineData("star", "WatchEvent")]
    [InlineData("watch", "WatchEvent")]
    [InlineData("fork", "ForkEvent")]
    [InlineData("create", "CreateEvent")]
    [InlineData("delete", "DeleteEvent")]
    [InlineData("release", "ReleaseEvent")]
    [InlineData("comment", "IssueCommentEvent")]
    [InlineData("wiki", "GollumEvent")]
    public void Parse_WithFriendlyAlias_ReturnsCanonicalEventType(string value, string expected)
    {
        var result = ActivityFilterParser.Parse(value);

        Assert.False(result.IsError);
        Assert.Equal(expected, result.Value);
    }

    [Theory]
    [InlineData("PushEvent", "PushEvent")]
    [InlineData("pushevent", "PushEvent")]
    [InlineData("WatchEvent", "WatchEvent")]
    [InlineData("watchEvent", "WatchEvent")]
    public void Parse_WithGitHubEventName_ReturnsCanonicalEventType(string value, string expected)
    {
        var result = ActivityFilterParser.Parse(value);

        Assert.False(result.IsError);
        Assert.Equal(expected, result.Value);
    }

    [Fact]
    public void Parse_WithFutureGitHubEventName_AcceptsIt()
    {
        var result = ActivityFilterParser.Parse("followevent");

        Assert.False(result.IsError);
        Assert.Equal("Followevent", result.Value);
    }

    [Fact]
    public void Parse_WithUnknownFilter_ReturnsUsageError()
    {
        var result = ActivityFilterParser.Parse("archived");

        Assert.True(result.IsError);
        var error = Assert.Single(result.Errors);
        Assert.Equal("usage.type.invalid", error.Code);
        Assert.Equal(400, error.NumericType);
        Assert.Contains("Invalid event type 'archived'.", error.Description);
    }
}