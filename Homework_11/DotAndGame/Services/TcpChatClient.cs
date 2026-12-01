
using System.Net.Sockets;

namespace DotAndGame.Services;

public class TcpChatClient : IDisposable
{
    private TcpClient? _client;
    private StreamReader? _reader;
    private StreamWriter? _writer;

    private readonly SemaphoreSlim _writeLock = new(1, 1);

    private bool _isClosed;

    public event Action<string>? MessageReceived;

    public event Action? ConnectionLost;

    public async Task ConnectAsync(
        string host,
        int port,
        string userName)
    {
        TcpClient client = new TcpClient();

        try
        {
            await client.ConnectAsync(host, port);

            NetworkStream stream = client.GetStream();

            _reader = new StreamReader(stream, leaveOpen: true);
            _writer = new StreamWriter(stream, leaveOpen: true)
            {
                AutoFlush = true
            };

            _client = client;
            _isClosed = false;

            await _writer.WriteLineAsync(userName);

            _ = ReceiveMessagesAsync();
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    public async Task SendMessageAsync(string message)
    {
        if (_writer == null || _isClosed)
        {
            throw new InvalidOperationException(
                "Нет подключения к серверу.");
        }

        await _writeLock.WaitAsync();

        try
        {
            await _writer.WriteLineAsync(message);
            await _writer.FlushAsync();
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private async Task ReceiveMessagesAsync()
    {
        try
        {
            while (!_isClosed && _reader != null)
            {
                string? message = await _reader.ReadLineAsync();

                if (message == null)
                    break;

                MessageReceived?.Invoke(message);
            }
        }
        catch (IOException)
        {
            // Ошибка при получении данных
        }
        catch (ObjectDisposedException)
        {
            // Клиент был закрыт
        }
        finally
        {
            if (!_isClosed)
            {
                _isClosed = true;
                ConnectionLost?.Invoke();
            }
        }
    }

    public void Dispose()
    {
        if (_isClosed)
            return;

        _isClosed = true;

        _reader?.Dispose();
        _writer?.Dispose();
        _client?.Close();

        _reader = null;
        _writer = null;
        _client = null;
    }
}
