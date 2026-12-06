using System.Text;
using System.Text.RegularExpressions;

using GitHubActivity.Application.Features.Shared;

namespace GitHubActivity.Cli.Commands;

/// <summary>
/// Turns a raw GitHub event into a short, human-readable sentence such as
/// "Pushed 3 commits to owner/repo" or "Starred owner/repo".
/// </summary>
public static class ActivityEventFormatter
{
    private const int MaxTitleLength = 60;

    public static string Format(GitHubUserActivity activity)
    {
        ArgumentNullException.ThrowIfNull(activity);

        var repository = string.IsNullOrWhiteSpace(activity.RepositoryName)
            ? "an unknown repository"
            : activity.RepositoryName;
        var payload = activity.Payload;

        return activity.Type switch
        {
            "PushEvent" => FormatPush(payload, repository),
            "IssuesEvent" => FormatIssues(payload, repository),
            "IssueCommentEvent" => $"Commented on issue{IssueReference(payload.Issue)} in {repository}",
            "PullRequestEvent" => FormatPullRequest(payload, repository),
            "PullRequestReviewEvent" => $"Reviewed pull request{PullRequestReference(payload.PullRequest)} in {repository}",
            "PullRequestReviewCommentEvent" => $"Commented on a pull request review in {repository}",
            "WatchEvent" => $"Starred {repository}",
            "ForkEvent" => payload.Fork is { } fork
                ? $"Forked {repository} to {fork.FullName}"
                : $"Forked {repository}",
            "CreateEvent" => FormatCreate(payload, repository),
            "DeleteEvent" => FormatDelete(payload, repository),
            "ReleaseEvent" => FormatRelease(payload, repository),
            "PublicEvent" => $"Made {repository} public",
            "MemberEvent" => FormatMember(payload, repository),
            "CommitCommentEvent" => $"Commented on a commit in {repository}",
            "GollumEvent" => $"Updated the wiki in {repository}",
            "SponsorshipEvent" => $"Started sponsoring a project in {repository}",
            _ => $"Performed {HumanizeEventType(activity.Type)} activity in {repository}"
        };
    }

    private static string FormatPush(GitHubEventPayload payload, string repository)
    {
        var commitCount = payload.CommitCount ?? 0;
        var branch = string.IsNullOrWhiteSpace(payload.Ref)
            ? null
            : payload.Ref.Replace("refs/heads/", string.Empty, StringComparison.Ordinal);

        return commitCount switch
        {
            0 when branch is not null => $"Pushed to {repository} ({branch})",
            0 => $"Pushed to {repository}",
            1 => $"Pushed 1 commit to {repository}",
            _ => $"Pushed {commitCount} commits to {repository}"
        };
    }

    private static string FormatIssues(GitHubEventPayload payload, string repository)
    {
        var issue = IssueReference(payload.Issue);

        return NormalizeAction(payload.Action) switch
        {
            "opened" => $"Opened a new issue{issue} in {repository}",
            "closed" => $"Closed issue{issue} in {repository}",
            "reopened" => $"Reopened issue{issue} in {repository}",
            _ => $"{Capitalize(payload.Action)} issue{issue} in {repository}"
        };
    }

    private static string FormatPullRequest(GitHubEventPayload payload, string repository)
    {
        var pullRequest = PullRequestReference(payload.PullRequest);
        var action = NormalizeAction(payload.Action);

        return action switch
        {
            "opened" => $"Opened pull request{pullRequest} in {repository}",
            "closed" when payload.PullRequest?.Merged == true =>
                $"Merged pull request{pullRequest} in {repository}",
            "closed" => $"Closed pull request{pullRequest} in {repository}",
            "reopened" => $"Reopened pull request{pullRequest} in {repository}",
            _ => $"{Capitalize(payload.Action)} pull request{pullRequest} in {repository}"
        };
    }

    private static string FormatCreate(GitHubEventPayload payload, string repository)
    {
        return payload.RefType switch
        {
            "repository" => $"Created repository {repository}",
            "branch" => $"Created branch {payload.Ref} in {repository}",
            "tag" => $"Created tag {payload.Ref} in {repository}",
            _ => $"Created {payload.RefType ?? "a reference"} {payload.Ref} in {repository}"
        };
    }

    private static string FormatDelete(GitHubEventPayload payload, string repository)
    {
        return payload.RefType switch
        {
            "branch" => $"Deleted branch {payload.Ref} in {repository}",
            "tag" => $"Deleted tag {payload.Ref} in {repository}",
            _ => $"Deleted {payload.RefType ?? "a reference"} {payload.Ref} in {repository}"
        };
    }

    private static string FormatRelease(GitHubEventPayload payload, string repository)
    {
        var tag = payload.Release?.TagName;
        var release = string.IsNullOrWhiteSpace(tag) ? "a release" : $"release {tag}";

        return NormalizeAction(payload.Action) switch
        {
            "published" => $"Published {release} in {repository}",
            _ => $"{Capitalize(payload.Action)} {release} in {repository}"
        };
    }

    private static string FormatMember(GitHubEventPayload payload, string repository)
    {
        var member = payload.Member?.Login ?? "a collaborator";

        return NormalizeAction(payload.Action) switch
        {
            "added" => $"Added {member} to {repository}",
            "removed" => $"Removed {member} from {repository}",
            _ => $"{Capitalize(payload.Action)} {member} in {repository}"
        };
    }

    private static string IssueReference(GitHubIssueInfo? issue)
    {
        return issue is null
            ? string.Empty
            : $" #{issue.Number} \"{Truncate(issue.Title)}\"";
    }

    private static string PullRequestReference(GitHubPullRequestInfo? pullRequest)
    {
        return pullRequest is null
            ? string.Empty
            : $" #{pullRequest.Number} \"{Truncate(pullRequest.Title)}\"";
    }

    private static string Truncate(string value)
    {
        return value.Length <= MaxTitleLength
            ? value
            : string.Concat(value.AsSpan(0, MaxTitleLength - 1), "…");
    }

    private static string NormalizeAction(string? action)
    {
        return action?.Trim().ToLowerInvariant() ?? string.Empty;
    }

    private static string Capitalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Updated";
        }

        var builder = new StringBuilder(value.Length);
        builder.Append(char.ToUpperInvariant(value[0]));
        builder.Append(value.AsSpan(1));

        return builder.ToString();
    }

    private static string HumanizeEventType(string eventType)
    {
        var name = eventType.EndsWith("Event", StringComparison.Ordinal)
            ? eventType[..^"Event".Length]
            : eventType;

        return Regex.Replace(name, "(?<=[a-z0-9])(?=[A-Z])", " ").ToLowerInvariant();
    }
}