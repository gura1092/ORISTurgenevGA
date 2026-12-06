using System.Net;
using Semestrovay.Framework.Results;

namespace Semestrovay.Framework.Controllers;

public abstract class BaseController
{
    protected HttpListenerContext Context { get; private set; } = null!;

    internal void InitializeContext(HttpListenerContext context)
    {
        Context = context ?? throw new ArgumentNullException(nameof(context));
    }

    protected IHttpResult Html(string html, int statusCode = 200)
        => new HtmlResult(html, statusCode);

}
