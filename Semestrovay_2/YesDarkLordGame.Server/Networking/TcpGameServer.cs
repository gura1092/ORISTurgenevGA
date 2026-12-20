using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using YesDarkLordGame.Shared.Data;
using YesDarkLordGame.Shared.Enums;
using YesDarkLordGame.Shared.Game;
using YesDarkLordGame.Shared.Models;
using YesDarkLordGame.Shared.Networking;
using YesDarkLordGame.Shared.Networking.Protocol;

namespace YesDarkLordGame.Server.Networking;

public class TcpGameServer
{
    private readonly object _stateLock = new();
    private readonly Dictionary<Guid, ClientConnection> _connections = new();
    private readonly GameState _gameState = new();
    private readonly List<GameCard> _cards;
    private readonly string[] _colors =
    {
        "#E74C3C",
        "#3498DB",
        "#2ECC71",
        "#F1C40F",
        "#9B59B6",
        "#E67E22"
    };
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);
    private TcpListener? _listener;

    public TcpGameServer()
    {
        _cards = GameCardCatalog.CreateCards();
    }

    public async Task StartAsync(int port, CancellationToken cancellationToken)
    {
        _listener = new TcpListener(IPAddress.Any, port);
        _listener.Start();

        Console.WriteLine($"Сервер запущен. Порт: {port}");
        Console.WriteLine("Ожидание подключения игроков...");

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var tcpClient = await _listener.AcceptTcpClientAsync(cancellationToken);
                _ = HandleClientAsync(tcpClient, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (SocketException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            _listener.Stop();
            Console.WriteLine("Сервер остановлен.");
        }
    }

    private async Task HandleClientAsync(
        TcpClient tcpClient,
        CancellationToken cancellationToken)
    {
        ClientConnection? connection = null;
        Guid? playerId = null;

        try
        {
            var stream = tcpClient.GetStream();

            connection = new ClientConnection(stream, _jsonOptions);

            var command = await connection.ReceiveCommandAsync(cancellationToken);

            if (command == null ||
                command.Type != GameCommandType.Connect ||
                string.IsNullOrWhiteSpace(command.PlayerName))
            {
                await SendErrorAsync(
                    connection,
                    "Отправьте корректную команду подключения.",
                    command?.RequestId);

                return;
            }

            ConnectedPlayerInfo? player;

            lock (_stateLock)
            {
                player = AddPlayer(command.PlayerName);

                if (player != null)
                {
                    playerId = player.Id;
                    _connections.Add(player.Id, connection);
                }
            }

            if (player == null)
            {
                await SendErrorAsync(
                    connection,
                    "Подключение невозможно: комната заполнена, игра уже идёт или такое имя уже занято.",
                    command.RequestId);

                return;
            }

            Console.WriteLine($"Подключился игрок: {player.Name}");

            await connection.SendAsync(
                new GameServerMessage
                {
                    Type = GameServerMessageType.Connected,
                    RequestId = command.RequestId,
                    PlayerId = player.Id,
                    Message = "Подключение выполнено успешно.",
                    Players = GetConnectedPlayers()
                },
                _jsonOptions);

            await BroadcastLobbyAsync();

            while (!cancellationToken.IsCancellationRequested)
            {
                var receivedCommand = await connection.ReceiveCommandAsync(cancellationToken);

                if (receivedCommand == null)
                    break;

                if (receivedCommand.Type == GameCommandType.Disconnect)
                    break;

                await HandleCommandAsync(
                    player.Id,
                    connection,
                    receivedCommand);
            }
        }
        catch (IOException)
        {
        }
        catch (SocketException)
        {
        }
        catch (OperationCanceledException)
        {
        }
        catch (TimeoutException)
        {
            Console.WriteLine("Клиент молчит слишком долго, соединение закрыто.");
        }
        catch (ProtocolException exception)
        {
            Console.WriteLine($"Нарушение протокола: {exception.Message}");

            if (connection != null)
            {
                try
                {
                    await SendErrorAsync(connection, "Нарушение протокола: " + exception.Message);
                }
                catch (IOException)
                {
                }
            }
        }
        catch (JsonException)
        {
            if (connection != null)
            {
                try
                {
                    await SendErrorAsync(
                        connection,
                        "Получено сообщение с некорректным форматом.");
                }
                catch (IOException)
                {
                }
            }
        }
        finally
        {
            if (playerId.HasValue)
                await RemovePlayerAsync(playerId.Value);

            connection?.Dispose();
            tcpClient.Close();
        }
    }

    private ConnectedPlayerInfo? AddPlayer(string name)
    {
        lock (_stateLock)
        {
            if (_gameState.Session != null)
                return null;

            if (_gameState.Players.Count >= GameRules.MaxPlayers)
                return null;

            if (_gameState.Players.Any(x => string.Equals(
                    x.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)))
                return null;

            var usedColors = _gameState.Players
                .Select(x => x.Color)
                .ToHashSet();

            var color = _colors.FirstOrDefault(
                x => !usedColors.Contains(x));

            if (color == null)
                return null;

            var player = new ConnectedPlayerInfo
            {
                Id = Guid.NewGuid(),
                Name = name.Trim(),
                Color = color
            };

            _gameState.Players.Add(player);

            return player;
        }
    }

    private async Task HandleCommandAsync(
        Guid playerId,
        ClientConnection connection,
        GameCommand command)
    {
        List<(ClientConnection Connection, GameSnapshot Snapshot)> snapshots;

        try
        {
            lock (_stateLock)
            {
                var player = _gameState.Players.FirstOrDefault(
                    x => x.Id == playerId);

                if (player == null)
                    throw new InvalidOperationException("Игрок не найден.");

                if (command.Type == GameCommandType.StartGame)
                {
                    StartGame(playerId, command.TargetPlayerId);
                }
                else if (command.Type == GameCommandType.StartNextGame)
                {
                    StartNextGame(playerId, command.TargetPlayerId);
                }
                else
                {
                    ExecuteGameCommand(playerId, command);
                }

                snapshots = CreateSnapshots();
            }

            await SendSnapshotsAsync(snapshots, command.RequestId);
        }
        catch (InvalidOperationException exception)
        {
            await SendErrorAsync(
                connection,
                exception.Message,
                command.RequestId);
        }
        catch (ArgumentException exception)
        {
            await SendErrorAsync(
                connection,
                exception.Message,
                command.RequestId);
        }
    }

    private void StartGame(Guid requestingPlayerId, Guid? chosenOverlordId)
    {
        if (_gameState.Session != null)
            throw new InvalidOperationException("Игра уже запущена.");

        if (_gameState.Players.Count < GameRules.MinPlayers)
            throw new InvalidOperationException(
                $"Для начала игры нужно минимум {GameRules.MinPlayers} игрока.");

        if (requestingPlayerId != _gameState.Players[0].Id)
            throw new InvalidOperationException("Начать игру может только создатель комнаты.");

        Guid overlordId;

        if (chosenOverlordId.HasValue)
        {
            if (_gameState.Players.All(x => x.Id != chosenOverlordId.Value))
                throw new InvalidOperationException("Выбранный Тёмный Властелин не найден.");

            overlordId = chosenOverlordId.Value;
        }
        else
        {
            overlordId = _gameState.Players[Random.Shared.Next(_gameState.Players.Count)].Id;
        }

        BeginSession(overlordId);
    }

    private void StartNextGame(Guid requestingPlayerId, Guid? chosenOverlordId)
    {
        var session = _gameState.Session;

        if (session == null || session.Status != GameStatus.Finished)
            throw new InvalidOperationException("Предыдущая игра ещё не закончена.");

        if (session.LoserId != requestingPlayerId)
            throw new InvalidOperationException(
                "Следующую игру начинает проигравший игрок.");

        var overlordId = chosenOverlordId ?? requestingPlayerId;

        if (_gameState.Players.All(x => x.Id != overlordId))
            throw new InvalidOperationException("Выбранный Тёмный Властелин не найден.");

        BeginSession(overlordId);
    }

    private void BeginSession(Guid overlordId)
    {
        var players = _gameState.Players.Select(x => new Player
        {
            Id = x.Id,
            Name = x.Name,
            Color = x.Color
        }).ToList();

        var session = new GameSession(players, _cards);
        session.StartGame(overlordId);
        _gameState.SetSession(session);

        Console.WriteLine($"Игра запущена. Тёмный Властелин: {players.First(x => x.Id == overlordId).Name}");
    }

    private void ExecuteGameCommand(Guid playerId, GameCommand command)
    {
        var session = _gameState.Session;

        if (session == null)
            throw new InvalidOperationException(
                "Игра ещё не началась.");

        switch (command.Type)
        {
            case GameCommandType.AskServant:
                session.AskServant(
                    playerId,
                    RequireTarget(command),
                    command.Comment);
                break;

            case GameCommandType.PlayHint:
                session.PlayHint(
                    playerId,
                    RequireCard(command.CardId),
                    command.Comment);

                break;

            case GameCommandType.PlayRedirect:
                session.PlayRedirect(
                    playerId,
                    RequireCard(command.CardId),
                    RequireCard(command.HintCardId),
                    RequireTarget(command),
                    command.Comment);

                break;

            case GameCommandType.PlayFreeze:
                session.PlayFreeze(
                    playerId,
                    RequireCard(command.CardId),
                    RequireCard(command.HintCardId),
                    command.Comment);

                break;
            case GameCommandType.RespondToFreeze:
                session.RespondToFreeze(
                    playerId,
                    command.Comment);

                break;

            case GameCommandType.GiveGlare:
                session.GiveGlare(
                    playerId,
                    RequireTarget(command));

                break;
            case GameCommandType.AcceptGlare:
                session.AcceptGlare(playerId);
                break;

            case GameCommandType.Plead:
                session.SubmitPlea(playerId, command.Comment);
                break;

            case GameCommandType.ResolvePlea:
                session.ResolvePlea(
                    playerId,
                    command.TargetPlayerId
                        ?? session.PendingPleaPlayerId
                        ?? throw new InvalidOperationException("Никто не просит о пощаде."),
                    command.AcceptPlea
                    ?? throw new InvalidOperationException(
                        "Не указано решение по просьбе о пощаде."));

                break;

            default:
                throw new InvalidOperationException(
                    "Неизвестная или недопустимая игровая команда.");
        }
    }

    private static Guid RequireTarget(GameCommand command)
    {
        return command.TargetPlayerId
            ?? throw new InvalidOperationException(
                "Не указан целевой игрок.");
    }

    private static int RequireCard(int? cardId)
    {
        return cardId
            ?? throw new InvalidOperationException(
                "Не указана карта.");
    }

    private List<(ClientConnection Connection, GameSnapshot Snapshot)>
        CreateSnapshots()
    {
        var result = new List<(
            ClientConnection Connection,
            GameSnapshot Snapshot)>();

        var session = _gameState.Session;

        if (session == null)
            return result;

        foreach (var connectionEntry in _connections)
        {
            var snapshot = GameSnapshotFactory.Create(
                session,
                _gameState.SessionId,
                connectionEntry.Key);

            result.Add((
                connectionEntry.Value,
                snapshot));
        }

        return result;
    }

    private async Task SendSnapshotsAsync(
        List<(ClientConnection Connection, GameSnapshot Snapshot)> snapshots,
        Guid requestId)
    {
        var tasks = snapshots.Select(async item =>
        {
            try
            {
            var messageType = item.Snapshot.Status == GameStatus.Finished
                ? GameServerMessageType.GameFinished
                : GameServerMessageType.GameStateUpdated;

            await item.Connection.SendAsync(
                new GameServerMessage
                {
                    Type = messageType,
                    RequestId = requestId,
                    Message = "Состояние игры обновлено.",
                    Snapshot = item.Snapshot
                },
                _jsonOptions);
            }
            catch (IOException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
        });

        await Task.WhenAll(tasks);
    }

    private async Task BroadcastLobbyAsync()
    {
        List<ClientConnection> connections;
        List<ConnectedPlayerInfo> players;

        lock (_stateLock)
        {
            connections = _connections.Values.ToList();

            players = _gameState.Players.Select(x => new ConnectedPlayerInfo
            {
                Id = x.Id,
                Name = x.Name,
                Color = x.Color
            }).ToList();
        }

        var tasks = connections.Select(connection => TrySendAsync(
            connection,
            new GameServerMessage
            {
                Type = GameServerMessageType.PlayerListUpdated,
                Message = "Список игроков обновлён.",
                Players = players
            }));

        await Task.WhenAll(tasks);
    }

    private List<ConnectedPlayerInfo> GetConnectedPlayers()
    {
        lock (_stateLock)
        {
            return _gameState.Players.Select(x => new ConnectedPlayerInfo
            {
                Id = x.Id,
                Name = x.Name,
                Color = x.Color
            }).ToList();
        }
    }

    private async Task RemovePlayerAsync(Guid playerId)
    {
        List<ClientConnection> connections;
        List<ConnectedPlayerInfo> players;
        var gameAborted = false;
        string leftName = "Игрок";

        lock (_stateLock)
        {
            leftName = _gameState.Players.FirstOrDefault(x => x.Id == playerId)?.Name ?? leftName;
            _connections.Remove(playerId);
            _gameState.Players.RemoveAll(x => x.Id == playerId);

            if (_gameState.Session != null)
            {
                _gameState.ClearSession();
                gameAborted = true;
            }

            if (_gameState.Players.Count == 0)
                _gameState.Reset();

            connections = _connections.Values.ToList();
            players = _gameState.Players.Select(x => new ConnectedPlayerInfo
            {
                Id = x.Id,
                Name = x.Name,
                Color = x.Color
            }).ToList();
        }

        Console.WriteLine($"Отключился игрок: {leftName}");

        if (connections.Count == 0)
            return;

        var message = new GameServerMessage
        {
            Type = gameAborted ? GameServerMessageType.GameAborted : GameServerMessageType.PlayerLeft,
            Message = gameAborted
                ? $"{leftName} покинул игру. Партия прервана, вы вернулись в комнату."
                : $"{leftName} покинул комнату.",
            Players = players
        };

        await Task.WhenAll(connections.Select(c => TrySendAsync(c, message)));
    }

    private async Task TrySendAsync(ClientConnection connection, GameServerMessage message)
    {
        try
        {
            await connection.SendAsync(message, _jsonOptions);
        }
        catch (IOException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private async Task SendErrorAsync(
        ClientConnection connection,
        string message,
        Guid? requestId = null)
    {
        await connection.SendAsync(
            new GameServerMessage
            {
                Type = GameServerMessageType.Error,
                RequestId = requestId,
                Message = message
            },
            _jsonOptions);
    }

    private sealed class ClientConnection : IDisposable
    {
        private readonly NetworkStream _stream;
        private readonly ProtocolChannel _channel;

        public ClientConnection(NetworkStream stream, JsonSerializerOptions options)
        {
            _stream = stream;
            _channel = new ProtocolChannel(stream, options);
        }

        public Task<GameCommand?> ReceiveCommandAsync(CancellationToken cancellationToken) =>
            _channel.ReceiveAsync<GameCommand>(FrameType.Command, cancellationToken);

        public Task SendAsync(GameServerMessage message, JsonSerializerOptions options) =>
            _channel.SendJsonAsync(FrameType.ServerMessage, message);

        public void Dispose()
        {
            try
            {
                _channel.SendSignalAsync(FrameType.Close).Wait(500);
            }
            catch
            {
            }

            _channel.Dispose();
            _stream.Dispose();
        }
    }
}
