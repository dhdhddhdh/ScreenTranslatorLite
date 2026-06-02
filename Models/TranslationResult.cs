namespace ScreenTranslatorLite.Models;

public sealed class TranslationResult
{
    public string SourceText { get; set; } = string.Empty;
    public string TranslatedText { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
