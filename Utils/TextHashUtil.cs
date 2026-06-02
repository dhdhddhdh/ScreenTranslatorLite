using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace ScreenTranslatorLite.Utils;

public static class TextHashUtil
{
    private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.Compiled);

    public static string Normalize(string text)
    {
        var normalized = WhitespaceRegex.Replace(text.Trim(), " ");
        return normalized.ToLowerInvariant();
    }

    public static string Sha256(string text)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(Normalize(text)));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

}
