using System.Diagnostics;
using System.Text;
using ScreenTranslatorLite.Models;

namespace ScreenTranslatorLite.Services;

public sealed class TesseractOcrService
{
    public async Task<OcrResult> RecognizeAsync(string imagePath, AppSettings settings, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.TesseractPath))
        {
            return new OcrResult { Success = false, ErrorMessage = "请先配置 tesseract.exe 路径。" };
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = settings.TesseractPath,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        startInfo.ArgumentList.Add(imagePath);
        startInfo.ArgumentList.Add("stdout");
        startInfo.ArgumentList.Add("-l");
        startInfo.ArgumentList.Add(settings.OcrLanguages);
        startInfo.ArgumentList.Add("--psm");
        startInfo.ArgumentList.Add("6");

        try
        {
            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return new OcrResult { Success = false, ErrorMessage = "无法启动 Tesseract。" };
            }

            using var registration = cancellationToken.Register(() =>
            {
                try
                {
                    if (!process.HasExited)
                    {
                        process.Kill(true);
                    }
                }
                catch
                {
                }
            });

            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync(cancellationToken);

            var output = (await outputTask).Trim();
            var error = (await errorTask).Trim();

            if (process.ExitCode != 0)
            {
                return new OcrResult { Success = false, ErrorMessage = string.IsNullOrWhiteSpace(error) ? "OCR 失败。" : error };
            }

            return new OcrResult
            {
                Success = true,
                Text = string.IsNullOrWhiteSpace(output) ? "未识别到文字" : output
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new OcrResult { Success = false, ErrorMessage = $"OCR 错误：{ex.Message}" };
        }
    }
}
