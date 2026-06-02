using System.IO;
using System.Text.Json;
using ScreenTranslatorLite.Models;

namespace ScreenTranslatorLite.Services;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _settingsFile;

    public string DataDirectory { get; }
    public AppSettings Current { get; private set; } = new();
    public SecureKeyService SecureKeys { get; }

    public SettingsService()
    {
        DataDirectory = Path.Combine(AppContext.BaseDirectory, "data");
        Directory.CreateDirectory(DataDirectory);
        _settingsFile = Path.Combine(DataDirectory, "settings.json");
        SecureKeys = new SecureKeyService(DataDirectory);
    }

    public AppSettings Load()
    {
        if (!File.Exists(_settingsFile))
        {
            Current = new AppSettings();
            Save(Current);
            return Current;
        }

        try
        {
            var json = File.ReadAllText(_settingsFile);
            Current = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
        }
        catch
        {
            Current = new AppSettings();
        }

        return Current;
    }

    public void Save(AppSettings settings)
    {
        Current = settings;
        Directory.CreateDirectory(DataDirectory);
        File.WriteAllText(_settingsFile, JsonSerializer.Serialize(settings, JsonOptions));
    }
}
