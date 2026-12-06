using GitHubActivity.Application.Features.Shared;
using GitHubActivity.Cli.Commands;
using GitHubActivity.Cli.Tests.Fakes;

namespace GitHubActivity.Cli.Tests.Commands;

public class ActivityEventFormatterTests
{
    [Fact]
    public void Format_PushEvent_WithSeveralCommits()
    {
        var activity = GitHubActivityFactory.Create(
            type: "PushEvent",
            payload: new GitHubEventPayload { CommitCount = 3, Ref = "refs/heads/main" });

        var description = ActivityEventFormatter.Format(activity);

        Assert.Equal("Pushed 3 commits to octocat/hello-world", description);
    }

    [Fact]
    public void Format_PushEvent_WithOneCommit()
    {
        var activity = GitHubActivityFactory.Create(
            type: "PushEvent",
            payload: new GitHubEventPayload { CommitCount = 1 });

        var description = ActivityEventFormatter.Format(activity);

        Assert.Equal("Pushed 1 commit to octocat/hello-world", description);
    }

    [Fact]
    public void Format_PushEvent_WithoutCommitCount_FallsBackToBranch()
    {
        var activity = GitHubActivityFactory.Create(
            type: "PushEvent",
            payload: new GitHubEventPayload { Ref = "refs/heads/main" });

        var description = ActivityEventFormatter.Format(activity);

        Assert.Equal("Pushed to octocat/hello-world (main)", description);
    }

    [Fact]
    public void Format_IssuesEvent_WithOpenedAction()
    {
        var activity = GitHubActivityFactory.Create(
            type: "IssuesEvent",
            payload: new GitHubEventPayload
            {
                Action = "opened",
                Issue = new GitHubIssueInfo(12, "Fix login")
            });

        var description = ActivityEventFormatter.Format(activity);

        Assert.Equal(
            "Opened a new issue #12 \"Fix login\" in octocat/hello-world",
            description);
    }

    [Fact]
    public void Format_IssuesEvent_WithClosedAction()
    {
        var activity = GitHubActivityFactory.Create(
            type: "IssuesEvent",
            payload: new GitHubEventPayload
            {
                Action = "closed",
                Issue = new GitHubIssueInfo(12, "Fix login")
            });

        var description = ActivityEventFormatter.Format(activity);

        Assert.Equal(
            "Closed issue #12 \"Fix login\" in octocat/hello-world",
            description);
    }

    [Fact]
    public void Format_IssueCommentEvent()
    {
        var activity = GitHubActivityFactory.Create(
            type: "IssueCommentEvent",
            payload: new GitHubEventPayload
            {
                Action = "created",
                Issue = new GitHubIssueInfo(12, "Fix login")
            });

        var description = ActivityEventFormatter.Format(activity);

        Assert.Equal(
            "Commented on issue #12 \"Fix login\" in octocat/hello-world",
            description);
    }

    [Fact]
    public void Format_PullRequestEvent_WhenMerged()
    {
        var activity = GitHubActivityFactory.Create(
            type: "PullRequestEvent",
            payload: new GitHubEventPayload
            {
                Action = "closed",
                PullRequest = new GitHubPullRequestInfo(7, "Add feature", Merged: true)
            });

        var description = ActivityEventFormatter.Format(activity);

        Assert.Equal(
            "Merged pull request #7 \"Add feature\" in octocat/hello-world",
            description);
    }

    [Fact]
    public void Format_PullRequestEvent_WhenOpened()
    {
        var activity = GitHubActivityFactory.Create(
            type: "PullRequestEvent",
            payload: new GitHubEventPayload
            {
                Action = "opened",
                PullRequest = new GitHubPullRequestInfo(7, "Add feature", Merged: false)
            });

        var description = ActivityEventFormatter.Format(activity);

        Assert.Equal(
            "Opened pull request #7 \"Add feature\" in octocat/hello-world",
            description);
    }

