namespace Semestrovay.Models;

// Четыре основные сущности вики.
public sealed class GameCard
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public string Description { get; set; } = "";
    public string ImagePath { get; set; } = "";
}

public sealed class GameRule
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Category { get; set; } = "";
    public string Text { get; set; } = "";
}

public sealed class User
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "User";
    public DateTime CreatedAt { get; set; }
}

public sealed class Favorite
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int GameCardId { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Note { get; set; } = "";
    public bool IsPinned { get; set; }
}
