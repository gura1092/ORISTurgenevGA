using System.Net.Sockets;

string host = "127.0.0.1";
int port = 8888;

Console.Write("Введите ваше имя: ");
string? userName = Console.ReadLine();

if (string.IsNullOrWhiteSpace(userName))
{
    Console.WriteLine("Имя не может быть пустым.");
    return;
}

using TcpClient client = new TcpClient();

try
{
    await client.ConnectAsync(host, port);

    NetworkStream stream = client.GetStream();

    using StreamReader reader = new StreamReader(stream);
    using StreamWriter writer = new StreamWriter(stream)
    {
        AutoFlush = true
    };

    Console.WriteLine("Вы подключились к чату.");

    await writer.WriteLineAsync(userName);

    Task receiveTask = Task.Run(async () =>
    {
        try
        {
            while (true)
            {
                string? message = await reader.ReadLineAsync();

                if (message == null)
                    break;

                Console.WriteLine();
                Console.WriteLine(message);
                Console.Write("> ");
            }
        }
        catch (IOException)
        {
            Console.WriteLine("Соединение с сервером потеряно.");
        }
    });

    Console.WriteLine("Введите сообщение.");
    Console.WriteLine("Для выхода напишите /exit.");

    while (true)
    {
        Console.Write("> ");

        string? message = Console.ReadLine();

        if (message == null || message == "/exit")
            break;

        if (string.IsNullOrWhiteSpace(message))
            continue;

        await writer.WriteLineAsync(message);
    }

    client.Close();

    await receiveTask;
}
catch (SocketException)
{
    Console.WriteLine("Не удалось подключиться к серверу.");
}
catch (IOException ex)
{
    Console.WriteLine("Ошибка передачи данных: " + ex.Message);
}
