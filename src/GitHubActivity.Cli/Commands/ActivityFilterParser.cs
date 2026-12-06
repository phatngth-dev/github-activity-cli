using ErrorOr;

namespace GitHubActivity.Cli.Commands;

/// <summary>
/// Converts friendly CLI filter names into GitHub event names. A <c>null</c>
/// value means "all event types".
/// </summary>
public static class ActivityFilterParser
{
    private static readonly Dictionary<string, string?> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["all"] = null,
        ["push"] = "PushEvent",
        ["issue"] = "IssuesEvent",
        ["issues"] = "IssuesEvent",
        ["pull-request"] = "PullRequestEvent",
        ["pull"] = "PullRequestEvent",
        ["pr"] = "PullRequestEvent",
        ["review"] = "PullRequestReviewEvent",
        ["review-comment"] = "PullRequestReviewCommentEvent",
        ["watch"] = "WatchEvent",
        ["star"] = "WatchEvent",
        ["fork"] = "ForkEvent",
        ["create"] = "CreateEvent",
        ["delete"] = "DeleteEvent",
        ["release"] = "ReleaseEvent",
        ["public"] = "PublicEvent",
        ["member"] = "MemberEvent",
        ["comment"] = "IssueCommentEvent",
        ["issue-comment"] = "IssueCommentEvent",
        ["commit-comment"] = "CommitCommentEvent",
        ["wiki"] = "GollumEvent",
        ["gollum"] = "GollumEvent",
        ["sponsorship"] = "SponsorshipEvent"
    };

    private static readonly string[] KnownEventTypes =
    [
        "PushEvent",
        "IssuesEvent",
        "IssueCommentEvent",
        "PullRequestEvent",
        "PullRequestReviewEvent",
        "PullRequestReviewCommentEvent",
        "WatchEvent",
        "ForkEvent",
        "CreateEvent",
        "DeleteEvent",
        "ReleaseEvent",
        "PublicEvent",
        "MemberEvent",
        "CommitCommentEvent",
        "GollumEvent",
        "SponsorshipEvent",
        "TeamAddEvent"
    ];

    public static ErrorOr<string?> Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return (string?)null;
        }

        var trimmed = value.Trim();

        if (Aliases.TryGetValue(trimmed, out var aliasedEventType))
        {
            return aliasedEventType;
        }

        var knownEventType = KnownEventTypes.FirstOrDefault(
            candidate => string.Equals(candidate, trimmed, StringComparison.OrdinalIgnoreCase));

        if (knownEventType is not null)
        {
            return knownEventType;
        }

        // Accept any future GitHub event name without shipping a new release.
        if (trimmed.Length > "Event".Length &&
            trimmed.EndsWith("Event", StringComparison.OrdinalIgnoreCase) &&
            trimmed.All(char.IsLetter))
        {
            return char.ToUpperInvariant(trimmed[0]) + trimmed[1..];
        }

        return Error.Custom(
            400,
            "usage.type.invalid",
            $"Invalid event type '{value}'. Use push, issues, pull-request, watch, fork, create, delete, " +
            "release, public, member, comment, wiki, all, or a GitHub event name such as PushEvent.");
    }
}