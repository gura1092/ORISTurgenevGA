using YesDarkLordGame.Shared.Enums;

namespace YesDarkLordGame.Shared.Networking;

public class GameServerMessage
{
    public Guid MessageId { get; set; } = Guid.NewGuid();
    public GameServerMessageType Type { get; set; }
    public Guid? RequestId { get; set; }
    public Guid? PlayerId { get; set; }
    public string Message { get; set; } = "";
    public List<ConnectedPlayerInfo> Players { get; set; } = new();
    public GameSnapshot? Snapshot { get; set; }
}
