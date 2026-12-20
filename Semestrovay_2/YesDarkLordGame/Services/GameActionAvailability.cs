using YesDarkLordGame.Shared.Enums;
using YesDarkLordGame.Shared.Game;
using YesDarkLordGame.Shared.Networking;

namespace YesDarkLordGame.Services;

public class GameActionAvailability
{
    public bool CanPlayHint { get; set; }
    public bool CanRedirect { get; set; }
    public bool CanFreeze { get; set; }
    public bool CanAskServant { get; set; }
    public bool CanGiveGlare { get; set; }
    public bool CanAcceptGlare { get; set; }
    public bool CanRespondToFreeze { get; set; }
    public bool CanPlead { get; set; }
    public bool CanResolvePlea { get; set; }
    public bool CanStartNextGame { get; set; }

    public static GameActionAvailability Calculate(GameSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var result = new GameActionAvailability();
        var player = snapshot.Players.FirstOrDefault(x => x.Id == snapshot.YourPlayerId);

        if (player == null)
            return result;

        if (snapshot.Status == GameStatus.Finished)
        {
            result.CanStartNextGame = snapshot.LoserId == snapshot.YourPlayerId;
            return result;
        }

        if (snapshot.Status != GameStatus.InProgress)
            return result;

        var isOverlord = player.Role == PlayerRole.Overlord;
        var isServant = player.Role == PlayerRole.Servant && !player.IsEliminated;
        var isActive = snapshot.ActivePlayerId == snapshot.YourPlayerId;
        var isServantTurn = snapshot.Phase == GamePhase.ServantTurn;
        var hand = snapshot.YourHand;

        var hasHints = hand != null && hand.HintCards.Count > 0;
        var hasRedirect = hand != null && hand.ActionCards.Any(x => x.CanRedirect);
        var hasFreeze = hand != null && hand.ActionCards.Any(x => x.CanFreeze);
        var myTurn = isServant && isActive && isServantTurn;

        result.CanRespondToFreeze = myTurn && snapshot.MustRespondToFreeze;

        result.CanPlayHint = myTurn && hasHints && !snapshot.MustRespondToFreeze &&
            snapshot.CurrentTurnHintCount < GameRules.MaxHintsPerTurn - 1;

        result.CanRedirect = myTurn && hasRedirect && hasHints && !snapshot.MustRespondToFreeze &&
            snapshot.CurrentTurnHintCount < GameRules.MaxHintsPerTurn;

        result.CanFreeze = isServant && !isActive && isServantTurn &&
            snapshot.ActivePlayerId.HasValue && !snapshot.MustRespondToFreeze && hasFreeze && hasHints;

        result.CanAcceptGlare = myTurn && (!hasRedirect || !hasHints);

        result.CanAskServant = isOverlord && snapshot.Phase == GamePhase.WaitingForOverlord;
        result.CanGiveGlare = isOverlord && isServantTurn;

        result.CanPlead = isServant && snapshot.Phase == GamePhase.WaitingForPlea &&
            snapshot.PendingPleaPlayerId == snapshot.YourPlayerId;

        result.CanResolvePlea = isOverlord && snapshot.Phase == GamePhase.WaitingForPlea &&
            snapshot.PendingPleaPlayerId.HasValue;

        return result;
    }
}
