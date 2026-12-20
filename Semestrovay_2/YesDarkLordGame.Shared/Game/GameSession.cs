using YesDarkLordGame.Shared.Enums;
using YesDarkLordGame.Shared.Models;

namespace YesDarkLordGame.Shared.Game;

public class GameSession
{
    private readonly Random _random;
    private readonly Dictionary<int, GameCard> _cards;
    private readonly List<int> _hintDeck;
    private readonly List<int> _actionDeck;
    private readonly List<int> _discardedHintCards = new();
    private readonly List<int> _discardedActionCards = new();
    private int _currentTurnHintCount;
    private bool _mustRespondToFreeze;
    private Guid? _activeFreezePlayerId;
    private int? _activeFreezeHintCardId;

    public IReadOnlyCollection<GameCard> Cards => _cards.Values;
    public List<Player> Players { get; }
    public List<GameEvent> History { get; } = new();

    public Guid? OverlordId { get; private set; }
    public Guid? ActivePlayerId { get; private set; }
    public Guid? LastGlaredPlayerId { get; private set; }
    public Guid? PendingPleaPlayerId { get; private set; }
    public string PleaText { get; private set; } = "";
    public Guid? LoserId { get; private set; }
    public Guid? EliminatedPlayerId => LoserId;
    public GamePhase Phase { get; private set; } = GamePhase.WaitingForPlayers;
    public GameStatus Status { get; private set; } = GameStatus.Waiting;
    public DateTime LastActionAtUtc { get; private set; } = DateTime.UtcNow;

    public bool MustRespondToFreeze => _mustRespondToFreeze;
    public int CurrentTurnHintCount => _currentTurnHintCount;
    public Guid? ActiveFreezePlayerId => _activeFreezePlayerId;
    public int? ActiveFreezeHintCardId => _activeFreezeHintCardId;
    public string? ActiveFreezeHintCardName =>
        _activeFreezeHintCardId.HasValue && _cards.TryGetValue(_activeFreezeHintCardId.Value, out var card)
            ? card.Name : null;
    public string? ActiveFreezeHintImagePath =>
        _activeFreezeHintCardId.HasValue && _cards.TryGetValue(_activeFreezeHintCardId.Value, out var card)
            ? card.ImagePath : null;

    public GameSession(List<Player> players, List<GameCard> cards, Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(cards);

        if (players.Count < GameRules.MinPlayers || players.Count > GameRules.MaxPlayers)
            throw new ArgumentException($"Для игры нужно от {GameRules.MinPlayers} до {GameRules.MaxPlayers} игроков.");

        if (players.Select(p => p.Id).Distinct().Count() != players.Count)
            throw new ArgumentException("Игроки должны иметь уникальные идентификаторы.");

        if (players.Any(p => string.IsNullOrWhiteSpace(p.Name)))
            throw new ArgumentException("У каждого игрока должно быть имя.");

        if (cards.Select(c => c.Id).Distinct().Count() != cards.Count)
            throw new ArgumentException("Карты должны иметь уникальные идентификаторы.");

        if (cards.Any(c => c.Id <= 0))
            throw new ArgumentException("Идентификаторы карт должны быть положительными.");

        _random = random ?? Random.Shared;
        _cards = cards.ToDictionary(c => c.Id);
        _hintDeck = Shuffle(cards.Where(c => c.Type == CardType.Hint).Select(c => c.Id).ToList());
        _actionDeck = Shuffle(cards.Where(c => c.Type == CardType.Action).Select(c => c.Id).ToList());

        var needed = (players.Count - 1) * GameRules.HandSize;
        if (_hintDeck.Count < needed || _actionDeck.Count < needed)
            throw new ArgumentException("Недостаточно карт для начала игры.");

        Players = players;
        Phase = GamePhase.WaitingForStart;
    }

    private List<int> Shuffle(List<int> cards)
    {
        for (var i = cards.Count - 1; i > 0; i--)
        {
            var j = _random.Next(i + 1);
            (cards[i], cards[j]) = (cards[j], cards[i]);
        }

        return cards;
    }

