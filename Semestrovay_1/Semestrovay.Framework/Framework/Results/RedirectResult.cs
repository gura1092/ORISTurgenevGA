using System.Net;

namespace Semestrovay.Framework.Results;

public sealed class RedirectResult : IHttpResult
{
    private int _executed;

    public string Location { get; }
    public int StatusCode { get; }

    public RedirectResult(string location, int statusCode = 303)
    {
        if (string.IsNullOrWhiteSpace(location) || !location.StartsWith("/", StringComparison.Ordinal) || location.StartsWith("//", StringComparison.Ordinal))
            throw new ArgumentException("Разрешён только локальный путь перенаправления.", nameof(location));
        if (statusCode is not (302 or 303 or 307 or 308))
            throw new ArgumentOutOfRangeException(nameof(statusCode));

        Location = location;
        StatusCode = statusCode;
    }

    public Task ExecuteAsync(HttpListenerResponse response, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(response);
        if (Interlocked.Exchange(ref _executed, 1) != 0)
            throw new InvalidOperationException("Этот HTTP-результат уже был выполнен.");

        response.StatusCode = StatusCode;
        response.RedirectLocation = Location;
        response.ContentLength64 = 0;
        response.Headers["X-Content-Type-Options"] = "nosniff";
        return Task.CompletedTask;
    }
}
