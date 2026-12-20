using YesDarkLordGame.Shared.Enums;

namespace YesDarkLordGame.Shared.Networking;

public class CardInfo
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public CardType Type { get; set; }
    public string Description { get; set; } = "";
    public string ImagePath { get; set; } = "";
    public bool CanRedirect { get; set; }
    public bool CanFreeze { get; set; }
    public bool HasSkull { get; set; }
}
