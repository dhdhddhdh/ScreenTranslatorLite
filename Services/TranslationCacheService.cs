using System.IO;
using System.Text.Json;
using ScreenTranslatorLite.Models;
using ScreenTranslatorLite.Utils;

namespace ScreenTranslatorLite.Services;

public sealed class TranslationCacheService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _cacheFile;
    private readonly string _historyFile;
    private Dictionary<string, string> _cache = new();

    public TranslationCacheService(string dataDirectory)
    {
        Directory.CreateDirectory(dataDirectory);
        _cacheFile = Path.Combine(dataDirectory, "cache.json");
        _historyFile = Path.Combine(dataDirectory, "history.jsonl");
        Load();
    }

    public string? TryGet(string sourceText, AppSettings settings)
    {
        var hash = BuildCacheKey(sourceText, settings);
        return _cache.TryGetValue(hash, out var translation) ? translation : null;
    }

    public void SaveTranslation(string sourceText, string translation, AppSettings settings)
    {
        if (settings.PrivacyMode)
        {
            return;
        }

        var hash = BuildCacheKey(sourceText, settings);
        _cache[hash] = translation;
        File.WriteAllText(_cacheFile, JsonSerializer.Serialize(_cache, JsonOptions));

        if (settings.SaveHistory)
        {
            var item = new TranslationResult
            {
                SourceText = sourceText,
                TranslatedText = translation,
                CreatedAt = DateTime.Now
            };
            File.AppendAllText(_historyFile, JsonSerializer.Serialize(item) + Environment.NewLine);
        }
    }

    private static string BuildCacheKey(string sourceText, AppSettings settings)
    {
        var languagePart = TextHashUtil.Normalize(settings.OcrLanguages);
        return TextHashUtil.Sha256($"{languagePart}\n---\n{sourceText}");
    }

    private void Load()
    {
        if (!File.Exists(_cacheFile))
        {
            return;
        }

        try
        {
            var json = File.ReadAllText(_cacheFile);
            _cache = JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new Dictionary<string, string>();
        }
        catch
        {
            _cache = new Dictionary<string, string>();
        }
    }
}
