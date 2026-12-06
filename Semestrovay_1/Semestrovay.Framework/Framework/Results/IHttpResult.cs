using System.Net;

namespace Semestrovay.Framework.Results;

public interface IHttpResult
{
    Task ExecuteAsync(HttpListenerResponse response, CancellationToken cancellationToken = default);
}
