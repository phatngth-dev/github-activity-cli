using System.Text.RegularExpressions;

namespace GitHubActivity.Application.Features.Shared;

/// <summary>
/// GitHub username rules: 1-39 characters, letters, digits and single hyphens,
/// and the name cannot start or end with a hyphen.
/// </summary>
public static partial class GitHubUsername
{
    public const int MaxLength = 39;

    public static bool IsValid(string value)
    {
        return !string.IsNullOrWhiteSpace(value) && UsernamePattern().IsMatch(value);
    }

    [GeneratedRegex("^(?!-)(?!.*--)[A-Za-z0-9-]{1,39}(?<!-)$")]
    private static partial Regex UsernamePattern();
}