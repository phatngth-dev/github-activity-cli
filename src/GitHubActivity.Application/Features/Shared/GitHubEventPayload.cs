namespace GitHubActivity.Application.Features.Shared;

/// <summary>
/// The subset of a GitHub event payload that the CLI uses to build human-readable
/// descriptions. GitHub returns a different payload per event type, so most
/// members are optional.
/// </summary>
public sealed record GitHubEventPayload
{
    public string? Action { get; init; }

    public string? Ref { get; init; }

    public string? RefType { get; init; }

    /// <summary>Number of commits in a <c>PushEvent</c>.</summary>
    public int? CommitCount { get; init; }

    public GitHubIssueInfo? Issue { get; init; }

    public GitHubPullRequestInfo? PullRequest { get; init; }

    public GitHubForkInfo? Fork { get; init; }

    public GitHubReleaseInfo? Release { get; init; }

    public GitHubMemberInfo? Member { get; init; }
}

public sealed record GitHubIssueInfo(int Number, string Title);

public sealed record GitHubPullRequestInfo(int Number, string Title, bool Merged);

public sealed record GitHubForkInfo(string FullName);

public sealed record GitHubReleaseInfo(string TagName, string? Name);

public sealed record GitHubMemberInfo(string Login);