    private Player GetPlayer(Guid playerId) =>
        Players.FirstOrDefault(p => p.Id == playerId)
        ?? throw new InvalidOperationException("Игрок не найден.");

    private List<Player> GetServants() =>
        Players.Where(p => p.Role == PlayerRole.Servant && !p.IsEliminated).ToList();

    private Player GetServant(Guid playerId)
    {
        var player = GetPlayer(playerId);

        if (player.Role != PlayerRole.Servant || player.IsEliminated)
            throw new InvalidOperationException("Игрок не является действующим слугой.");

        return player;
    }

    private GameCard GetCard(int cardId) =>
        _cards.TryGetValue(cardId, out var card)
            ? card
            : throw new InvalidOperationException("Карта не найдена.");

    private void AddEvent(Guid playerId, string description, int? cardId = null)
    {
        var player = GetPlayer(playerId);
        LastActionAtUtc = DateTime.UtcNow;

        History.Add(new GameEvent
        {
            Time = DateTime.UtcNow,
            PlayerId = player.Id,
            PlayerName = player.Name,
            PlayerColor = player.Color,
            Description = description,
            CardId = cardId,
            CardImagePath = cardId.HasValue && _cards.TryGetValue(cardId.Value, out var card) ? card.ImagePath : ""
        });
    }

    private int? TryDraw(List<int> deck, List<int> discard)
    {
        if (deck.Count == 0 && discard.Count > 0)
        {
            deck.AddRange(Shuffle(discard.ToList()));
            discard.Clear();
        }

        if (deck.Count == 0)
            return null;

        var cardId = deck[0];
        deck.RemoveAt(0);
        return cardId;
    }

    private int? TryDrawHintCard() => TryDraw(_hintDeck, _discardedHintCards);
    private int? TryDrawActionCard() => TryDraw(_actionDeck, _discardedActionCards);

    private void DealFullHand(Player player)
    {
        for (var i = 0; i < GameRules.HandSize; i++)
        {
            if (TryDrawHintCard() is int h) player.HintCards.Add(h);
            if (TryDrawActionCard() is int a) player.ActionCards.Add(a);
        }
    }

    private void RefillHintCards(Player player)
    {
        while (player.HintCards.Count < GameRules.HandSize && TryDrawHintCard() is int h)
            player.HintCards.Add(h);
    }

    private void DiscardHintCard(Player player, int cardId)
    {
        if (!player.HintCards.Remove(cardId))
            throw new InvalidOperationException("У игрока нет этой карты намёка.");

        _discardedHintCards.Add(cardId);
    }

    private void DiscardActionCard(Player player, int cardId)
    {
        if (!player.ActionCards.Remove(cardId))
            throw new InvalidOperationException("У игрока нет этой карты действия.");

        _discardedActionCards.Add(cardId);
    }

    private void ValidateActiveTurn(Guid playerId)
    {
        if (Status != GameStatus.InProgress)
            throw new InvalidOperationException("Игра не запущена.");

        if (Phase != GamePhase.ServantTurn)
            throw new InvalidOperationException("Сейчас не идёт ход слуги.");

        if (ActivePlayerId != playerId)
            throw new InvalidOperationException("Сейчас не ход этого игрока.");
    }

    private void ValidateOverlord(Guid overlordId)
    {
        if (Status != GameStatus.InProgress || OverlordId != overlordId)
            throw new InvalidOperationException("Это может сделать только Тёмный Властелин.");
    }

