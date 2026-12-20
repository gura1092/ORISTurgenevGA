using YesDarkLordGame.Shared.Enums;
using YesDarkLordGame.Shared.Models;
using YesDarkLordGame.Shared.Networking;

namespace YesDarkLordGame.ViewModels;

public static class ColorHelper
{
    public static Color Parse(string? hex, string fallback = "#777777")
    {
        try { return Color.FromArgb(string.IsNullOrWhiteSpace(hex) ? fallback : hex); }
        catch { return Color.FromArgb(fallback); }
    }
}

public class LobbyPlayerView
{
    public string Name { get; init; } = "";
    public string Badge { get; init; } = "";
    public Color Accent { get; init; } = Colors.Gray;

    public static LobbyPlayerView From(ConnectedPlayerInfo p, bool isHost, bool isMe) => new()
    {
        Name = p.Name + (isMe ? " (вы)" : ""),
        Badge = isHost ? "создатель комнаты" : "",
        Accent = ColorHelper.Parse(p.Color)
    };
}

public class OverlordChoice
{
    public Guid? Id { get; init; }
    public string Title { get; init; } = "";
}

public class PlayerView
{
    public string Name { get; init; } = "";
    public string RoleText { get; init; } = "";
    public string CardsText { get; init; } = "";
    public string StatusText { get; init; } = "";
    public string GlareText { get; init; } = "";
    public string GlareImage { get; init; } = "";
    public bool HasGlareImage => !string.IsNullOrEmpty(GlareImage);
    public Color Accent { get; init; } = Colors.Gray;
    public Color Background { get; init; } = Color.FromArgb("#241D2B");

    public static PlayerView From(PlayerPublicInfo p, GameSnapshot s)
    {
        var isOverlord = p.Role == PlayerRole.Overlord;
        var status = "";

        if (s.LoserId == p.Id) status = "ВИНОВЕН";
        else if (s.PendingPleaPlayerId == p.Id) status = "молит о пощаде";
        else if (s.ActivePlayerId == p.Id) status = "оправдывается";
        else if (s.LastGlaredPlayerId == p.Id && s.Phase == GamePhase.WaitingForOverlord) status = "под взором";

        return new PlayerView
        {
            Name = p.Name + (p.Id == s.YourPlayerId ? " (вы)" : ""),
            RoleText = isOverlord ? "Тёмный Властелин" : "Слуга",
            CardsText = isOverlord ? "" : $"намёки: {p.HintCardCount} · действия: {p.ActionCardCount}",
            StatusText = status,
            GlareText = isOverlord ? "" : $"взоры: {Math.Min(p.GlareCount, 3)}/3",
            GlareImage = isOverlord ? "" : p.GlareImagePath,
            Accent = ColorHelper.Parse(p.Color),
            Background = s.ActivePlayerId == p.Id ? Color.FromArgb("#4A2A2A") : Color.FromArgb("#241D2B")
        };
    }
}

public class HistoryView
{
    public string PlayerName { get; init; } = "";
    public string Description { get; init; } = "";
    public string ImagePath { get; init; } = "";
    public bool HasImage => !string.IsNullOrEmpty(ImagePath);
    public Color Accent { get; init; } = Colors.Gray;

    public static HistoryView From(GameEvent e) => new()
    {
        PlayerName = e.PlayerName,
        Description = e.Description,
        ImagePath = e.CardImagePath,
        Accent = ColorHelper.Parse(e.PlayerColor)
    };
}
