using ErrorOr;

using GitHubActivity.Application.Features.Shared;

namespace GitHubActivity.Application.Unit.Tests.Fakes;

public sealed class StubGitHubActivityClient : IGitHubActivityClient
{
    private readonly Func<string, int, CancellationToken, Task<ErrorOr<IReadOnlyList<GitHubUserActivity>>>> _handler;

    public StubGitHubActivityClient(params GitHubUserActivity[] activities)
        : this((_, _, _) => Task.FromResult(
            ErrorOrFactory.From<IReadOnlyList<GitHubUserActivity>>(activities.ToList())))
    {
    }

    public StubGitHubActivityClient(Error error)
        : this((_, _, _) => Task.FromResult<ErrorOr<IReadOnlyList<GitHubUserActivity>>>(error))
    {
    }

    public StubGitHubActivityClient(
        Func<string, int, CancellationToken, Task<ErrorOr<IReadOnlyList<GitHubUserActivity>>>> handler)
    {
        _handler = handler;
    }

    public string? LastUsername { get; private set; }

    public int? LastLimit { get; private set; }

    public int CallCount { get; private set; }

    public async Task<ErrorOr<IReadOnlyList<GitHubUserActivity>>> GetRecentEventsAsync(
        string username,
        int limit,
        CancellationToken cancellationToken = default)
    {
        CallCount++;
        LastUsername = username;
        LastLimit = limit;

        return await _handler(username, limit, cancellationToken);
    }
}