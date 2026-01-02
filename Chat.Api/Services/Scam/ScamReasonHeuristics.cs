using System.Text.RegularExpressions;

public static class ScamReasonHeuristics
{
    private static readonly Regex UrlRegex = new Regex(@"https?://\S+", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex ShortUrlRegex = new Regex(@"\b(bit\.ly|tinyurl\.com|t\.co|goo\.gl)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex DigitRunRegex = new Regex(@"\d{6,}", RegexOptions.Compiled);

    public static string[] ExtractReasons(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<string>();
        }

        var reasons = new List<string>();

        if (UrlRegex.IsMatch(text))
        {
            reasons.Add("Contains URL");
        }

        if (ShortUrlRegex.IsMatch(text))
        {
            reasons.Add("Contains short URL");
        }

        if (DigitRunRegex.IsMatch(text))
        {
            reasons.Add("Contains long digit sequence");
        }

        if (text.Contains("otp", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("password", StringComparison.OrdinalIgnoreCase))
        {
            reasons.Add("Requests sensitive info");
        }

        if (text.Contains("urgent", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("click", StringComparison.OrdinalIgnoreCase))
        {
            reasons.Add("Uses urgency language");
        }

        return reasons.ToArray();
    }
}
