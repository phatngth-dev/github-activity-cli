using ErrorOr;

namespace GitHubActivity.Application.Features.Shared;

/// <summary>
/// Fetches public events for a GitHub user. Implemented in the infrastructure
/// layer; application handlers depend only on this contract.
/// </summary>
public interface IGitHubActivityClient
{
    Task<ErrorOr<IReadOnlyList<GitHubUserActivity>>> GetRecentEventsAsync(
        string username,
        int limit,
        CancellationToken cancellationToken = default);
}