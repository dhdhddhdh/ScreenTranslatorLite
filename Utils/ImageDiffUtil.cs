using System.Drawing;

namespace ScreenTranslatorLite.Utils;

public static class ImageDiffUtil
{
    public static double DifferencePercent(Bitmap? previous, Bitmap current)
    {
        if (previous is null || previous.Width != current.Width || previous.Height != current.Height)
        {
            return 100.0;
        }

        var sampleStep = Math.Max(1, Math.Min(current.Width, current.Height) / 80);
        long changed = 0;
        long total = 0;

        for (var y = 0; y < current.Height; y += sampleStep)
        {
            for (var x = 0; x < current.Width; x += sampleStep)
            {
                var a = previous.GetPixel(x, y);
                var b = current.GetPixel(x, y);
                var delta = Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);
                if (delta > 30)
                {
                    changed++;
                }

                total++;
            }
        }

        return total == 0 ? 0 : changed * 100.0 / total;
    }
}
