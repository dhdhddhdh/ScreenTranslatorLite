using System.Text.Json;

namespace ScreenTranslatorLite.Utils;

public static class SseParser
{
    public static string? TryReadDelta(string line)
    {
        if (!line.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var payload = line["data:".Length..].Trim();
        if (payload == "[DONE]")
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(payload);
            var root = doc.RootElement;
            var choices = root.GetProperty("choices");
            if (choices.GetArrayLength() == 0)
            {
                return null;
            }

            var choice = choices[0];
            if (choice.TryGetProperty("delta", out var delta) &&
                delta.TryGetProperty("content", out var content))
            {
                return content.GetString();
            }

            return null;
        }
        catch
        {
            return null;
        }
    }
}
