namespace GitHubActivity.Application.Features.Shared;

/// <summary>
/// A single public event from a GitHub user's activity feed.
/// </summary>
public sealed record GitHubUserActivity
{
    public required string Id { get; init; }

    /// <summary>The GitHub event name, for example <c>PushEvent</c> or <c>WatchEvent</c>.</summary>
    public required string Type { get; init; }

    public required string ActorLogin { get; init; }

    /// <summary>The repository in <c>owner/name</c> form.</summary>
    public required string RepositoryName { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required GitHubEventPayload Payload { get; init; }
}