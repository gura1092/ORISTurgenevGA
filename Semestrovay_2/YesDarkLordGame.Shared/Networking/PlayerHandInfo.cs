namespace YesDarkLordGame.Shared.Networking;

public class PlayerHandInfo
{
    public Guid PlayerId { get; set; }
    public List<CardInfo> HintCards { get; set; } = new();
    public List<CardInfo> ActionCards { get; set; } = new();
}
