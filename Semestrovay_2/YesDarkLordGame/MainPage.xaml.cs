using YesDarkLordGame.Services;
using YesDarkLordGame.Shared.Enums;
using YesDarkLordGame.Shared.Networking;
using YesDarkLordGame.ViewModels;

namespace YesDarkLordGame;

public partial class MainPage : ContentPage
{
    private readonly GameClientService _gameClient;
    private readonly List<ConnectedPlayerInfo> _players = new();
    private CardInfo? _selectedHintCard;
    private CardInfo? _selectedActionCard;
    private GameSnapshot? _currentSnapshot;
    private bool _gameStarted;
    private bool _isSendingCommand;
    private bool _refreshing;
    private Guid? _myPlayerId;
    private DateTime _snapshotReceivedAt = DateTime.UtcNow;
    private readonly IDispatcherTimer _idleTimer;

    public MainPage()
    {
        InitializeComponent();

        _gameClient = new GameClientService();
        _gameClient.MessageReceived += OnMessageReceived;
        _gameClient.ConnectionClosed += OnConnectionClosed;

        _idleTimer = Dispatcher.CreateTimer();
        _idleTimer.Interval = TimeSpan.FromSeconds(1);
        _idleTimer.Tick += (_, _) => UpdateIdleLabel();
        _idleTimer.Start();

        ResetGameInterface();
    }

    private async void OnConnectClicked(object sender, EventArgs e)
    {
        var host = HostEntry.Text?.Trim() ?? "";
        var playerName = PlayerNameEntry.Text?.Trim() ?? "";

        if (!int.TryParse(PortEntry.Text, out var port) || port < 1 || port > 65535)
        {
            await DisplayAlert("Ошибка", "Введите корректный порт от 1 до 65535.", "ОК");
            return;
        }

        if (string.IsNullOrWhiteSpace(host))
        {
            await DisplayAlert("Ошибка", "Введите адрес сервера.", "ОК");
            return;
        }

        if (string.IsNullOrWhiteSpace(playerName))
        {
            await DisplayAlert("Ошибка", "Введите имя игрока.", "ОК");
            return;
        }

        ConnectButton.IsEnabled = false;
        StatusLabel.Text = "Подключение к серверу...";

        try
        {
            await _gameClient.ConnectAsync(host, port, playerName);

            ConnectionPanel.IsVisible = false;
            LobbyPanel.IsVisible = true;
            GamePanel.IsVisible = false;
            StatusLabel.Text = "Соединение установлено.";
            LobbyStatusLabel.Text = "Ожидаем ответ сервера...";
        }
        catch (Exception exception)
        {
            ConnectButton.IsEnabled = true;
            StatusLabel.Text = "Не удалось подключиться.";
            await DisplayAlert("Ошибка подключения", exception.Message, "ОК");
        }
    }

