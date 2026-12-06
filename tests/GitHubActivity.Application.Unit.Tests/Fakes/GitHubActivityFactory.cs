using GitHubActivity.Application.Features.Shared;

namespace GitHubActivity.Application.Unit.Tests.Fakes;

public static class GitHubActivityFactory
{
    public static GitHubUserActivity Create(
        string type = "PushEvent",
        string repository = "octocat/hello-world",
        DateTimeOffset? createdAt = null,
        GitHubEventPayload? payload = null,
        string actorLogin = "octocat")
    {
        return new GitHubUserActivity
        {
            Id = "1",
            Type = type,
            ActorLogin = actorLogin,
            RepositoryName = repository,
            CreatedAt = createdAt ?? new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero),
            Payload = payload ?? new GitHubEventPayload()
        };
    }
}