    public void StartGame(Guid overlordId)
    {
        if (Phase != GamePhase.WaitingForStart)
            throw new InvalidOperationException("Игра уже началась.");

        var overlord = GetPlayer(overlordId);

        foreach (var player in Players)
        {
            player.Role = player.Id == overlordId ? PlayerRole.Overlord : PlayerRole.Servant;
            player.HintCards.Clear();
            player.ActionCards.Clear();
            player.GlareCount = 0;
            player.IsEliminated = false;
        }

        OverlordId = overlordId;

        foreach (var servant in GetServants())
            DealFullHand(servant);

        ActivePlayerId = null;
        LastGlaredPlayerId = null;
        PendingPleaPlayerId = null;
        LoserId = null;
        PleaText = "";
        _mustRespondToFreeze = false;
        _activeFreezePlayerId = null;
        _activeFreezeHintCardId = null;
        _currentTurnHintCount = 0;
        Status = GameStatus.InProgress;
        Phase = GamePhase.WaitingForOverlord;

        AddEvent(overlord.Id, "Игра началась. Тёмный Властелин выбирает, кого допросить первым.");
    }

    public void AskServant(Guid overlordId, Guid servantId) =>
        AskServant(overlordId, servantId, "Чем закончилась порученная миссия?");

    public void AskServant(Guid overlordId, Guid servantId, string question)
    {
        ValidateOverlord(overlordId);

        if (Phase != GamePhase.WaitingForOverlord)
            throw new InvalidOperationException("Сейчас Властелин не может выбрать слугу.");

        if (string.IsNullOrWhiteSpace(question))
            question = "Чем закончилась порученная миссия?";

        var servant = GetServant(servantId);

        if (LastGlaredPlayerId == servantId)
            throw new InvalidOperationException("После испепеляющего взора нужно спросить другого слугу.");

        LastGlaredPlayerId = null;
        _mustRespondToFreeze = false;
        _activeFreezePlayerId = null;
        _activeFreezeHintCardId = null;
        ActivePlayerId = servantId;
        _currentTurnHintCount = 0;
        Phase = GamePhase.ServantTurn;

        AddEvent(overlordId, $"Тёмный Властелин спросил {servant.Name}: «{question.Trim()}»");

        if (servant.HintCards.Count == 0)
        {
            AddEvent(servantId, "В начале хода у слуги нет карт намёков.");
            GiveGlareInternal(servant);
        }
    }

    public void GiveGlare(Guid overlordId, Guid servantId)
    {
        ValidateOverlord(overlordId);

        if (Phase != GamePhase.ServantTurn)
            throw new InvalidOperationException("Испепеляющий взор можно бросить только во время допроса.");

        var servant = GetServant(servantId);

        AddEvent(overlordId, $"Тёмный Властелин бросает испепеляющий взор на {servant.Name}.");
        GiveGlareInternal(servant);
    }

    public void PlayHint(Guid playerId, int cardId, string story)
    {
        ValidateActiveTurn(playerId);

        if (_mustRespondToFreeze)
            throw new InvalidOperationException("Сначала ответьте на «Замри!».");

        if (string.IsNullOrWhiteSpace(story))
            throw new InvalidOperationException("Расскажите, как намёк связан с оправданием.");

        if (_currentTurnHintCount >= GameRules.MaxHintsPerTurn - 1)
            throw new InvalidOperationException("Третий намёк можно сыграть только вместе с «Переводом стрелок».");

        var player = GetServant(playerId);
        var card = GetCard(cardId);

        if (card.Type != CardType.Hint)
            throw new InvalidOperationException("Нужна карта намёка.");

        if (!player.HintCards.Contains(cardId))
            throw new InvalidOperationException("У игрока нет этой карты намёка.");

        DiscardHintCard(player, cardId);
        _currentTurnHintCount++;
        AddEvent(playerId, story.Trim(), cardId);
    }

