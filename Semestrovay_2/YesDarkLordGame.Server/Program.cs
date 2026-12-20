using YesDarkLordGame.Server.Networking;

var server = new TcpGameServer();

using var cancellationTokenSource = new CancellationTokenSource();

Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellationTokenSource.Cancel();
};

var port = args.Length > 0 && int.TryParse(args[0], out var parsed) ? parsed : 4242;

await server.StartAsync(
    port,
    cancellationTokenSource.Token);
