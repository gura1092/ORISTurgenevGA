using YesDarkLordGame.Shared.Enums;

namespace YesDarkLordGame.Shared.Networking;

public class PlayerPublicInfo
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Color { get; set; } = "";
    public PlayerRole Role { get; set; }
    public int GlareCount { get; set; }
    public int HintCardCount { get; set; }
    public int ActionCardCount { get; set; }
    public bool IsEliminated { get; set; }
    public string GlareImagePath { get; set; } = "";
}
