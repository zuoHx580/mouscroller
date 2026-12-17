using System.Text.Encodings.Web;
using System.Text.Json;

namespace ScrollSwitch;

static class AppConfigStore
{
    static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ScrollSwitch",
        "config.json");

    public static (AppConfig Config, bool Existed) Load()
    {
        try
        {
            if (!File.Exists(FilePath))
                return (new AppConfig(), false);

            var config = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(FilePath), JsonOptions) ?? new AppConfig();
            config.Cycle ??= [];
            foreach (var entry in config.Cycle)
            {
                if (string.IsNullOrWhiteSpace(entry.Id))
                    entry.Id = Guid.NewGuid().ToString("N");
            }

            return (config, true);
        }
        catch
        {
            return (new AppConfig(), true);
        }
    }

    public static void Save(AppConfig config)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(config, JsonOptions));
    }
}
