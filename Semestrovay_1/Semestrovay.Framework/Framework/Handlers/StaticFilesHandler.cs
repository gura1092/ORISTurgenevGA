using System.Net;
using Semestrovay.Framework.Content;

namespace Semestrovay.Framework.Handlers;

public sealed class StaticFilesHandler : RequestHandlerBase
{
    private readonly string _staticRoot;
    private readonly string _rootPrefix;

    public StaticFilesHandler(string staticRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(staticRoot);
        _staticRoot = Path.GetFullPath(staticRoot);
        Directory.CreateDirectory(_staticRoot);
        _rootPrefix = _staticRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
    }

    public override async Task HandleAsync(HttpListenerContext context)
    {
        string method = context.Request.HttpMethod.ToUpperInvariant();

        if (method is not ("GET" or "HEAD"))
        {
            await HandleNextAsync(context);
            return;
        }

        string requestPath = context.Request.Url?.AbsolutePath ?? "/";

        // Главная страница сервера — вики «Да, Тёмный Властелин!».
        // Поэтому при открытии корня сайта сразу перенаправляем посетителя на вики.
        if (requestPath == "/" || requestPath.Equals("/index.html", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = (int)HttpStatusCode.Redirect;
            context.Response.RedirectLocation = "/YesDarkLord/";
            context.Response.ContentLength64 = 0;
            Console.WriteLine($"302 {method} {context.Request.RawUrl} -> /YesDarkLord/");
            return;
        }

        // Добавляем завершающий слеш, чтобы относительные пути к CSS, PDF и картинкам работали.
        if (requestPath.Equals("/YesDarkLord", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = (int)HttpStatusCode.Redirect;
            context.Response.RedirectLocation = "/YesDarkLord/";
            context.Response.ContentLength64 = 0;
            Console.WriteLine($"302 {method} {context.Request.RawUrl} -> /YesDarkLord/");
            return;
        }

        // Статическая admin.html содержит только переход к защищённому маршруту /Wiki/Admin.
        // Проверка роли администратора выполняется в WikiController.

        string? filePath = ResolveFilePath(requestPath);

        if (filePath is null || !File.Exists(filePath))
        {
            await HandleNextAsync(context);
            return;
        }

        try
        {
            var fileInfo = new FileInfo(filePath);
            context.Response.StatusCode = (int)HttpStatusCode.OK;
            context.Response.ContentType = MimeTypeProvider.GetMimeType(fileInfo.Extension);
            context.Response.ContentLength64 = fileInfo.Length;
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            context.Response.Headers["Cache-Control"] = "no-cache";

            if (method == "GET")
            {
                await using FileStream stream = new(filePath, FileMode.Open, FileAccess.Read,
                    FileShare.Read, bufferSize: 81920, useAsync: true);
                await stream.CopyToAsync(context.Response.OutputStream);
            }

            Console.WriteLine($"200 {method} {context.Request.RawUrl}");
        }
        catch (FileNotFoundException)
        {
            await HandleNextAsync(context);
        }
        catch (DirectoryNotFoundException)
        {
            await HandleNextAsync(context);
        }
    }

    private string? ResolveFilePath(string requestPath)
    {
        string decodedPath;
        try { decodedPath = Uri.UnescapeDataString(requestPath); }
        catch (UriFormatException) { return null; }

        if (decodedPath.Contains('\\') || decodedPath.Contains('\0'))
            return null;

        string relativePath = decodedPath.TrimStart('/')
            .Replace('/', Path.DirectorySeparatorChar);

        string candidate;
        try
        {
            candidate = Path.GetFullPath(Path.Combine(_staticRoot, relativePath));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }

        if (!candidate.StartsWith(_rootPrefix, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(candidate, _staticRoot, StringComparison.OrdinalIgnoreCase))
            return null;

        if (Directory.Exists(candidate))
            candidate = Path.Combine(candidate, "index.html");
        else if (string.IsNullOrEmpty(relativePath))
            candidate = Path.Combine(_staticRoot, "index.html");

        return candidate;
    }
}
