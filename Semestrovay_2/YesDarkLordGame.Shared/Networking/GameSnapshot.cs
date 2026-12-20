using YesDarkLordGame.Shared.Enums;
using YesDarkLordGame.Shared.Models;

namespace YesDarkLordGame.Shared.Networking;

public class GameSnapshot
{
    public Guid SessionId { get; set; }
    public Guid YourPlayerId { get; set; }
    public GameStatus Status { get; set; }
    public GamePhase Phase { get; set; }
    public Guid? OverlordId { get; set; }
    public Guid? ActivePlayerId { get; set; }
    public Guid? PendingPleaPlayerId { get; set; }
    public Guid? EliminatedPlayerId { get; set; }
    public Guid? LoserId { get; set; }
    public string PleaText { get; set; } = "";
    public int IdleSeconds { get; set; }
    public string? ActiveFreezeHintImagePath { get; set; }
    public bool MustRespondToFreeze { get; set; }
    public int CurrentTurnHintCount { get; set; }
    public List<PlayerPublicInfo> Players { get; set; } = new();
    public List<GameEvent> History { get; set; } = new();
    public PlayerHandInfo? YourHand { get; set; }
    public Guid? ActiveFreezePlayerId { get; set; }
    public Guid? LastGlaredPlayerId { get; set; }
    public int? ActiveFreezeHintCardId { get; set; }
    public string? ActiveFreezeHintCardName { get; set; }
}
