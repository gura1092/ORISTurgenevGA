using System.Net;
using System.Reflection;
using Semestrovay.Framework.Attributes;
using Semestrovay.Framework.Controllers;
using Semestrovay.Framework.Results;
using Semestrovay.Framework.Routing;

namespace Semestrovay.Framework.Handlers;

public sealed class ControllersHandler : RequestHandlerBase
{
    private readonly IReadOnlyDictionary<(string Route, string Action), (Type Controller, MethodInfo Method)> _actions;
    private readonly Func<Type, object> _controllerFactory;

    public ControllersHandler(
        Assembly assembly,
        Func<Type, object>? controllerFactory = null)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        _controllerFactory = controllerFactory ?? (type => Activator.CreateInstance(type)
            ?? throw new InvalidOperationException($"Не удалось создать {type.Name}."));
        var found = new Dictionary<(string Route, string Action), (Type Controller, MethodInfo Method)>();
        foreach (Type type in GetLoadableTypes(assembly))
        {
            if (!type.IsClass || type.IsAbstract || type.ContainsGenericParameters ||
                type.GetCustomAttribute<ControllerAttribute>() is not ControllerAttribute attribute ||
                !typeof(BaseController).IsAssignableFrom(type))
                continue;

            string route = attribute.Route ?? (type.Name.EndsWith("Controller", StringComparison.OrdinalIgnoreCase)
                ? type.Name[..^"Controller".Length] : type.Name);

            foreach (MethodInfo method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly).Where(IsValidAction))
            {
                var key = (route.ToUpperInvariant(), method.Name.ToUpperInvariant());
                if (!found.TryAdd(key, (type, method)))
                    throw new InvalidOperationException($"Дублирующий маршрут /{route}/{method.Name}: контроллеры {found[key].Controller.FullName} и {type.FullName}.");
            }
        }
        _actions = found;
    }

    public override async Task HandleAsync(HttpListenerContext context)
    {
        string[] segments = GetRouteSegments(context.Request.Url?.AbsolutePath);
        if (segments.Length != 2 || !_actions.TryGetValue((segments[0].ToUpperInvariant(), segments[1].ToUpperInvariant()), out var route))
        { await HandleNextAsync(context); return; }

        Type controllerType = route.Controller;
        MethodInfo action = route.Method;

        bool get = action.GetCustomAttribute<GetAttribute>(inherit: false) is not null;
        bool post = action.GetCustomAttribute<PostAttribute>(inherit: false) is not null;
        string method = context.Request.HttpMethod.ToUpperInvariant();
        string allowed = get && post ? "GET, POST" : get ? "GET" : "POST";
        if ((method == "GET" && !get) || (method == "POST" && !post) || method is not ("GET" or "POST"))
        { await WriteErrorAsync(context, 405, "HTTP-метод не разрешён для этого маршрута.", allowed); return; }

        try
        {
            object controller = _controllerFactory(controllerType);
            if (controller is not BaseController baseController)
                throw new InvalidOperationException("Контроллер должен наследоваться от BaseController.");
            baseController.InitializeContext(context);

            object?[] args = await RequestParameterBinder.BindAsync(action, context);
            object? result = action.Invoke(controller, args);

            if (result is Task task)
            {
                await task.ConfigureAwait(false);
                result = task.GetType()
                    .GetProperty("Result")
                    ?.GetValue(task);
            }

            if (result is not IHttpResult httpResult)
                throw new InvalidOperationException(
                    "Action должен возвращать IHttpResult или Task<IHttpResult>.");

            await httpResult.ExecuteAsync(context.Response);

            Console.WriteLine($"{context.Response.StatusCode} {method} {context.Request.RawUrl} -> {controllerType.Name}.{action.Name}");
        }
        catch (RequestBindingException ex) { await WriteErrorAsync(context, ex.StatusCode, ex.Message); }
        catch (ControllerActionException ex) { await WriteErrorAsync(context, ex.StatusCode, ex.Message); }
        catch (TargetInvocationException ex) when (ex.InnerException is ControllerActionException actionEx)
        { await WriteErrorAsync(context, actionEx.StatusCode, actionEx.Message); }
        catch (Exception ex)
        {
            Console.WriteLine($"[ОШИБКА ACTION] {controllerType.Name}.{action.Name}: {ex}");
            await WriteErrorAsync(context, 500, "Внутренняя ошибка сервера.");
        }
    }

    private static bool IsValidAction(MethodInfo method)
    {
        if (method.IsSpecialName || method.IsStatic || method.IsGenericMethodDefinition ||
            method.GetCustomAttribute<GetAttribute>(inherit: false) is null && method.GetCustomAttribute<PostAttribute>(inherit: false) is null)
            return false;
        Type t = method.ReturnType;
        return typeof(IHttpResult).IsAssignableFrom(t) ||
            (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Task<>) && typeof(IHttpResult).IsAssignableFrom(t.GetGenericArguments()[0]));
    }

    private static string[] GetRouteSegments(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return Array.Empty<string>();
        string[] raw = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (raw.Length != 2) return Array.Empty<string>();
        try
        {
            string[] parts = raw.Select(Uri.UnescapeDataString).ToArray();
            if (parts.Any(x => string.IsNullOrWhiteSpace(x) || x.Contains('/') || x.Contains('\\') || x is "." or ".."))
                return Array.Empty<string>();
            return parts;
        }
        catch (UriFormatException) { return Array.Empty<string>(); }
    }

    private static Type[] GetLoadableTypes(Assembly assembly)
    {
        try { return assembly.GetTypes(); }
        catch (ReflectionTypeLoadException ex) { return ex.Types.Where(t => t is not null).Cast<Type>().ToArray(); }
    }

    private static async Task WriteErrorAsync(HttpListenerContext context, int status, string message, string? allow = null)
    {
        if (!string.IsNullOrWhiteSpace(allow)) context.Response.Headers[HttpResponseHeader.Allow] = allow;
        byte[] bytes = System.Text.Encoding.UTF8.GetBytes($"{status} {message}");
        context.Response.StatusCode = status;
        context.Response.ContentType = "text/plain; charset=utf-8";
        context.Response.ContentLength64 = bytes.Length;
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        if (!context.Request.HttpMethod.Equals("HEAD", StringComparison.OrdinalIgnoreCase))
            await context.Response.OutputStream.WriteAsync(bytes);
    }
}
