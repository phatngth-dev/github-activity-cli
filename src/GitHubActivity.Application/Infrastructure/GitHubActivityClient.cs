using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

using ErrorOr;

using GitHubActivity.Application.Features.Shared;

namespace GitHubActivity.Application.Infrastructure;

/// <summary>
/// GitHub REST API adapter. Uses only <see cref="HttpClient"/> and
/// <c>System.Text.Json</c> from the base class library, as required by the
/// project brief. HTTP failures are translated into <see cref="ErrorOr{T}"/>
/// errors so the CLI never has to catch transport exceptions.
/// </summary>
public sealed class GitHubActivityClient : IGitHubActivityClient
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;

    public GitHubActivityClient(HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);

        _httpClient = httpClient;
    }

    public async Task<ErrorOr<IReadOnlyList<GitHubUserActivity>>> GetRecentEventsAsync(
        string username,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var requestUri = $"users/{Uri.EscapeDataString(username)}/events?per_page={limit}";

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
            request.Headers.Accept.ParseAdd("application/vnd.github+json");
            request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
            request.Headers.UserAgent.ParseAdd("github-activity-cli/1.0");

            using var response = await _httpClient
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return Error.NotFound(
                    code: "github.user.not_found",
                    description: $"GitHub user '{username}' was not found.");
            }

            if (IsRateLimited(response))
            {
                return Error.Custom(429, "github.rate_limited", BuildRateLimitMessage(response));
            }

            if (!response.IsSuccessStatusCode)
            {
                return Error.Custom(
                    502,
                    "github.api.failed",
                    $"The GitHub API returned {(int)response.StatusCode} ({response.ReasonPhrase}).");
            }

            await using var stream = await response.Content
                .ReadAsStreamAsync(cancellationToken)
                .ConfigureAwait(false);

            var events = await JsonSerializer
                .DeserializeAsync<List<GitHubEventResponse>>(stream, SerializerOptions, cancellationToken)
                .ConfigureAwait(false);

            if (events is null)
            {
                return Error.Custom(
                    502,
                    "github.response.invalid",
                    "The GitHub API returned an empty response body.");
            }

            return ErrorOrFactory.From<IReadOnlyList<GitHubUserActivity>>(
                events.Select(Map).ToList());
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Error.Custom(
                504,
                "github.timeout",
                "The request to the GitHub API timed out.");
        }
        catch (HttpRequestException exception)
        {
            return Error.Custom(
                502,
                "github.network.failed",
                $"Could not reach the GitHub API: {exception.Message}");
        }
        catch (JsonException)
        {
            return Error.Custom(
                502,
                "github.response.invalid",
                "The GitHub API returned a response that could not be parsed.");
        }
    }

    private static bool IsRateLimited(HttpResponseMessage response)
    {
        if (response.StatusCode is not (HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests))
        {
            return false;
        }

        if (response.Headers.TryGetValues("x-ratelimit-remaining", out var remaining) &&
            remaining.FirstOrDefault() == "0")
        {
            return true;
        }

        return response.StatusCode == HttpStatusCode.TooManyRequests ||
            response.Headers.Contains("Retry-After");
    }

    private static string BuildRateLimitMessage(HttpResponseMessage response)
    {
        if (response.Headers.TryGetValues("x-ratelimit-reset", out var values) &&
            long.TryParse(values.FirstOrDefault(), out var resetUnixSeconds))
        {
            var resetAt = DateTimeOffset.FromUnixTimeSeconds(resetUnixSeconds);
            return $"GitHub API rate limit exceeded. Try again after {resetAt:yyyy-MM-dd HH:mm:ss} UTC, " +
                "or set the GITHUB_TOKEN environment variable.";
        }

        return "GitHub API rate limit exceeded. Set the GITHUB_TOKEN environment variable to raise the limit.";
    }

    private static GitHubUserActivity Map(GitHubEventResponse response)
    {
        var payload = response.Payload;

        return new GitHubUserActivity
        {
            Id = response.Id ?? string.Empty,
            Type = response.Type ?? "UnknownEvent",
            ActorLogin = response.Actor?.Login ?? string.Empty,
            RepositoryName = response.Repo?.Name ?? "unknown/unknown",
            CreatedAt = response.CreatedAt,
            Payload = new GitHubEventPayload
            {
                Action = payload?.Action,
                Ref = payload?.Ref,
                RefType = payload?.RefType,
                CommitCount = payload?.Size ?? payload?.Commits?.Length,
                Issue = payload?.Issue is { } issue
                    ? new GitHubIssueInfo(issue.Number, issue.Title ?? string.Empty)
                    : null,
                PullRequest = payload?.PullRequest is { } pullRequest
                    ? new GitHubPullRequestInfo(
                        pullRequest.Number,
                        pullRequest.Title ?? string.Empty,
                        pullRequest.Merged)
                    : null,
                Fork = payload?.Forkee?.FullName is { } fullName
                    ? new GitHubForkInfo(fullName)
                    : null,
                Release = payload?.Release?.TagName is { } tagName
                    ? new GitHubReleaseInfo(tagName, payload.Release.Name)
                    : null,
                Member = payload?.Member?.Login is { } login
                    ? new GitHubMemberInfo(login)
                    : null
            }
        };
    }
}

internal sealed class GitHubEventResponse
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("actor")]
    public GitHubActorResponse? Actor { get; set; }

    [JsonPropertyName("repo")]
    public GitHubRepositoryResponse? Repo { get; set; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; set; }

    [JsonPropertyName("payload")]
    public GitHubEventPayloadResponse? Payload { get; set; }
}

internal sealed class GitHubActorResponse
{
    [JsonPropertyName("login")]
    public string? Login { get; set; }
}

internal sealed class GitHubRepositoryResponse
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

internal sealed class GitHubEventPayloadResponse
{
    [JsonPropertyName("action")]
    public string? Action { get; set; }

    [JsonPropertyName("ref")]
    public string? Ref { get; set; }

    [JsonPropertyName("ref_type")]
    public string? RefType { get; set; }

    [JsonPropertyName("size")]
    public int? Size { get; set; }

    [JsonPropertyName("commits")]
    public JsonElement[]? Commits { get; set; }

    [JsonPropertyName("issue")]
    public GitHubIssueResponse? Issue { get; set; }

    [JsonPropertyName("pull_request")]
    public GitHubPullRequestResponse? PullRequest { get; set; }

    [JsonPropertyName("forkee")]
    public GitHubForkeeResponse? Forkee { get; set; }

    [JsonPropertyName("release")]
    public GitHubReleaseResponse? Release { get; set; }

    [JsonPropertyName("member")]
    public GitHubMemberResponse? Member { get; set; }
}

internal sealed class GitHubIssueResponse
{
    [JsonPropertyName("number")]
    public int Number { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }
}

internal sealed class GitHubPullRequestResponse
{
    [JsonPropertyName("number")]
    public int Number { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("merged")]
    public bool Merged { get; set; }
}

internal sealed class GitHubForkeeResponse
{
    [JsonPropertyName("full_name")]
    public string? FullName { get; set; }
}

internal sealed class GitHubReleaseResponse
{
    [JsonPropertyName("tag_name")]
    public string? TagName { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

internal sealed class GitHubMemberResponse
{
    [JsonPropertyName("login")]
    public string? Login { get; set; }
}