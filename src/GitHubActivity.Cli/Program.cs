using System.Net.Http.Headers;

using GitHubActivity.Application.Features.GetUserActivity;
using GitHubActivity.Application.Infrastructure;
using GitHubActivity.Cli;
using GitHubActivity.Cli.Commands;

try
{
    using var httpClient = CreateHttpClient();

    var client = new GitHubActivityClient(httpClient);
    var handlers = new ActivityCommandHandlers(
        new GetUserActivityHandler(client),
        Console.Out,
        Console.Error);

    var cli = new GitHubActivityCli(handlers, Console.Out);
    var rootCommand = cli.BuildRootCommand();

    return rootCommand.Parse(args).Invoke();
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("Operation cancelled.");
    return 130;
}
catch (Exception exception)
{
    Console.Error.WriteLine($"Unexpected error: {exception.Message}");
    return 1;
}

static HttpClient CreateHttpClient()
{
    var client = new HttpClient
    {
        BaseAddress = new Uri("https://api.github.com/"),
        Timeout = TimeSpan.FromSeconds(20)
    };

    var token = Environment.GetEnvironmentVariable("GITHUB_TOKEN");

    if (!string.IsNullOrWhiteSpace(token))
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
    }

    return client;
}