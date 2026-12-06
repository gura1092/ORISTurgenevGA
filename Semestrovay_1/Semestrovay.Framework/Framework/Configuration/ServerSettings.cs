namespace Semestrovay.Framework.Configuration;
public sealed class ServerSettings
{
    public ServerConfig Server { get; set; } = new();
    public bool UseDatabase { get; set; } = false;
    public string ConnectionString { get; set; } = string.Empty;
}
public sealed class ServerConfig { public string Host { get; set; } = "127.0.0.1"; public int Port { get; set; } = 4242; }
