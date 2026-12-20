using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using YesDarkLordGame.Shared.Networking;

namespace YesDarkLordGame.Services;

public class GameClient : IDisposable
{
    private TcpClient? _client;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);
    private CancellationTokenSource? _cancellationTokenSource;

    public event Action<ServerMessage>? MessageReceived;
    public event Action<string>? ConnectionError;
    public bool IsConnected => _client?.Connected == true;

    public async Task ConnectAsync(string address, int port, string playerName)
    {
        if (string.IsNullOrWhiteSpace(playerName))
            throw new ArgumentException("Введите имя игрока.");

        _client = new TcpClient();
        await _client.ConnectAsync(address, port);

        var stream = _client.GetStream();
        _reader = new StreamReader(stream, Encoding.UTF8, true, 1024, true);
        _writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, true)
        {
            AutoFlush = true
        };

        _cancellationTokenSource = new CancellationTokenSource();

        await SendAsync(new ClientMessage
        {
            Type = "connect",
            Name = playerName.Trim()
        });

        _ = ReceiveMessagesAsync(_cancellationTokenSource.Token);
    }

    private async Task SendAsync(ClientMessage message)
    {
        if (_writer == null)
            throw new InvalidOperationException("Нет подключения к серверу.");

        var json = JsonSerializer.Serialize(message, _jsonOptions);

        await _writeLock.WaitAsync();

        try
        {
            await _writer.WriteLineAsync(json);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private async Task ReceiveMessagesAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested && _reader != null)
            {
                var line = await _reader.ReadLineAsync(cancellationToken);

                if (line == null)
                    break;

                var message = JsonSerializer.Deserialize<ServerMessage>(line, _jsonOptions);

                if (message != null)
                    MessageReceived?.Invoke(message);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (IOException)
        {
            ConnectionError?.Invoke("Соединение с сервером потеряно.");
        }
        catch (SocketException)
        {
            ConnectionError?.Invoke("Ошибка сетевого соединения.");
        }
        catch (JsonException)
        {
            ConnectionError?.Invoke("Не удалось обработать сообщение сервера.");
        }
    }

    public void Dispose()
    {
        _cancellationTokenSource?.Cancel();
        _reader?.Dispose();
        _writer?.Dispose();
        _client?.Close();
        _cancellationTokenSource?.Dispose();
        _writeLock.Dispose();
    }
}
