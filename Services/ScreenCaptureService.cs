using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using ScreenTranslatorLite.Models;

namespace ScreenTranslatorLite.Services;

public sealed class ScreenCaptureService
{
    public string CaptureToTempFile(CaptureRegion region)
    {
        if (!region.IsValid)
        {
            throw new InvalidOperationException("截图区域无效。");
        }

        var path = Path.Combine(Path.GetTempPath(), $"stl_{Guid.NewGuid():N}.png");
        using var bitmap = CaptureToBitmap(region);
        bitmap.Save(path, ImageFormat.Png);
        return path;
    }

    public Bitmap CaptureToBitmap(CaptureRegion region)
    {
        if (!region.IsValid)
        {
            throw new InvalidOperationException("截图区域无效。");
        }

        var bitmap = new Bitmap(region.Width, region.Height, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.CopyFromScreen(region.X, region.Y, 0, 0, new Size(region.Width, region.Height), CopyPixelOperation.SourceCopy);
        return bitmap;
    }
}