    private void OnMessageReceived(GameServerMessage message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            switch (message.Type)
            {
                case GameServerMessageType.Connected:
                    _myPlayerId = message.PlayerId;
                    UpdatePlayers(message.Players);
                    break;

                case GameServerMessageType.PlayerJoined:
                case GameServerMessageType.PlayerLeft:
                case GameServerMessageType.PlayerListUpdated:
                    UpdatePlayers(message.Players);
                    break;

                case GameServerMessageType.GameStarted:
                case GameServerMessageType.GameStateUpdated:
                case GameServerMessageType.GameFinished:
                    if (message.Snapshot != null)
                        UpdateGameScreen(message.Snapshot);
                    break;

                case GameServerMessageType.GameAborted:
                    ReturnToLobby(message.Message);
                    UpdatePlayers(message.Players);
                    break;

                case GameServerMessageType.Error:
                    StatusLabel.Text = message.Message;

                    if (GamePanel.IsVisible)
                        ActionHintLabel.Text = "⚠ " + message.Message;
                    else
                        LobbyStatusLabel.Text = message.Message;
                    break;
            }
        });
    }

    private void ReturnToLobby(string message)
    {
        _gameStarted = false;
        ResetGameInterface();
        GamePanel.IsVisible = false;
        LobbyPanel.IsVisible = true;
        ConnectionPanel.IsVisible = false;
        StatusLabel.Text = message;
    }

    private void UpdatePlayers(List<ConnectedPlayerInfo>? players)
    {
        if (players == null)
            return;

        _players.Clear();
        _players.AddRange(players);

        PlayersCollection.ItemsSource = _players
            .Select((p, i) => LobbyPlayerView.From(p, i == 0, p.Id == _myPlayerId))
            .ToList();

        var me = _players.FirstOrDefault(p => p.Id == _myPlayerId);
        LobbyYourNameLabel.Text = me == null ? "Ваше имя не определено" : $"Вы вошли как: {me.Name}";
        LobbyStatusLabel.Text = $"В комнате: {_players.Count} из 6 игроков";

        var isHost = _players.Count > 0 && _players[0].Id == _myPlayerId;
        HostPanel.IsVisible = isHost && !_gameStarted;
        StartGameButton.IsEnabled = _players.Count >= 3;

        if (isHost)
        {
            var previous = (StartOverlordPicker.SelectedItem as OverlordChoice)?.Id;
            var choices = new List<OverlordChoice> { new() { Id = null, Title = "По жребию (случайно)" } };
            choices.AddRange(_players.Select(p => new OverlordChoice { Id = p.Id, Title = p.Name }));
            StartOverlordPicker.ItemsSource = choices;
            StartOverlordPicker.SelectedItem = choices.FirstOrDefault(c => c.Id == previous) ?? choices[0];
        }
    }

    private async void OnStartGameClicked(object sender, EventArgs e)
    {
        var chosen = (StartOverlordPicker.SelectedItem as OverlordChoice)?.Id;

        try
        {
            StartGameButton.IsEnabled = false;
            await _gameClient.SendCommandAsync(new GameCommand
            {
                Type = GameCommandType.StartGame,
                TargetPlayerId = chosen
            });
        }
        catch (Exception exception)
        {
            await DisplayAlert("Ошибка", exception.Message, "ОК");
        }
        finally
        {
            StartGameButton.IsEnabled = _players.Count >= 3;
        }
    }

    private async void OnDisconnectClicked(object sender, EventArgs e)
    {
        await _gameClient.DisconnectAsync();
        ShowConnectionScreen("Вы отключились от сервера.");
    }

    private void OnConnectionClosed(string message)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            ShowConnectionScreen(message);
            await DisplayAlert("Соединение прервано", message, "ОК");
        });
    }

    private void ShowConnectionScreen(string status)
    {
        _players.Clear();
        _gameStarted = false;
        _myPlayerId = null;
        PlayersCollection.ItemsSource = null;
        LobbyYourNameLabel.Text = "Вы ещё не подключены";
        ResetGameInterface();

        LobbyPanel.IsVisible = false;
        GamePanel.IsVisible = false;
        ConnectionPanel.IsVisible = true;
        ConnectButton.IsEnabled = true;
        StatusLabel.Text = status;
    }

    private void ResetGameInterface()
    {
        _currentSnapshot = null;
        _selectedHintCard = null;
        _selectedActionCard = null;

        GamePlayersCollection.ItemsSource = null;
        HintCardsCollection.ItemsSource = null;
        ActionCardsCollection.ItemsSource = null;
        HistoryCollection.ItemsSource = null;
        TargetPlayerPicker.ItemsSource = null;

        YourPlayerLabel.Text = "";
        GameStatusLabel.Text = "";
        ActionHintLabel.Text = "Подключитесь к игре, чтобы начать.";
        IdleLabel.Text = "";
        FreezePanel.IsVisible = false;
        PleaPanel.IsVisible = false;
        FinishedPanel.IsVisible = false;
        SelectedHintLabel.Text = "Карта намёка не выбрана";
        SelectedActionLabel.Text = "Карта действия не выбрана";

        foreach (var b in AllButtons())
            b.IsEnabled = false;
    }

    private IEnumerable<Button> AllButtons() => new[]
    {
        PlayHintButton, PlayRedirectButton, PlayFreezeButton, RespondToFreezeButton, AcceptGlareButton,
        AskServantButton, GiveGlareButton, PleadButton, AcceptPleaButton, RejectPleaButton, NextGameButton
    };

    private static string PhaseText(GameSnapshot s, string? activeName, string? pleaName) => s.Phase switch
    {
        GamePhase.WaitingForOverlord => "Тёмный Властелин выбирает, кого допросить",
        GamePhase.ServantTurn => $"Допрос: оправдывается {activeName}",
        GamePhase.WaitingForPlea => $"{pleaName} получил третий взор и молит о пощаде",
        GamePhase.Finished => "Игра окончена",
        _ => "Ожидание"
    };

    private void UpdateGameScreen(GameSnapshot snapshot)
    {
        _refreshing = true;

        try
        {
            _currentSnapshot = snapshot;
            _snapshotReceivedAt = DateTime.UtcNow;
            _gameStarted = snapshot.Status != GameStatus.Waiting;
            _myPlayerId = snapshot.YourPlayerId;

            GamePanel.IsVisible = true;
            LobbyPanel.IsVisible = false;
            ConnectionPanel.IsVisible = false;

            var me = snapshot.Players.FirstOrDefault(p => p.Id == snapshot.YourPlayerId);
            var active = snapshot.Players.FirstOrDefault(p => p.Id == snapshot.ActivePlayerId);
            var plea = snapshot.Players.FirstOrDefault(p => p.Id == snapshot.PendingPleaPlayerId);

            YourPlayerLabel.Text = me == null
                ? "Вы: не определён"
                : $"Вы: {me.Name} — {(me.Role == PlayerRole.Overlord ? "Тёмный Властелин" : "слуга")}";
            GameStatusLabel.Text = PhaseText(snapshot, active?.Name, plea?.Name);

            GamePlayersCollection.ItemsSource = snapshot.Players.Select(p => PlayerView.From(p, snapshot)).ToList();
            HistoryCollection.ItemsSource = snapshot.History
                .AsEnumerable().Reverse().Take(60).Select(HistoryView.From).ToList();

            var hints = snapshot.YourHand?.HintCards ?? new List<CardInfo>();
            var actions = snapshot.YourHand?.ActionCards ?? new List<CardInfo>();
            HintCardsCollection.ItemsSource = hints;
            ActionCardsCollection.ItemsSource = actions;
            _selectedHintCard = hints.FirstOrDefault(c => c.Id == _selectedHintCard?.Id);
            _selectedActionCard = actions.FirstOrDefault(c => c.Id == _selectedActionCard?.Id);
            HintCardsCollection.SelectedItem = _selectedHintCard;
            ActionCardsCollection.SelectedItem = _selectedActionCard;
            UpdateSelectionLabels();

            HandPanel.IsVisible = me?.Role == PlayerRole.Servant;

            var freezePlayer = snapshot.Players.FirstOrDefault(p => p.Id == snapshot.ActiveFreezePlayerId);
            FreezePanel.IsVisible = freezePlayer != null && snapshot.Phase == GamePhase.ServantTurn;
            FreezeImage.Source = snapshot.ActiveFreezeHintImagePath;
            FreezeStatusLabel.Text = snapshot.MustRespondToFreeze
                ? "ЗАМРИ! Рассказчик должен ответить на новый намёк."
                : "Последнее «Замри!» уже учтено.";
            ActiveFreezeLabel.Text = freezePlayer == null
                ? ""
                : $"Вмешался: {freezePlayer.Name}\n{snapshot.ActiveFreezeHintCardName}";

            PleaPanel.IsVisible = snapshot.Phase == GamePhase.WaitingForPlea;
            PleaTitleLabel.Text = plea == null ? "" : $"{plea.Name} просит о пощаде";
            PleaTextLabel.Text = string.IsNullOrWhiteSpace(snapshot.PleaText)
                ? "Слуга ещё не произнёс мольбу."
                : $"«{snapshot.PleaText}»";

            UpdateFinishedPanel(snapshot);

            UpdateTargetPicker(snapshot, me);
            UpdateActionButtons(snapshot);
            UpdateIdleLabel();
        }
        finally
        {
            _refreshing = false;
        }
    }

    private void UpdateFinishedPanel(GameSnapshot snapshot)
    {
        FinishedPanel.IsVisible = snapshot.Status == GameStatus.Finished;

        if (!FinishedPanel.IsVisible)
            return;

        var loser = snapshot.Players.FirstOrDefault(p => p.Id == snapshot.LoserId);
        WinnerLabel.Text = loser == null
            ? "Игра окончена!"
            : $"Виновен: {loser.Name}. Третий взор — и пощады нет!";

        var iAmLoser = snapshot.LoserId == snapshot.YourPlayerId;
        NextGameLabel.Text = iAmLoser
            ? "Следующим Тёмным Властелином станете вы — или назовите другого игрока."
            : $"{loser?.Name} решает, кто станет Тёмным Властелином в следующей игре.";

        NextOverlordPicker.IsVisible = iAmLoser;
        NextGameButton.IsVisible = iAmLoser;

        if (iAmLoser)
        {
            var previous = (NextOverlordPicker.SelectedItem as PlayerPublicInfo)?.Id ?? snapshot.YourPlayerId;
            NextOverlordPicker.ItemsSource = snapshot.Players;
            NextOverlordPicker.SelectedItem = snapshot.Players.FirstOrDefault(p => p.Id == previous);
        }
    }

    private void UpdateTargetPicker(GameSnapshot snapshot, PlayerPublicInfo? me)
    {
        if (me == null)
            return;

        var previous = (TargetPlayerPicker.SelectedItem as PlayerPublicInfo)?.Id;

        var candidates = snapshot.Players
            .Where(p => p.Role == PlayerRole.Servant && !p.IsEliminated && p.Id != snapshot.YourPlayerId)
            .ToList();

        TargetPlayerPicker.ItemsSource = candidates;

        var selected = candidates.FirstOrDefault(p => p.Id == previous);

        if (selected == null && me.Role == PlayerRole.Overlord && snapshot.ActivePlayerId.HasValue)
            selected = candidates.FirstOrDefault(p => p.Id == snapshot.ActivePlayerId);

        TargetPlayerPicker.SelectedItem = selected;
    }

    private void UpdateActionButtons(GameSnapshot snapshot)
    {
        var a = GameActionAvailability.Calculate(snapshot);
        var me = snapshot.Players.FirstOrDefault(p => p.Id == snapshot.YourPlayerId);
        var isOverlord = me?.Role == PlayerRole.Overlord;

        PlayHintButton.IsEnabled = a.CanPlayHint;
        PlayRedirectButton.IsEnabled = a.CanRedirect;
        PlayFreezeButton.IsEnabled = a.CanFreeze;
        RespondToFreezeButton.IsEnabled = a.CanRespondToFreeze;
        AcceptGlareButton.IsEnabled = a.CanAcceptGlare;
        AskServantButton.IsEnabled = a.CanAskServant;
        GiveGlareButton.IsEnabled = a.CanGiveGlare;
        PleadButton.IsEnabled = a.CanPlead;
        AcceptPleaButton.IsEnabled = a.CanResolvePlea;
        RejectPleaButton.IsEnabled = a.CanResolvePlea;
        NextGameButton.IsEnabled = a.CanStartNextGame;

        PlayHintButton.IsVisible = PlayRedirectButton.IsVisible = PlayFreezeButton.IsVisible =
            RespondToFreezeButton.IsVisible = AcceptGlareButton.IsVisible = !isOverlord;
        AskServantButton.IsVisible = GiveGlareButton.IsVisible = isOverlord;
        PleadButton.IsVisible = !isOverlord;
        AcceptPleaButton.IsVisible = RejectPleaButton.IsVisible = isOverlord;

        ControlsPanel.IsVisible = snapshot.Status == GameStatus.InProgress;

        TargetLabel.Text = isOverlord ? "Слуга (для допроса или взора)" : "На кого перевести стрелки";
        EditorTitleLabel.Text = isOverlord
            ? "Ваш вопрос слуге (необязательно)"
            : a.CanPlead ? "Ваша мольба о пощаде"
            : a.CanRespondToFreeze ? "Как вы учитываете новый намёк?"
            : a.CanFreeze ? "Ваша реплика, связанная с рассказом"
            : "Ваш рассказ (как намёк связан с оправданием)";

        ActionHintLabel.Text = BuildHint(snapshot, a, me);

        if (_isSendingCommand)
            SetButtonsEnabled(false);
    }

    private static string BuildHint(GameSnapshot s, GameActionAvailability a, PlayerPublicInfo? me)
    {
        if (me == null) return "Не удалось определить вашего игрока.";
        if (s.Status == GameStatus.Finished) return "Игра окончена.";

        if (me.Role == PlayerRole.Overlord)
        {
            if (a.CanResolvePlea) return "Слуга молит о пощаде. Если мольба убедительна — примите её (слуга потянет карту), иначе отклоните.";
            if (a.CanAskServant) return "Вы Тёмный Властелин. Выберите слугу и допросите его (после взора — другого слугу).";
            if (a.CanGiveGlare) return "Слуга оправдывается. Если он медлит, скучен или дерзок — бросьте испепеляющий взор.";
            return "Ожидайте.";
        }

        if (a.CanPlead) return "Третий взор! Умоляйте Властелина о пощаде — по-настоящему.";
        if (s.Phase == GamePhase.WaitingForPlea) return "Ждём решения Властелина о пощаде.";
        if (a.CanRespondToFreeze) return "Вас прервали! Ответьте на новый намёк и продолжите историю.";

        if (s.ActivePlayerId == s.YourPlayerId && s.Phase == GamePhase.ServantTurn)
        {
            if (a.CanAcceptGlare) return "Вам нечем закончить ход (нет «Перевода стрелок» или намёков). Примите испепеляющий взор.";
            return "Ваш ход. Оправдывайтесь намёками (до 2 отдельно) и завершите «Переводом стрелок» с намёком.";
        }

        if (a.CanFreeze) return "Можно вмешаться: карта «Замри!» + намёк.";
        if (s.Phase == GamePhase.ServantTurn) return "Допрашивают другого слугу. Слушайте внимательно.";
        return "Властелин выбирает следующего слугу.";
    }

    private void UpdateIdleLabel()
    {
        var s = _currentSnapshot;

        if (s == null || s.Phase != GamePhase.ServantTurn)
        {
            IdleLabel.Text = "";
            return;
        }

        var seconds = s.IdleSeconds + (int)(DateTime.UtcNow - _snapshotReceivedAt).TotalSeconds;
        IdleLabel.Text = $"Тишина: {seconds} с";
        IdleLabel.TextColor = seconds >= 10 ? Color.FromArgb("#FF7A7A") : Color.FromArgb("#A59BAE");
    }

    private void OnHintCardSelected(object sender, SelectionChangedEventArgs e)
    {
        if (_refreshing) return;
        _selectedHintCard = e.CurrentSelection.FirstOrDefault() as CardInfo;
        UpdateSelectionLabels();
    }

    private void OnActionCardSelected(object sender, SelectionChangedEventArgs e)
    {
        if (_refreshing) return;
        _selectedActionCard = e.CurrentSelection.FirstOrDefault() as CardInfo;
        UpdateSelectionLabels();
    }

    private void UpdateSelectionLabels()
    {
        SelectedHintLabel.Text = _selectedHintCard == null
            ? "Карта намёка не выбрана"
            : $"Выбран намёк: {_selectedHintCard.Name}";

        SelectedActionLabel.Text = _selectedActionCard == null
            ? "Карта действия не выбрана"
            : $"Выбрано действие: {_selectedActionCard.Name}";
    }

    private GameActionAvailability? GetAvailability() =>
        _currentSnapshot == null ? null : GameActionAvailability.Calculate(_currentSnapshot);

    private async Task SendGameCommandAsync(GameCommand command, bool clearEditor = false)
    {
        if (_isSendingCommand)
            return;

        _isSendingCommand = true;
        SetButtonsEnabled(false);

        try
        {
            await _gameClient.SendCommandAsync(command);

            if (clearEditor)
                StoryEditor.Text = "";
        }
        catch (Exception exception)
        {
            await DisplayAlert("Ошибка отправки команды", exception.Message, "ОК");
        }
        finally
        {
            _isSendingCommand = false;

            if (_currentSnapshot != null)
                UpdateActionButtons(_currentSnapshot);
        }
    }

    private void SetButtonsEnabled(bool enabled)
    {
        foreach (var b in AllButtons())
            b.IsEnabled = enabled && b.IsEnabled;
    }

    private string Story => StoryEditor.Text?.Trim() ?? "";

    private async void OnPlayHintClicked(object sender, EventArgs e)
    {
        if (GetAvailability()?.CanPlayHint != true)
        {
            await DisplayAlert("Недоступно", "Сейчас нельзя сыграть намёк.", "ОК");
            return;
        }

        if (_selectedHintCard == null)
        {
            await DisplayAlert("Внимание", "Выберите карту намёка.", "ОК");
            return;
        }

        if (Story.Length == 0)
        {
            await DisplayAlert("Внимание", "Напишите рассказ, связанный с намёком.", "ОК");
            return;
        }

        await SendGameCommandAsync(new GameCommand
        {
            Type = GameCommandType.PlayHint,
            CardId = _selectedHintCard.Id,
            Comment = Story
        }, true);
    }

    private async void OnPlayRedirectClicked(object sender, EventArgs e)
    {
        if (GetAvailability()?.CanRedirect != true)
        {
            await DisplayAlert("Недоступно", "Сейчас нельзя перевести стрелки.", "ОК");
            return;
        }

        if (_selectedActionCard is not { CanRedirect: true } || _selectedHintCard == null)
        {
            await DisplayAlert("Внимание", "Выберите карту действия с «Переводом стрелок» и карту намёка.", "ОК");
            return;
        }

        if (TargetPlayerPicker.SelectedItem is not PlayerPublicInfo target)
        {
            await DisplayAlert("Внимание", "Выберите слугу, на которого переводите стрелки.", "ОК");
            return;
        }

        if (Story.Length == 0)
        {
            await DisplayAlert("Внимание", "Объясните, как намёк связан с оправданием.", "ОК");
            return;
        }

        await SendGameCommandAsync(new GameCommand
        {
            Type = GameCommandType.PlayRedirect,
            CardId = _selectedActionCard.Id,
            HintCardId = _selectedHintCard.Id,
            TargetPlayerId = target.Id,
            Comment = Story
        }, true);
    }

    private async void OnPlayFreezeClicked(object sender, EventArgs e)
    {
        if (GetAvailability()?.CanFreeze != true)
        {
            await DisplayAlert("Недоступно", "Сейчас нельзя сказать «Замри!».", "ОК");
            return;
        }

        if (_selectedActionCard is not { CanFreeze: true } || _selectedHintCard == null)
        {
            await DisplayAlert("Внимание", "Выберите карту действия с «Замри!» и карту намёка.", "ОК");
            return;
        }

        if (Story.Length == 0)
        {
            await DisplayAlert("Внимание", "Напишите реплику, связанную с рассказом.", "ОК");
            return;
        }

        await SendGameCommandAsync(new GameCommand
        {
            Type = GameCommandType.PlayFreeze,
            CardId = _selectedActionCard.Id,
            HintCardId = _selectedHintCard.Id,
            Comment = Story
        }, true);
    }

    private async void OnRespondToFreezeClicked(object sender, EventArgs e)
    {
        if (GetAvailability()?.CanRespondToFreeze != true)
        {
            await DisplayAlert("Недоступно", "Нет «Замри!», требующего ответа.", "ОК");
            return;
        }

        if (Story.Length == 0)
        {
            await DisplayAlert("Внимание", "Продолжите рассказ с учётом нового намёка.", "ОК");
            return;
        }

        await SendGameCommandAsync(new GameCommand
        {
            Type = GameCommandType.RespondToFreeze,
            Comment = Story
        }, true);
    }

    private async void OnAcceptGlareClicked(object sender, EventArgs e)
    {
        if (GetAvailability()?.CanAcceptGlare != true)
        {
            await DisplayAlert("Недоступно", "У вас ещё есть чем оправдываться.", "ОК");
            return;
        }

        await SendGameCommandAsync(new GameCommand { Type = GameCommandType.AcceptGlare });
    }

    private async void OnAskServantClicked(object sender, EventArgs e)
    {
        if (GetAvailability()?.CanAskServant != true)
        {
            await DisplayAlert("Недоступно", "Сейчас нельзя вызвать слугу.", "ОК");
            return;
        }

        if (TargetPlayerPicker.SelectedItem is not PlayerPublicInfo target)
        {
            await DisplayAlert("Внимание", "Выберите слугу.", "ОК");
            return;
        }

        if (_currentSnapshot?.LastGlaredPlayerId == target.Id)
        {
            await DisplayAlert("Внимание", "После взора нужно допросить другого слугу.", "ОК");
            return;
        }

        await SendGameCommandAsync(new GameCommand
        {
            Type = GameCommandType.AskServant,
            TargetPlayerId = target.Id,
            Comment = Story
        }, true);
    }

    private async void OnGiveGlareClicked(object sender, EventArgs e)
    {
        if (GetAvailability()?.CanGiveGlare != true)
        {
            await DisplayAlert("Недоступно", "Взор можно бросить только во время допроса.", "ОК");
            return;
        }

        if (TargetPlayerPicker.SelectedItem is not PlayerPublicInfo target)
        {
            await DisplayAlert("Внимание", "Выберите слугу, на которого падёт взор.", "ОК");
            return;
        }

        await SendGameCommandAsync(new GameCommand
        {
            Type = GameCommandType.GiveGlare,
            TargetPlayerId = target.Id
        });
    }

    private async void OnPleadClicked(object sender, EventArgs e)
    {
        if (GetAvailability()?.CanPlead != true)
            return;

        if (Story.Length == 0)
        {
            await DisplayAlert("Внимание", "Напишите мольбу в поле ниже.", "ОК");
            return;
        }

        await SendGameCommandAsync(new GameCommand
        {
            Type = GameCommandType.Plead,
            Comment = Story
        }, true);
    }

    private async void OnAcceptPleaClicked(object sender, EventArgs e) => await ResolvePleaAsync(true);

    private async void OnRejectPleaClicked(object sender, EventArgs e) => await ResolvePleaAsync(false);

    private async Task ResolvePleaAsync(bool accept)
    {
        if (GetAvailability()?.CanResolvePlea != true || _currentSnapshot?.PendingPleaPlayerId == null)
        {
            await DisplayAlert("Недоступно", "Сейчас нет мольбы о пощаде.", "ОК");
            return;
        }

        await SendGameCommandAsync(new GameCommand
        {
            Type = GameCommandType.ResolvePlea,
            TargetPlayerId = _currentSnapshot.PendingPleaPlayerId,
            AcceptPlea = accept
        });
    }

    private async void OnNextGameClicked(object sender, EventArgs e)
    {
        if (GetAvailability()?.CanStartNextGame != true)
            return;

        var chosen = (NextOverlordPicker.SelectedItem as PlayerPublicInfo)?.Id ?? _currentSnapshot!.YourPlayerId;

        await SendGameCommandAsync(new GameCommand
        {
            Type = GameCommandType.StartNextGame,
            TargetPlayerId = chosen
        });
    }

    private void OnToggleRulesClicked(object sender, EventArgs e) =>
        RulesPanel.IsVisible = !RulesPanel.IsVisible;
}
