using YesDarkLordGame.Shared.Models;
using YesDarkLordGame.Shared.Networking;

namespace YesDarkLordGame.Shared.Game;

public class GameState
{
    public Guid SessionId { get; private set; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public List<ConnectedPlayerInfo> Players { get; } = new();
    public List<GameEvent> History { get; } = new();
    public GameSession? Session { get; private set; }

    public bool IsFull => Players.Count >= GameRules.MaxPlayers;
    public bool IsEmpty => Players.Count == 0;

    public void SetSession(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        Session = session;
    }

    public void ClearSession()
    {
        Session = null;
    }

    public void Reset()
    {
        Players.Clear();
        History.Clear();
        Session = null;
        SessionId = Guid.NewGuid();
        CreatedAtUtc = DateTime.UtcNow;
    }
}
