using System.Net;
using System.Net.Sockets;

ServerObject server = new ServerObject();

await server.ListenAsync();

class ServerObject
{
    private readonly TcpListener tcpListener =
        new TcpListener(IPAddress.Any, 8888);

    private readonly List<ClientObject> clients = new();

    private readonly object clientsLock = new();

    protected internal void RemoveConnection(string id)
    {
        ClientObject? client;

        lock (clientsLock)
        {
            client = clients.FirstOrDefault(c => c.Id == id);

            if (client != null)
                clients.Remove(client);
        }

        client?.Close();
    }

    protected internal async Task ListenAsync()
    {
        try
        {
            tcpListener.Start();

            Console.WriteLine("Сервер запущен.");
            Console.WriteLine("Ожидание подключений...");

            while (true)
            {
                TcpClient tcpClient =
                    await tcpListener.AcceptTcpClientAsync();

                ClientObject clientObject =
                    new ClientObject(tcpClient, this);

                lock (clientsLock)
                {
                    clients.Add(clientObject);
                }
                _ = Task.Run(clientObject.ProcessAsync);
            }
        }
        catch (SocketException ex)
        {
            Console.WriteLine("Сетевая ошибка: " + ex.Message);
        }
        catch (ObjectDisposedException)
        {
            // Сервер был остановлен
        }
        finally
        {
            Disconnect();
        }
    }

    protected internal async Task BroadcastMessageAsync(
        string message,
        string id)
    {
        List<ClientObject> clientsCopy;

        lock (clientsLock)
        {
            clientsCopy = clients.ToList();
        }

        foreach (var client in clientsCopy)
        {
            if (client.Id != id)
            {
                try
                {
                    await client.SendMessageAsync(message);
                }
                catch
                {
                    RemoveConnection(client.Id);
                }
            }
        }
    }

    protected internal void Disconnect()
    {
        List<ClientObject> clientsCopy;

        lock (clientsLock)
        {
            clientsCopy = clients.ToList();
            clients.Clear();
        }

        foreach (var client in clientsCopy)
            client.Close();

        tcpListener.Stop();
    }
}

class ClientObject
{
    protected internal string Id { get; } =
        Guid.NewGuid().ToString();

    private readonly TcpClient client;
    private readonly ServerObject server;

    private readonly StreamReader Reader;
    private readonly StreamWriter Writer;

    private readonly SemaphoreSlim writeLock = new(1, 1);

    private bool closed;

    public ClientObject(TcpClient tcpClient, ServerObject serverObject)
    {
        client = tcpClient;
        server = serverObject;

        NetworkStream stream = client.GetStream();

        Reader = new StreamReader(stream);
        Writer = new StreamWriter(stream);
    }

    public async Task SendMessageAsync(string message)
    {
        await writeLock.WaitAsync();

        try
        {
            if (closed)
                return;

            await Writer.WriteLineAsync(message);
            await Writer.FlushAsync();
        }
        finally
        {
            writeLock.Release();
        }
    }

    public async Task ProcessAsync()
    {
        string? userName = null;

        try
        {
            userName = await Reader.ReadLineAsync();

            if (string.IsNullOrWhiteSpace(userName))
                return;

            string message = $"{userName} вошел в чат";

            Console.WriteLine(message);

            await server.BroadcastMessageAsync(message, Id);

            while (true)
            {
                string? text = await Reader.ReadLineAsync();

                if (text == null)
                    break;

                if (string.IsNullOrWhiteSpace(text))
                    continue;

                message = $"{userName}: {text}";

                Console.WriteLine(message);

                await server.BroadcastMessageAsync(message, Id);
            }
        }
        catch (IOException ex)
        {
            Console.WriteLine("Ошибка клиента: " + ex.Message);
        }
        catch (ObjectDisposedException)
        {
            // Соединение уже закрыто
        }
        finally
        {
            if (userName != null)
            {
                string message = $"{userName} покинул чат";

                Console.WriteLine(message);

                await server.BroadcastMessageAsync(message, Id);
            }

            server.RemoveConnection(Id);
        }
    }

    protected internal void Close()
    {
        if (closed)
            return;

        closed = true;

        try
        {
            client.Close();
        }
        catch
        {
            // Соединение уже закрыто
        }
    }
}
