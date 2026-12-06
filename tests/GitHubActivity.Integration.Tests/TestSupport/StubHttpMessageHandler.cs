using System.Net;
using System.Text;

namespace GitHubActivity.IntegrationTests.TestSupport;

public sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _handler;

    public StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
    {
        _handler = handler;
    }

    public int RequestCount { get; private set; }

    public Uri? LastRequestUri { get; private set; }

    public string? LastAcceptHeader { get; private set; }

    public string? LastApiVersion { get; private set; }

    public string? LastUserAgent { get; private set; }

    public static StubHttpMessageHandler Json(
        string json,
        HttpStatusCode statusCode = HttpStatusCode.OK,
        Action<HttpResponseMessage>? configure = null)
    {
        return new StubHttpMessageHandler((_, _) =>
        {
            var response = new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };

            configure?.Invoke(response);

            return Task.FromResult(response);
        });
    }

    public static StubHttpMessageHandler Status(
        HttpStatusCode statusCode,
        Action<HttpResponseMessage>? configure = null)
    {
        return Json(string.Empty, statusCode, configure);
    }

    public static StubHttpMessageHandler Throws(Exception exception)
    {
        return new StubHttpMessageHandler((_, _) => Task.FromException<HttpResponseMessage>(exception));
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        RequestCount++;
        LastRequestUri = request.RequestUri;
        LastAcceptHeader = request.Headers.Accept.ToString();
        LastApiVersion = request.Headers.TryGetValues("X-GitHub-Api-Version", out var values)
            ? values.FirstOrDefault()
            : null;
        LastUserAgent = request.Headers.UserAgent.ToString();

        return _handler(request, cancellationToken);
    }
}