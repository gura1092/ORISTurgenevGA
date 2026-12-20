using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using YesDarkLordGame.Shared.Enums;
using YesDarkLordGame.Shared.Networking;
using YesDarkLordGame.Shared.Networking.Protocol;

namespace YesDarkLordGame.Services;

public class GameClientService : IAsyncDisposable
{
    private TcpClient? _client;
    private NetworkStream? _stream;
    private ProtocolChannel? _channel;
    private Task? _heartbeatTask;
    private CancellationTokenSource? _cancellationTokenSource;
    private Task? _receiveTask;
    private readonly JsonSerializerOptions _jsonOptions =
    new(JsonSerializerDefaults.Web);
    private bool _isDisconnecting;

    public bool IsConnected => _client?.Connected == true;

    public event Action<GameServerMessage>? MessageReceived;
    public event Action<string>? ConnectionClosed;

    public async Task ConnectAsync(
        string host,
        int port,
        string playerName,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(host))
            throw new ArgumentException("Укажите адрес сервера.", nameof(host));

        if (port < 1 || port > 65535)
            throw new ArgumentOutOfRangeException(nameof(port), "Некорректный порт сервера.");

        if (string.IsNullOrWhiteSpace(playerName))
            throw new ArgumentException("Укажите имя игрока.", nameof(playerName));

        if (_client != null)
            throw new InvalidOperationException("Клиент уже подключён.");

        _isDisconnecting = false;
        _client = new TcpClient();

        try
        {
            await _client.ConnectAsync(host, port, cancellationToken);

            _stream = _client.GetStream();
            _channel = new ProtocolChannel(_stream, _jsonOptions);

            _cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

            _receiveTask = ReceiveMessagesAsync(_cancellationTokenSource.Token);
            _heartbeatTask = HeartbeatAsync(_cancellationTokenSource.Token);

            var command = new GameCommand
            {
                Type = GameCommandType.Connect,
                PlayerName = playerName
            };

            await SendCommandAsync(command, cancellationToken);
        }
        catch
        {
            await CloseConnectionAsync();
            throw;
        }
    }

    public async Task SendCommandAsync(
        GameCommand command,
        CancellationToken cancellationToken = default)
    {
        var channel = _channel;

        if (channel == null || !IsConnected)
            throw new InvalidOperationException("Нет подключения к серверу.");

        await channel.SendJsonAsync(FrameType.Command, command, cancellationToken);
    }

    private async Task HeartbeatAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(GameProtocol.HeartbeatInterval, cancellationToken);

                var channel = _channel;

                if (channel == null)
                    break;

                await channel.SendSignalAsync(FrameType.Ping, cancellationToken);
            }
        }
        catch (Exception)
        {
        }
    }

    private async Task ReceiveMessagesAsync(CancellationToken cancellationToken)
    {
        var closeReason = "Соединение с сервером закрыто.";

        try
        {
            while (!cancellationToken.IsCancellationRequested && _channel != null)
            {
                var message = await _channel.ReceiveAsync<GameServerMessage>(
                    FrameType.ServerMessage, cancellationToken);

                if (message == null)
                    break;

                MessageReceived?.Invoke(message);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (IOException exception)
        {
            closeReason = exception.Message;
        }
        catch (SocketException exception)
        {
            closeReason = exception.Message;
        }
        catch (ProtocolException exception)
        {
            closeReason = $"Ошибка протокола: {exception.Message}";
        }
        catch (TimeoutException)
        {
            closeReason = "Сервер не отвечает.";
        }
        catch (JsonException exception)
        {
            closeReason = $"Ошибка обработки сообщения сервера: {exception.Message}";
        }
        finally
        {
            if (!_isDisconnecting)
            {
                _isDisconnecting = true;
                ConnectionClosed?.Invoke(closeReason);
                await CloseConnectionAsync();
            }
        }
    }

    public async Task DisconnectAsync()
    {
        if (_client == null)
            return;

        _isDisconnecting = true;

        if (_channel != null && IsConnected)
        {
            try
            {
                await SendCommandAsync(new GameCommand
                {
                    Type = GameCommandType.Disconnect
                });
            }
            catch
            {
            }
        }

        _cancellationTokenSource?.Cancel();
        _client?.Close();

        if (_receiveTask != null)
        {
            try
            {
                await _receiveTask;
            }
            catch
            {
            }
        }

        await CloseConnectionAsync();
    }

    private async Task CloseConnectionAsync()
    {
        _cancellationTokenSource?.Cancel();

        _channel?.Dispose();
        _stream?.Dispose();
        _client?.Close();
        _cancellationTokenSource?.Dispose();

        _channel = null;
        _heartbeatTask = null;
        _stream = null;
        _client = null;
        _cancellationTokenSource = null;
        _receiveTask = null;

        await Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync();
    }
}
