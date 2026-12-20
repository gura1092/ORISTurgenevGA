using YesDarkLordGame.Shared.Game;
using YesDarkLordGame.Shared.Models;

namespace YesDarkLordGame.Shared.Networking;

public static class GameSnapshotFactory
{
    public static GameSnapshot Create(GameSession session, Guid sessionId, Guid recipientPlayerId)
    {
        var recipient = session.Players.FirstOrDefault(x => x.Id == recipientPlayerId);

        if (recipient == null)
            throw new InvalidOperationException("Игрок не найден в игровой сессии.");

        var cards = session.Cards.ToDictionary(x => x.Id);

        var snapshot = new GameSnapshot
        {
            SessionId = sessionId,
            YourPlayerId = recipientPlayerId,
            Status = session.Status,
            Phase = session.Phase,
            OverlordId = session.OverlordId,
            ActivePlayerId = session.ActivePlayerId,
            PendingPleaPlayerId = session.PendingPleaPlayerId,
            EliminatedPlayerId = session.EliminatedPlayerId,
            LoserId = session.LoserId,
            PleaText = session.PleaText,
            IdleSeconds = (int)Math.Max(0, (DateTime.UtcNow - session.LastActionAtUtc).TotalSeconds),
            ActiveFreezeHintImagePath = session.ActiveFreezeHintImagePath,
            MustRespondToFreeze = session.MustRespondToFreeze,
            CurrentTurnHintCount = session.CurrentTurnHintCount,
            ActiveFreezePlayerId = session.ActiveFreezePlayerId,
            ActiveFreezeHintCardId = session.ActiveFreezeHintCardId,
            ActiveFreezeHintCardName = session.ActiveFreezeHintCardName,
            LastGlaredPlayerId = session.LastGlaredPlayerId,
            Players = session.Players.Select(x => new PlayerPublicInfo
            {
                Id = x.Id,
                Name = x.Name,
                Color = x.Color,
                Role = x.Role,
                GlareCount = x.GlareCount,
                HintCardCount = x.HintCards.Count,
                ActionCardCount = x.ActionCards.Count,
                IsEliminated = x.IsEliminated,
                GlareImagePath = x.GlareCount switch
                {
                    1 => "card_085.jpg",
                    2 => "card_087.jpg",
                    >= 3 => "card_086.jpg",
                    _ => ""
                },
            }).ToList(),
            History = session.History.Select(x => new GameEvent
            {
                Time = x.Time,
                PlayerId = x.PlayerId,
                PlayerName = x.PlayerName,
                PlayerColor = x.PlayerColor,
                Description = x.Description,
                CardId = x.CardId,
                CardImagePath = x.CardImagePath
            }).ToList()
        };

        snapshot.YourHand = new PlayerHandInfo
        {
            PlayerId = recipient.Id,
            HintCards = recipient.HintCards
                .Where(cards.ContainsKey)
                .Select(id => ConvertCard(cards[id]))
                .ToList(),
            ActionCards = recipient.ActionCards
                .Where(cards.ContainsKey)
                .Select(id => ConvertCard(cards[id]))
                .ToList()
        };

        return snapshot;
    }

    private static CardInfo ConvertCard(GameCard card)
    {
        return new CardInfo
        {
            Id = card.Id,
            Name = card.Name,
            Type = card.Type,
            Description = card.Description,
            ImagePath = card.ImagePath,
            CanRedirect = card.CanRedirect,
            CanFreeze = card.CanFreeze,
            HasSkull = card.HasSkull
        };
    }
}
