namespace YesDarkLordGame.Shared.Models;

public class GameEvent
{
    public DateTime Time { get; set; } = DateTime.UtcNow;
    public Guid PlayerId { get; set; }
    public string PlayerName { get; set; } = "";
    public string PlayerColor { get; set; } = "";
    public string Description { get; set; } = "";
    public int? CardId { get; set; }
    public string CardImagePath { get; set; } = "";
}
