using ErrorOr;

using GitHubActivity.Application.Features.GetUserActivity;
using GitHubActivity.Application.Features.Shared;

namespace GitHubActivity.Cli.Commands;

/// <summary>
/// CLI adapter: applies CLI-level filter parsing, calls the application handler
/// and renders its <see cref="ErrorOr{T}"/> result.
/// </summary>
public sealed class ActivityCommandHandlers
{
    private readonly GetUserActivityHandler _getUserActivity;
    private readonly TextWriter _output;
    private readonly TextWriter _error;

    public ActivityCommandHandlers(
        GetUserActivityHandler getUserActivity,
        TextWriter output,
        TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(getUserActivity);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        _getUserActivity = getUserActivity;
        _output = output;
        _error = error;
    }

    public async Task<int> ShowAsync(
        string username,
        int limit,
        string? eventType,
        CancellationToken cancellationToken = default)
    {
        var filter = ActivityFilterParser.Parse(eventType);

        if (filter.IsError)
        {
            return Fail(filter.Errors);
        }

        var request = new GetUserActivityRequest
        {
            Limit = limit,
            EventType = filter.Value
        };

        var result = await _getUserActivity.HandleAsync(username, request, cancellationToken);

        return result.Match(
            activities =>
            {
                Display(username.Trim(), activities, filter.Value);
                return 0;
            },
            Fail);
    }

    private void Display(
        string username,
        IReadOnlyList<GitHubUserActivity> activities,
        string? eventType)
    {
        if (activities.Count == 0)
        {
            _output.WriteLine(eventType is null
                ? $"No recent activity found for '{username}'."
                : $"No recent activity of type '{eventType}' found for '{username}'.");
            return;
        }

        var eventLabel = activities.Count == 1 ? "event" : "events";
        _output.WriteLine($"Recent activity for '{username}' ({activities.Count} {eventLabel}):");
        _output.WriteLine();

        const string occurredHeader = "OCCURRED (UTC)";
        const string activityHeader = "ACTIVITY";

        var rows = activities
            .OrderByDescending(activity => activity.CreatedAt)
            .Select(activity => new[]
            {
                activity.CreatedAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss"),
                ActivityEventFormatter.Format(activity)
            })
            .ToList();

        var occurredWidth = Math.Max(occurredHeader.Length, rows.Max(row => row[0].Length));

        WriteRow([occurredHeader, activityHeader], occurredWidth);
        WriteRow([new string('-', occurredWidth), new string('-', activityHeader.Length)], occurredWidth);

        foreach (var row in rows)
        {
            WriteRow(row, occurredWidth);
        }
    }

    private void WriteRow(IReadOnlyList<string> values, int occurredWidth)
    {
        _output.WriteLine($"{values[0].PadRight(occurredWidth)}  {values[1]}");
    }

    private int Fail(List<Error> errors)
    {
        if (errors.Count == 0)
        {
            _error.WriteLine("Error: An unknown error occurred.");
            return 1;
        }

        var error = errors[0];
        _error.WriteLine($"Error: {error.Description}");

        return error.NumericType == 400 ? 2 : 1;
    }
}