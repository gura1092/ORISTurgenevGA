namespace Semestrovay.Framework.Attributes;

[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class ControllerAttribute : Attribute
{
    public string? Route { get; }

    public ControllerAttribute() { }

    public ControllerAttribute(string route)
    {
        if (string.IsNullOrWhiteSpace(route))
            throw new ArgumentException("Маршрут контроллера не может быть пустым.", nameof(route));
        Route = route.Trim().Trim('/');
    }
}
