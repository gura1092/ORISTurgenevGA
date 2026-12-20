using YesDarkLordGame.Shared.Models;

namespace YesDarkLordGame.Shared.Networking;

public class ServerMessage
{
    public string Type { get; set; } = "";
    public string Message { get; set; } = "";
    public List<ConnectedPlayerInfo> Players { get; set; } = new();
    public List<GameEvent> History { get; set; } = new();
}
