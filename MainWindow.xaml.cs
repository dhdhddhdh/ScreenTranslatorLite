using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ScreenTranslatorLite.Models;
using ScreenTranslatorLite.Services;

namespace ScreenTranslatorLite;

public partial class MainWindow : Window
{
    private readonly SettingsService _settingsService = new();
    private readonly ScreenCaptureService _captureService = new();
    private readonly TesseractOcrService _ocrService = new();
    private readonly DeepSeekTranslateService _translateService = new();
    private readonly TranslationCacheService _cacheService;
    private readonly List<MonitorSession> _monitorSessions = new();
    private HotkeyService? _hotkeys;
    private FloatingResultWindow? _singleResultWindow;
    private CaptureRegion? _lastSingleRegion;
    private string _lastSingleSourceText = string.Empty;
    private CancellationTokenSource? _singleTranslationCts;
    private int _nextMonitorId = 1;

    public MainWindow()
    {
        InitializeComponent();
        _cacheService = new TranslationCacheService(_settingsService.DataDirectory);
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        LoadSettingsToUi();
        _hotkeys = new HotkeyService(this);
        _hotkeys.CaptureRequested += async (_, _) => await StartCaptureTranslateAsync();
        _hotkeys.MonitorRequested += async (_, _) => await StartMonitorSelectionAsync();
        _hotkeys.Register();
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        _hotkeys?.Dispose();
        _singleTranslationCts?.Cancel();
        foreach (var session in _monitorSessions.ToArray())
        {
            session.Dispose();
        }
    }

    private void LoadSettingsToUi()
    {
        var settings = _settingsService.Load();
        TesseractPathBox.Text = settings.TesseractPath;
        OcrLanguagesBox.Text = settings.OcrLanguages;
        MonitorIntervalBox.Text = settings.MonitorIntervalMs.ToString();
        StabilizeDelayBox.Text = settings.StabilizeDelayMs.ToString();
        ImageThresholdBox.Text = settings.ImageChangeThresholdPercent.ToString("0.##");
        TranslationFontSizeBox.Text = settings.TranslationFontSize.ToString("0.#");
        ResultOpacityBox.Text = (settings.ResultWindowOpacity * 100).ToString("0.#");
        SelectComboBoxItem(TranslationFontBox, settings.TranslationFontFamily);
        PrivacyModeBox.IsChecked = settings.PrivacyMode;
        SaveHistoryBox.IsChecked = settings.SaveHistory;
        ApiKeyBox.Password = _settingsService.SecureKeys.LoadApiKey() ?? string.Empty;
    }

    private void SaveSettings_Click(object sender, RoutedEventArgs e)
    {
        SaveSettingsFromUi();
        StatusTextBlock.Text = "设置已保存。";
    }

    private AppSettings SaveSettingsFromUi()
    {
        var settings = new AppSettings
        {
            TesseractPath = string.IsNullOrWhiteSpace(TesseractPathBox.Text) ? "tesseract.exe" : TesseractPathBox.Text.Trim(),
            OcrLanguages = string.IsNullOrWhiteSpace(OcrLanguagesBox.Text) ? "eng+jpn+kor+rus" : OcrLanguagesBox.Text.Trim(),
            MonitorIntervalMs = ParseInt(MonitorIntervalBox.Text, 400),
            StabilizeDelayMs = ParseInt(StabilizeDelayBox.Text, 200),
            ImageChangeThresholdPercent = ParseDouble(ImageThresholdBox.Text, 3.0),
            TranslationFontFamily = GetSelectedComboText(TranslationFontBox, "Microsoft YaHei UI"),
            TranslationFontSize = Math.Clamp(ParseDouble(TranslationFontSizeBox.Text, 16), 12, 24),
            ResultWindowOpacity = Math.Clamp(ParseDouble(ResultOpacityBox.Text, 92) / 100.0, 0.45, 1.0),
            PrivacyMode = PrivacyModeBox.IsChecked == true,
            SaveHistory = SaveHistoryBox.IsChecked == true
        };

        _settingsService.Save(settings);
        _settingsService.SecureKeys.SaveApiKey(ApiKeyBox.Password);
        foreach (var session in _monitorSessions)
        {
            session.ResultWindow.ApplyAppearance(settings.TranslationFontFamily, settings.TranslationFontSize, settings.ResultWindowOpacity);
        }

        _singleResultWindow?.ApplyAppearance(settings.TranslationFontFamily, settings.TranslationFontSize, settings.ResultWindowOpacity);
        return settings;
    }

