namespace ScreenTranslatorLite.Models;

public sealed class AppSettings
{
    public string TesseractPath { get; set; } = "tesseract.exe";
    public string OcrLanguages { get; set; } = "eng+jpn+kor+rus";
    public int MonitorIntervalMs { get; set; } = 400;
    public int StabilizeDelayMs { get; set; } = 200;
    public double ImageChangeThresholdPercent { get; set; } = 3.0;
    public bool PrivacyMode { get; set; }
    public bool SaveHistory { get; set; } = true;
    public int TranslationTimeoutSeconds { get; set; } = 60;
    public string TranslationFontFamily { get; set; } = "Microsoft YaHei UI";
    public double TranslationFontSize { get; set; } = 16;
    public double ResultWindowOpacity { get; set; } = 0.92;
}
