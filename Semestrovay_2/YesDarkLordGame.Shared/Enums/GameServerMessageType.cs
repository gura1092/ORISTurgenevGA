namespace YesDarkLordGame.Shared.Enums;

public enum GameServerMessageType
{
    Connected,
    PlayerJoined,
    PlayerLeft,
    PlayerListUpdated,
    GameStarted,
    GameStateUpdated,
    CommandAccepted,
    Error,
    GameFinished,
    GameAborted
}