    [Fact]
    public void Format_IssuesEvent_WithoutIssueDetails_StillReadsNaturally()
    {
        var activity = GitHubActivityFactory.Create(
            type: "IssuesEvent",
            payload: new GitHubEventPayload { Action = "opened" });

        var description = ActivityEventFormatter.Format(activity);

        Assert.Equal(
            "Opened a new issue in octocat/hello-world",
            description);
    }

    [Fact]
    public void Format_PullRequestEvent_WithoutDetails_StillReadsNaturally()
    {
        var activity = GitHubActivityFactory.Create(
            type: "PullRequestEvent",
            payload: new GitHubEventPayload { Action = "opened" });

        var description = ActivityEventFormatter.Format(activity);

        Assert.Equal(
            "Opened pull request in octocat/hello-world",
            description);
    }

    [Fact]
    public void Format_WatchEvent()
    {
        var activity = GitHubActivityFactory.Create(type: "WatchEvent");

        var description = ActivityEventFormatter.Format(activity);

        Assert.Equal("Starred octocat/hello-world", description);
    }

    [Fact]
    public void Format_ForkEvent()
    {
        var activity = GitHubActivityFactory.Create(
            type: "ForkEvent",
            payload: new GitHubEventPayload
            {
                Fork = new GitHubForkInfo("someone/hello-world")
            });

        var description = ActivityEventFormatter.Format(activity);

        Assert.Equal(
            "Forked octocat/hello-world to someone/hello-world",
            description);
    }

    [Fact]
    public void Format_CreateEvent_ForBranch()
    {
        var activity = GitHubActivityFactory.Create(
            type: "CreateEvent",
            payload: new GitHubEventPayload
            {
                RefType = "branch",
                Ref = "feature/login"
            });

        var description = ActivityEventFormatter.Format(activity);

        Assert.Equal(
            "Created branch feature/login in octocat/hello-world",
            description);
    }

    [Fact]
    public void Format_DeleteEvent_ForTag()
    {
        var activity = GitHubActivityFactory.Create(
            type: "DeleteEvent",
            payload: new GitHubEventPayload
            {
                RefType = "tag",
                Ref = "v1.0.0"
            });

        var description = ActivityEventFormatter.Format(activity);

        Assert.Equal(
            "Deleted tag v1.0.0 in octocat/hello-world",
            description);
    }

    [Fact]
    public void Format_ReleaseEvent()
    {
        var activity = GitHubActivityFactory.Create(
            type: "ReleaseEvent",
            payload: new GitHubEventPayload
            {
                Action = "published",
                Release = new GitHubReleaseInfo("v1.2.0", "Version 1.2.0")
            });

        var description = ActivityEventFormatter.Format(activity);

        Assert.Equal(
            "Published release v1.2.0 in octocat/hello-world",
            description);
    }

    [Fact]
    public void Format_MemberEvent()
    {
        var activity = GitHubActivityFactory.Create(
            type: "MemberEvent",
            payload: new GitHubEventPayload
            {
                Action = "added",
                Member = new GitHubMemberInfo("new-collaborator")
            });

        var description = ActivityEventFormatter.Format(activity);

        Assert.Equal(
            "Added new-collaborator to octocat/hello-world",
            description);
    }

    [Fact]
    public void Format_UnknownEvent_FallsBackToHumanizedType()
    {
        var activity = GitHubActivityFactory.Create(type: "TeamAddEvent");

        var description = ActivityEventFormatter.Format(activity);

        Assert.Equal(
            "Performed team add activity in octocat/hello-world",
            description);
    }

    [Fact]
    public void Format_IssueWithLongTitle_TruncatesTitle()
    {
        var title = new string('x', 100);
        var activity = GitHubActivityFactory.Create(
            type: "IssuesEvent",
            payload: new GitHubEventPayload
            {
                Action = "opened",
                Issue = new GitHubIssueInfo(1, title)
            });

        var description = ActivityEventFormatter.Format(activity);

        Assert.Contains("…", description);
        Assert.DoesNotContain(title, description);
    }

    [Fact]
    public void Format_NullActivity_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => ActivityEventFormatter.Format(null!));
    }
}