namespace YesDarkLordGame.Shared.Networking.Protocol;

public static class GameProtocol
{
    public const byte Version = 1;
    public const int HeaderSize = 20;
    public const int MaxPayloadLength = 4 * 1024 * 1024;
    public const int CompressionThreshold = 256;
    public static readonly byte[] Magic = { (byte)'Y', (byte)'D', (byte)'L', (byte)'P' };
    public static readonly TimeSpan IdleTimeout = TimeSpan.FromSeconds(60);
    public static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(15);
}

public enum FrameType : byte
{
    Command = 1,
    ServerMessage = 2,
    Ping = 3,
    Pong = 4,
    Close = 5
}

[Flags]
public enum FrameFlags : byte
{
    None = 0,
    Compressed = 1
}

public sealed class ProtocolFrame
{
    public FrameType Type { get; init; }
    public FrameFlags Flags { get; init; }
    public uint Sequence { get; init; }
    public byte[] Payload { get; init; } = Array.Empty<byte>();
}

public sealed class ProtocolException : Exception
{
    public ProtocolException(string message) : base(message) { }
}
