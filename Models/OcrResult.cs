namespace ScreenTranslatorLite.Models;

public sealed class OcrResult
{
    public string Text { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
}
