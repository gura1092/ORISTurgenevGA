using System.Net;
using System.Reflection;
using Semestrovay.Controllers;
using Semestrovay.Framework;
using Semestrovay.Framework.Configuration;
using Semestrovay.Framework.Handlers;
using Semestrovay.ORM;

namespace Semestrovay;

internal static class Program
{
    private static async Task Main()
    {
        try
        {
            ServerSettings settings = ConfigurationManager.Instance.Settings;

            string prefix = $"http://{settings.Server.Host}:{settings.Server.Port}/";
            string staticRoot = Path.Combine(AppContext.BaseDirectory, "static");
            IOrmContext? orm = settings.UseDatabase
                ? new OrmContext(settings.ConnectionString)
                : null;

            object CreateController(Type type)
            {
                if (typeof(WikiControllerBase).IsAssignableFrom(type))
                    return Activator.CreateInstance(type, orm)
                        ?? throw new InvalidOperationException($"Не удалось создать {type.Name}.");

                return Activator.CreateInstance(type)
                    ?? throw new InvalidOperationException($"Не удалось создать {type.Name}.");
            }

            var staticHandler = new StaticFilesHandler(staticRoot);
            var controllerHandler = new ControllersHandler(
                Assembly.GetExecutingAssembly(),
                CreateController);

            staticHandler.SetNext(controllerHandler).SetNext(new NotFoundHandler(staticRoot));

            using var server = new HttpServer(prefix, staticHandler);
            using var cancellation = new CancellationTokenSource();
            var stop = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            ConsoleCancelEventHandler cancel = (_, e) =>
            {
                e.Cancel = true;
                stop.TrySetResult(true);
            };

            Console.CancelKeyPress += cancel;

            Console.WriteLine(
                $"Static: {staticRoot}\n" +
                "Вики: http://127.0.0.1:4242/YesDarkLord/\n" +
                "Корневой адрес автоматически открывает вики.\n" +
                $"Режим БД: {(settings.UseDatabase ? "включён" : "выключен")}\n" +
                "Нажмите Enter или Ctrl+C для остановки.");

            Task serverTask = server.StartAsync(cancellation.Token);
            Task inputTask = Task.Run(Console.ReadLine);

            await Task.WhenAny(serverTask, inputTask, stop.Task);

            Console.CancelKeyPress -= cancel;
            cancellation.Cancel();
            server.Stop();
            await serverTask;
        }
        catch (HttpListenerException ex)
        {
            Console.WriteLine($"Не удалось запустить HTTP-сервер: {ex.Message}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка запуска: {ex}");
        }
    }
}
