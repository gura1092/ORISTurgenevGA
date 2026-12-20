using YesDarkLordGame.Shared.Enums;

namespace YesDarkLordGame.Shared.Models;

public class Player
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Color { get; set; } = "";
    public PlayerRole Role { get; set; }
    public List<int> HintCards { get; set; } = new();
    public List<int> ActionCards { get; set; } = new();
    public int GlareCount { get; set; }
    public bool IsEliminated { get; set; }
}
