using System.Text.Json;

namespace Semestrovay.Framework.Configuration;

public sealed class ConfigurationManager
{
    private static readonly Lazy<ConfigurationManager> _instance = new(() => new ConfigurationManager());
    public static ConfigurationManager Instance => _instance.Value;
    public ServerSettings Settings { get; }

    public ConfigurationManager()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "settings.json");
        if (!File.Exists(path)) throw new FileNotFoundException("Не найден settings.json", path);
        Settings = JsonSerializer.Deserialize<ServerSettings>(File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidDataException("Не удалось прочитать settings.json.");
        string? host = Environment.GetEnvironmentVariable("SERVER_HOST");
        string? port = Environment.GetEnvironmentVariable("SERVER_PORT");
        string? connectionString = Environment.GetEnvironmentVariable("CONNECTION_STRING");
        string? useDatabase = Environment.GetEnvironmentVariable("USE_DATABASE");

        if (!string.IsNullOrWhiteSpace(host)) Settings.Server.Host = host;
        if (!string.IsNullOrWhiteSpace(port))
        {
            if (!int.TryParse(port, out int parsedPort)) throw new InvalidDataException("SERVER_PORT должен быть числом.");
            Settings.Server.Port = parsedPort;
        }
        if (!string.IsNullOrWhiteSpace(connectionString)) Settings.ConnectionString = connectionString;
        if (!string.IsNullOrWhiteSpace(useDatabase))
        {
            if (!bool.TryParse(useDatabase, out bool parsedUseDatabase)) throw new InvalidDataException("USE_DATABASE должен быть true или false.");
            Settings.UseDatabase = parsedUseDatabase;
        }

        if (string.IsNullOrWhiteSpace(Settings.Server.Host)) throw new InvalidDataException("Server.Host не указан.");
        if (Settings.Server.Port is < 1 or > 65535) throw new InvalidDataException("Server.Port должен быть 1–65535.");
    }
}