    public void PlayRedirect(Guid playerId, int actionCardId, int hintCardId, Guid targetPlayerId, string story)
    {
        ValidateActiveTurn(playerId);

        if (_mustRespondToFreeze)
            throw new InvalidOperationException("Сначала ответьте на «Замри!».");

        if (playerId == targetPlayerId)
            throw new InvalidOperationException("Нельзя перевести стрелки на себя.");

        var player = GetServant(playerId);
        var target = GetServant(targetPlayerId);
        var actionCard = GetCard(actionCardId);
        var hintCard = GetCard(hintCardId);

        if (actionCard.Type != CardType.Action || !actionCard.CanRedirect)
            throw new InvalidOperationException("Эта карта не даёт «Перевод стрелок».");

        if (!player.ActionCards.Contains(actionCardId))
            throw new InvalidOperationException("У игрока нет этой карты действия.");

        if (hintCard.Type != CardType.Hint || !player.HintCards.Contains(hintCardId))
            throw new InvalidOperationException("«Перевод стрелок» играется вместе с картой намёка из вашей руки.");

        if (_currentTurnHintCount >= GameRules.MaxHintsPerTurn)
            throw new InvalidOperationException("За ход нельзя сыграть больше трёх намёков.");

        if (string.IsNullOrWhiteSpace(story))
            throw new InvalidOperationException("Объясните, как намёк связан с оправданием и почему виноват другой.");

        DiscardActionCard(player, actionCardId);
        DiscardHintCard(player, hintCardId);
        AddEvent(playerId, story.Trim(), hintCardId);
        AddEvent(playerId, $"{player.Name} переводит стрелки на {target.Name}.", actionCardId);

        RefillHintCards(player);

        if (TryDrawActionCard() is int bonus)
            target.ActionCards.Add(bonus);

        _mustRespondToFreeze = false;
        _activeFreezePlayerId = null;
        _activeFreezeHintCardId = null;
        ActivePlayerId = targetPlayerId;
        _currentTurnHintCount = 0;

        AddEvent(targetPlayerId, $"{target.Name} берёт карту действия и начинает свой ход.");

        if (target.HintCards.Count == 0)
        {
            AddEvent(targetPlayerId, "В начале хода у слуги нет карт намёков.");
            GiveGlareInternal(target);
        }
    }

    public void PlayFreeze(Guid playerId, int actionCardId, int hintCardId, string comment)
    {
        if (Status != GameStatus.InProgress || Phase != GamePhase.ServantTurn)
            throw new InvalidOperationException("Сейчас нельзя сказать «Замри!».");

        if (ActivePlayerId == null || ActivePlayerId == playerId)
            throw new InvalidOperationException("Нельзя вмешиваться в собственный ход.");

        if (_mustRespondToFreeze)
            throw new InvalidOperationException("Рассказчик ещё не ответил на предыдущее «Замри!».");

        var player = GetServant(playerId);
        var actionCard = GetCard(actionCardId);
        var hintCard = GetCard(hintCardId);

        if (actionCard.Type != CardType.Action || !actionCard.CanFreeze)
            throw new InvalidOperationException("Эта карта не даёт «Замри!».");

        if (!player.ActionCards.Contains(actionCardId))
            throw new InvalidOperationException("У игрока нет этой карты действия.");

        if (hintCard.Type != CardType.Hint || !player.HintCards.Contains(hintCardId))
            throw new InvalidOperationException("«Замри!» играется вместе с картой намёка из вашей руки.");

        if (string.IsNullOrWhiteSpace(comment))
            throw new InvalidOperationException("Вставьте реплику, связанную с рассказом.");

        DiscardActionCard(player, actionCardId);
        DiscardHintCard(player, hintCardId);

        _mustRespondToFreeze = true;
        _activeFreezePlayerId = playerId;
        _activeFreezeHintCardId = hintCardId;

        AddEvent(playerId, $"Замри! {comment.Trim()}", hintCardId);
    }

    public void RespondToFreeze(Guid playerId, string response)
    {
        ValidateActiveTurn(playerId);

        if (!_mustRespondToFreeze)
            throw new InvalidOperationException("Нет «Замри!», требующего ответа.");

        if (string.IsNullOrWhiteSpace(response))
            throw new InvalidOperationException("Ответ не может быть пустым.");

        _mustRespondToFreeze = false;
        AddEvent(playerId, $"Рассказчик учитывает новый намёк: {response.Trim()}", _activeFreezeHintCardId);
    }

