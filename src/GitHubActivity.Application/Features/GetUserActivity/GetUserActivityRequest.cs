namespace GitHubActivity.Application.Features.GetUserActivity;

/// <summary>
/// Input for a user-activity query. The event type filter is optional and is
/// matched against GitHub event names such as <c>PushEvent</c>.
/// </summary>
public sealed record GetUserActivityRequest
{
    public const int DefaultLimit = 30;
    public const int MaxLimit = 100;

    public int Limit { get; init; } = DefaultLimit;

    public string? EventType { get; init; }

    public static GetUserActivityRequest Default { get; } = new();
}