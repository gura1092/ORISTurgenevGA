using YesDarkLordGame.Shared.Enums;

namespace YesDarkLordGame.Shared.Networking;

public class GameCommand
{
    public Guid RequestId { get; set; } = Guid.NewGuid();
    public GameCommandType Type { get; set; }
    public string PlayerName { get; set; } = "";
    public Guid? TargetPlayerId { get; set; }
    public int? CardId { get; set; }
    public int? HintCardId { get; set; }
    public string Comment { get; set; } = "";
    public bool? AcceptPlea { get; set; }
}