    public void AcceptGlare(Guid playerId)
    {
        ValidateActiveTurn(playerId);

        var servant = GetServant(playerId);
        var hasRedirect = servant.ActionCards.Select(GetCard).Any(c => c.CanRedirect);

        if (hasRedirect && servant.HintCards.Count > 0)
            throw new InvalidOperationException("У вас есть «Перевод стрелок» и намёк: продолжайте оправдываться.");

        AddEvent(playerId, servant.HintCards.Count == 0
            ? "У слуги не осталось намёков. Он принимает испепеляющий взор."
            : "У слуги нет «Перевода стрелок». Он покорно принимает испепеляющий взор.");

        GiveGlareInternal(servant);
    }

    private void GiveGlareInternal(Player servant)
    {
        servant.GlareCount++;
        LastGlaredPlayerId = servant.Id;
        _mustRespondToFreeze = false;
        _activeFreezePlayerId = null;
        _activeFreezeHintCardId = null;
        _currentTurnHintCount = 0;
        ActivePlayerId = null;

        _discardedHintCards.AddRange(servant.HintCards);
        _discardedActionCards.AddRange(servant.ActionCards);
        servant.HintCards.Clear();
        servant.ActionCards.Clear();
        DealFullHand(servant);

        AddEvent(servant.Id, $"{servant.Name} получает испепеляющий взор №{Math.Min(servant.GlareCount, GameRules.GlaresToLose)}.");

        if (servant.GlareCount >= GameRules.GlaresToLose)
        {
            PendingPleaPlayerId = servant.Id;
            PleaText = "";
            Phase = GamePhase.WaitingForPlea;
            AddEvent(servant.Id, $"{servant.Name} должен молить о пощаде!");
            return;
        }

        Phase = GamePhase.WaitingForOverlord;
    }

    public void SubmitPlea(Guid playerId, string text)
    {
        if (Status != GameStatus.InProgress || Phase != GamePhase.WaitingForPlea || PendingPleaPlayerId != playerId)
            throw new InvalidOperationException("Сейчас вы не просите о пощаде.");

        if (string.IsNullOrWhiteSpace(text))
            throw new InvalidOperationException("Мольба не может быть пустой.");

        PleaText = text.Trim();
        AddEvent(playerId, $"Мольба о пощаде: {PleaText}");
    }

    public void ResolvePlea(Guid overlordId, Guid servantId, bool pleaAccepted)
    {
        ValidateOverlord(overlordId);

        if (Phase != GamePhase.WaitingForPlea || PendingPleaPlayerId != servantId)
            throw new InvalidOperationException("Этот игрок сейчас не просит о пощаде.");

        var servant = GetServant(servantId);

        if (!pleaAccepted)
        {
            AddEvent(overlordId, $"Властелин не внял мольбе {servant.Name}.");
            FinishGame(servant);
            return;
        }

        AddEvent(overlordId, $"Властелин счёл мольбу {servant.Name} достаточной. Слуга тянет карту действия.");

        var drawn = TryDrawActionCard();

        if (drawn is int cardId)
        {
            var card = GetCard(cardId);

            if (card.HasSkull)
            {
                _discardedActionCards.Add(cardId);
                AddEvent(servantId, "На карте череп Ригора Мортиса. Пощады не будет.", cardId);
                FinishGame(servant);
                return;
            }

            servant.ActionCards.Add(cardId);
            AddEvent(servantId, "На карте нет черепов. Слуга спасён!", cardId);
        }

        servant.GlareCount = GameRules.GlaresToLose - 1;
        PendingPleaPlayerId = null;
        PleaText = "";
        Phase = GamePhase.WaitingForOverlord;
    }

    private void FinishGame(Player loser)
    {
        loser.IsEliminated = true;
        LoserId = loser.Id;
        Status = GameStatus.Finished;
        Phase = GamePhase.Finished;
        ActivePlayerId = null;
        PendingPleaPlayerId = null;
        _mustRespondToFreeze = false;
        _currentTurnHintCount = 0;

        AddEvent(loser.Id, $"Игра окончена. {loser.Name} признан виновным в провале миссии.");
    }
}
