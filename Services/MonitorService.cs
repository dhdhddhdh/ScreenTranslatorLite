using System.Drawing;
using System.IO;
using ScreenTranslatorLite.Models;
using ScreenTranslatorLite.Utils;

namespace ScreenTranslatorLite.Services;

public sealed class MonitorService : IDisposable
{
    private readonly ScreenCaptureService _captureService;
    private readonly TesseractOcrService _ocrService;
    private readonly Func<AppSettings> _settingsProvider;
    private readonly Func<string, CancellationToken, Task> _translateCallback;
    private CancellationTokenSource? _loopCts;
    private Bitmap? _previousBitmap;
    private string? _lastTextHash;
    private bool _ocrRunning;
    private DateTime _pauseUntil = DateTime.MinValue;

    public MonitorService(
        ScreenCaptureService captureService,
        TesseractOcrService ocrService,
        Func<AppSettings> settingsProvider,
        Func<string, CancellationToken, Task> translateCallback)
    {
        _captureService = captureService;
        _ocrService = ocrService;
        _settingsProvider = settingsProvider;
        _translateCallback = translateCallback;
    }

    public void Start(Func<CaptureRegion> regionProvider, Action<string, string> showStatus)
    {
        Stop();
        _loopCts = new CancellationTokenSource();
        _lastTextHash = null;
        _ = Task.Run(() => LoopAsync(regionProvider, showStatus, _loopCts.Token));
    }

    public void Stop()
    {
        _loopCts?.Cancel();
        ResetTracking();
    }

    public void ResetTracking()
    {
        _previousBitmap?.Dispose();
        _previousBitmap = null;
        _lastTextHash = null;
    }

    public void ResetImageTracking()
    {
        _previousBitmap?.Dispose();
        _previousBitmap = null;
    }

    public void PauseFor(TimeSpan duration)
    {
        _pauseUntil = DateTime.Now.Add(duration);
    }

    private async Task LoopAsync(Func<CaptureRegion> regionProvider, Action<string, string> showStatus, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var settings = _settingsProvider();
            try
            {
                if (DateTime.Now < _pauseUntil)
                {
                    await Task.Delay(settings.MonitorIntervalMs, cancellationToken);
                    continue;
                }

                var region = regionProvider();
                if (!region.IsValid)
                {
                    await Task.Delay(settings.MonitorIntervalMs, cancellationToken);
                    continue;
                }

                using var current = _captureService.CaptureToBitmap(region);
                var diff = ImageDiffUtil.DifferencePercent(_previousBitmap, current);
                _previousBitmap?.Dispose();
                _previousBitmap = (Bitmap)current.Clone();

                if (diff >= settings.ImageChangeThresholdPercent && !_ocrRunning)
                {
                    await Task.Delay(settings.StabilizeDelayMs, cancellationToken);
                    _ = RunOcrAndTranslateAsync(region, showStatus, cancellationToken);
                }

                await Task.Delay(settings.MonitorIntervalMs, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                showStatus("实时监控错误", ex.Message);
                await Task.Delay(settings.MonitorIntervalMs, cancellationToken);
            }
        }
    }

    private async Task RunOcrAndTranslateAsync(CaptureRegion region, Action<string, string> showStatus, CancellationToken cancellationToken)
    {
        if (_ocrRunning)
        {
            return;
        }

        _ocrRunning = true;
        string? tempFile = null;
        try
        {
            var settings = _settingsProvider();
            tempFile = _captureService.CaptureToTempFile(region);
            using var ocrTimeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            using var linkedOcrCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, ocrTimeoutCts.Token);
            var ocr = await _ocrService.RecognizeAsync(tempFile, settings, linkedOcrCts.Token);
            if (!ocr.Success)
            {
                showStatus("OCR 失败", ocr.ErrorMessage ?? "OCR 失败。");
                return;
            }

            if (ocr.Text == "未识别到文字")
            {
                showStatus(ocr.Text, string.Empty);
                return;
            }

            var hash = TextHashUtil.Sha256(ocr.Text);
            if (hash == _lastTextHash)
            {
                return;
            }

            _lastTextHash = hash;
            _ = Task.Run(async () =>
            {
                try
                {
                    await _translateCallback(ocr.Text, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                }
                catch (Exception ex)
                {
                    showStatus(ocr.Text, ex.Message);
                }
            }, cancellationToken);
        }
        finally
        {
            _ocrRunning = false;
            if (tempFile is not null && File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    public void Dispose()
    {
        Stop();
        _loopCts?.Dispose();
    }
}
