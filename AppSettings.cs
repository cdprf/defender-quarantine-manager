using System.IO;
using System.Text.Json;

namespace DefenderQuarantineManager;

public class AppSettingsData
{
    public string? Language { get; set; }
    public bool MinimizeToTray { get; set; } = true;
    public string VirusTotalApiKey { get; set; } = string.Empty;
}

public static class AppSettings
{
    private static readonly string SettingsDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DefenderQuarantineManager");
    private static readonly string SettingsPath = Path.Combine(SettingsDir, "settings.json");

    public static AppSettingsData Current { get; private set; } = new();

    public static void Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                var data = JsonSerializer.Deserialize<AppSettingsData>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                if (data != null)
                {
                    Current = data;
                    return;
                }
            }
        }
        catch { }

        Current = new AppSettingsData();
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(SettingsDir);
            var json = JsonSerializer.Serialize(Current, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SettingsPath, json);
        }
        catch { }
    }
}
