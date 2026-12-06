using ErrorOr;

using GitHubActivity.Application.Features.Shared;

namespace GitHubActivity.Application.Features.GetUserActivity;

/// <summary>
/// Slice: fetch recent public activity for a GitHub user. Owns username and
/// limit validation and applies the optional event-type filter.
/// </summary>
public sealed class GetUserActivityHandler
{
    private readonly IGitHubActivityClient _client;

    public GetUserActivityHandler(IGitHubActivityClient client)
    {
        ArgumentNullException.ThrowIfNull(client);

        _client = client;
    }

    public async Task<ErrorOr<IReadOnlyList<GitHubUserActivity>>> HandleAsync(
        string username,
        GetUserActivityRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return Error.Validation(
                code: "github.username.empty",
                description: "GitHub username cannot be empty.");
        }

        var normalizedUsername = username.Trim();

        if (!GitHubUsername.IsValid(normalizedUsername))
        {
            return Error.Validation(
                code: "github.username.invalid",
                description: $"'{normalizedUsername}' is not a valid GitHub username.");
        }

        var effectiveRequest = request ?? GetUserActivityRequest.Default;

        if (effectiveRequest.Limit is < 1 or > GetUserActivityRequest.MaxLimit)
        {
            return Error.Validation(
                code: "github.limit.invalid",
                description: $"Limit must be between 1 and {GetUserActivityRequest.MaxLimit}.");
        }

        var result = await _client.GetRecentEventsAsync(
            normalizedUsername,
            effectiveRequest.Limit,
            cancellationToken);

        if (result.IsError)
        {
            return result.Errors;
        }

        IReadOnlyList<GitHubUserActivity> activities = result.Value;

        if (!string.IsNullOrWhiteSpace(effectiveRequest.EventType))
        {
            activities = activities
                .Where(activity => string.Equals(
                    activity.Type,
                    effectiveRequest.EventType,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return ErrorOrFactory.From(activities);
    }
}