    private async void TestCapture_Click(object sender, RoutedEventArgs e)
    {
        await StartMonitorSelectionAsync();
    }

    private async Task StartCaptureTranslateAsync()
    {
        var region = SelectRegion();
        if (region is null)
        {
            return;
        }

        _lastSingleRegion = region;
        await CaptureAndTranslateAsync(region);
    }

    private Task StartMonitorSelectionAsync()
    {
        var region = SelectRegion();
        if (region is null)
        {
            return Task.CompletedTask;
        }

        var settings = SaveSettingsFromUi();
        var session = CreateMonitorSession(region, settings, _nextMonitorId++);
        _monitorSessions.Add(session);
        session.Start();
        StatusTextBlock.Text = $"已新增监控区域，共 {_monitorSessions.Count} 个。";
        return Task.CompletedTask;
    }

    private MonitorSession CreateMonitorSession(CaptureRegion region, AppSettings settings, int monitorId)
    {
        var frame = new MonitorFrameWindow(region);
        var result = new FloatingResultWindow
        {
            Width = 430,
            Height = 190
        };
        PositionResultWindow(result, region, monitorId);
        result.SetTitle($"区域 {monitorId} 翻译");
        result.SetSource($"区域 {monitorId} 已开始监控。");
        result.SetTranslation("等待内容变化...");
        result.ApplyAppearance(settings.TranslationFontFamily, settings.TranslationFontSize, settings.ResultWindowOpacity);

        MonitorSession? session = null;
        var monitor = new MonitorService(
            _captureService,
            _ocrService,
            () => _settingsService.Current,
            (text, token) => TranslateForSessionAsync(session!, text, token));

        session = new MonitorSession(frame, result, monitor);
        frame.RegionChanged += (_, _) =>
        {
            PositionResultWindow(result, frame.CurrentRegion, monitorId);
            monitor.ResetTracking();
        };
        frame.Closed += (_, _) =>
        {
            session.Dispose();
            _monitorSessions.Remove(session);
            StatusTextBlock.Text = $"监控区域已关闭，剩余 {_monitorSessions.Count} 个。";
        };
        result.RetryRequested += async (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(session.LastSourceText))
            {
                await TranslateForSessionAsync(session, session.LastSourceText, CancellationToken.None);
            }
        };
        result.PinChanged += (_, pinned) =>
        {
            session.IsPinned = pinned;
            if (pinned)
            {
                session.TranslationCts?.Cancel();
                StatusTextBlock.Text = $"区域 {monitorId} 已固定，暂停自动翻译。";
            }
            else
            {
                monitor.ResetImageTracking();
                StatusTextBlock.Text = $"区域 {monitorId} 已取消固定，继续自动翻译。";
            }
        };
        result.DragStarted += (_, _) => monitor.PauseFor(TimeSpan.FromSeconds(1));
        result.DragCompleted += (_, _) =>
        {
            monitor.PauseFor(TimeSpan.FromSeconds(1));
            monitor.ResetImageTracking();
            if (WindowsOverlap(result, frame))
            {
                PositionResultWindow(result, frame.CurrentRegion, monitorId);
            }
        };
        return session;
    }

    private void PositionResultWindow(FloatingResultWindow window, CaptureRegion region, int monitorId)
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        var x = region.X / dpi.DpiScaleX;
        var y = region.Y / dpi.DpiScaleY;
        var width = region.Width / dpi.DpiScaleX;
        var height = region.Height / dpi.DpiScaleY;
        var work = SystemParameters.WorkArea;
        var gap = 8.0;
        var cascade = (monitorId - 1) % 5 * 24.0;

        var left = x;
        var top = y + height + gap + cascade;

        if (top + window.Height > work.Bottom)
        {
            top = y - window.Height - gap - cascade;
        }

        if (top < work.Top)
        {
            top = work.Bottom - window.Height - cascade;
        }

        if (left + window.Width > work.Right)
        {
            left = Math.Max(work.Left, x + width - window.Width);
        }

        window.Left = Math.Max(work.Left, Math.Min(left, work.Right - window.Width));
        window.Top = Math.Max(work.Top, Math.Min(top, work.Bottom - window.Height));
    }

    private static bool WindowsOverlap(Window a, Window b)
    {
        var aRect = new Rect(a.Left, a.Top, a.ActualWidth > 0 ? a.ActualWidth : a.Width, a.ActualHeight > 0 ? a.ActualHeight : a.Height);
        var bRect = new Rect(b.Left, b.Top, b.ActualWidth > 0 ? b.ActualWidth : b.Width, b.ActualHeight > 0 ? b.ActualHeight : b.Height);
        aRect.Intersect(bRect);
        return !aRect.IsEmpty && aRect.Width > 8 && aRect.Height > 8;
    }

    private CaptureRegion? SelectRegion()
    {
        var overlay = new SelectionOverlayWindow { Owner = this };
        return overlay.ShowDialog() == true ? overlay.SelectedRegion : null;
    }

    private async Task CaptureAndTranslateAsync(CaptureRegion region)
    {
        string? tempFile = null;
        try
        {
            var settings = SaveSettingsFromUi();
            StatusTextBlock.Text = "正在截图...";
            tempFile = await Task.Run(() => _captureService.CaptureToTempFile(region));
            StatusTextBlock.Text = "正在 OCR...";

            using var ocrCts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var ocr = await _ocrService.RecognizeAsync(tempFile, settings, ocrCts.Token);
            if (!ocr.Success)
            {
                ShowSingleResult("OCR 失败", ocr.ErrorMessage ?? "OCR 失败。");
                return;
            }

            if (ocr.Text == "未识别到文字")
            {
                ShowSingleResult(ocr.Text, string.Empty);
                return;
            }

            await TranslateSingleAsync(ocr.Text, CancellationToken.None);
        }
        catch (Exception ex)
        {
            ShowSingleResult("处理失败", ex.Message);
        }
        finally
        {
            if (tempFile is not null && File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    private async Task TranslateSingleAsync(string sourceText, CancellationToken cancellationToken)
    {
        _lastSingleSourceText = sourceText;
        _singleTranslationCts?.Cancel();
        _singleTranslationCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        await TranslateIntoWindowAsync(
            sourceText,
            _singleTranslationCts.Token,
            () => EnsureSingleResultWindow(),
            window => _singleResultWindow = window);
    }

    private async Task TranslateForSessionAsync(MonitorSession session, string sourceText, CancellationToken cancellationToken)
    {
        if (session.IsPinned)
        {
            return;
        }

        session.LastSourceText = sourceText;
        session.TranslationCts?.Cancel();
        session.TranslationCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        await TranslateIntoWindowAsync(sourceText, session.TranslationCts.Token, () => session.ResultWindow, _ => { });
    }

    private async Task TranslateIntoWindowAsync(
        string sourceText,
        CancellationToken cancellationToken,
        Func<FloatingResultWindow> windowProvider,
        Action<FloatingResultWindow> windowCreated)
    {
        var settings = _settingsService.Current;
        var cached = !settings.PrivacyMode ? _cacheService.TryGet(sourceText, settings) : null;
        if (cached is not null)
        {
            await Dispatcher.InvokeAsync(() =>
            {
                var window = windowProvider();
                windowCreated(window);
                ShowWindowResult(window, sourceText, cached);
            });
            return;
        }

        var apiKey = _settingsService.SecureKeys.LoadApiKey();
        var translation = string.Empty;
        await Dispatcher.InvokeAsync(() =>
        {
            var window = windowProvider();
            windowCreated(window);
            ShowWindowResult(window, sourceText, string.Empty);
            StatusTextBlock.Text = "正在流式翻译...";
        });

        try
        {
            await _translateService.TranslateStreamAsync(
                sourceText,
                apiKey ?? string.Empty,
                settings,
                delta =>
                {
                    translation += delta;
                    Dispatcher.Invoke(() => windowProvider().AppendTranslation(delta));
                },
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(translation))
            {
                _cacheService.SaveTranslation(sourceText, translation, settings);
            }

            await Dispatcher.InvokeAsync(() => StatusTextBlock.Text = "翻译完成。");
        }
        catch (OperationCanceledException)
        {
            await Dispatcher.InvokeAsync(() => StatusTextBlock.Text = "翻译已取消。");
        }
        catch (Exception ex)
        {
            await Dispatcher.InvokeAsync(() => ShowWindowResult(windowProvider(), sourceText, ex.Message));
        }
    }

    private FloatingResultWindow EnsureSingleResultWindow()
    {
        if (_singleResultWindow is { IsVisible: true })
        {
            return _singleResultWindow;
        }

        _singleResultWindow = new FloatingResultWindow();
        _singleResultWindow.SetTitle("单次翻译");
        var settings = _settingsService.Current;
        _singleResultWindow.ApplyAppearance(settings.TranslationFontFamily, settings.TranslationFontSize, settings.ResultWindowOpacity);
        _singleResultWindow.RetryRequested += async (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(_lastSingleSourceText))
            {
                await TranslateSingleAsync(_lastSingleSourceText, CancellationToken.None);
            }
            else if (_lastSingleRegion is not null)
            {
                await CaptureAndTranslateAsync(_lastSingleRegion);
            }
        };
        return _singleResultWindow;
    }

    private void ShowSingleResult(string source, string translation)
    {
        ShowWindowResult(EnsureSingleResultWindow(), source, translation);
    }

    private static void ShowWindowResult(FloatingResultWindow window, string source, string translation)
    {
        window.SetSource(source);
        window.SetTranslation(translation);
        window.Show();
        window.Activate();
    }

    private static void SelectComboBoxItem(System.Windows.Controls.ComboBox comboBox, string value)
    {
        foreach (var item in comboBox.Items.OfType<ComboBoxItem>())
        {
            if (item.Content?.ToString() == value)
            {
                comboBox.SelectedItem = item;
                return;
            }
        }
    }

    private static string GetSelectedComboText(System.Windows.Controls.ComboBox comboBox, string fallback)
    {
        return (comboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? fallback;
    }

    private static int ParseInt(string value, int fallback)
    {
        return int.TryParse(value, out var parsed) && parsed > 0 ? parsed : fallback;
    }

    private static double ParseDouble(string value, double fallback)
    {
        return double.TryParse(value, out var parsed) && parsed > 0 ? parsed : fallback;
    }

    private sealed class MonitorSession : IDisposable
    {
        public MonitorSession(MonitorFrameWindow frame, FloatingResultWindow resultWindow, MonitorService monitor)
        {
            Frame = frame;
            ResultWindow = resultWindow;
            Monitor = monitor;
        }

        public MonitorFrameWindow Frame { get; }
        public FloatingResultWindow ResultWindow { get; }
        public MonitorService Monitor { get; }
        public CancellationTokenSource? TranslationCts { get; set; }
        public string LastSourceText { get; set; } = string.Empty;
        public bool IsPinned { get; set; }
        private bool _disposed;

        public void Start()
        {
            Frame.Show();
            ResultWindow.Show();
            Monitor.Start(() => Frame.Dispatcher.Invoke(() => Frame.CurrentRegion), (source, translation) =>
            {
                ResultWindow.Dispatcher.Invoke(() => ShowWindowResult(ResultWindow, source, translation));
            });
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            TranslationCts?.Cancel();
            TranslationCts?.Dispose();
            Monitor.Dispose();
            if (Frame.IsVisible)
            {
                Frame.Close();
            }

            ResultWindow.Close();
        }
    }
}
