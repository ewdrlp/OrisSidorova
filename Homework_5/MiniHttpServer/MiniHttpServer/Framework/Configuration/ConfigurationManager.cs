using System.Text.Json;

namespace MiniHttpServer.Framework.Configuration;

public sealed class ConfigurationManager
{
    private static readonly Lazy<ConfigurationManager> _instance =
        new(() => new ConfigurationManager());

    public static ConfigurationManager Instance => _instance.Value;

    public ServerSettings Settings { get; private set; } = new();

    private ConfigurationManager()
    {
        Load();
    }

    private void Load(string path = "settings.json")
    {
        if (!File.Exists(path))
            throw new FileNotFoundException($"Файл конфигурации не найден: {path}");

        string json = File.ReadAllText(path);

        var settings = JsonSerializer.Deserialize<ServerSettings>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (settings is null)
            throw new InvalidOperationException("Не удалось десериализовать settings.json");

        if (settings.Port <= 0 || settings.Port > 65535)
            throw new InvalidOperationException($"Некорректный порт в settings.json: {settings.Port}");

        if (string.IsNullOrWhiteSpace(settings.StaticDirectoryPath))
            throw new InvalidOperationException("StaticDirectoryPath не задан в settings.json");

        Settings = settings;
        Console.WriteLine($"[Config] Loaded: {settings.Host}:{settings.Port}, static='{settings.StaticDirectoryPath}'");
    }
}
