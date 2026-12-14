using System.Net;
using System.Text.RegularExpressions;

public static class ChatText
{
    private static readonly Regex Breaks = new("<br\\s*/?>|</p>|</div>|</li>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex Tags = new("<[^>]*>", RegexOptions.Compiled);
    private static readonly Regex Spaces = new("\\s+", RegexOptions.Compiled);

    public static string Plain(string? html)
    {
        if (string.IsNullOrEmpty(html)) return "";
        var t = Tags.Replace(Breaks.Replace(html, " "), "");
        t = WebUtility.HtmlDecode(t).Replace('\u00a0', ' ');
        return Spaces.Replace(t, " ").Trim();
    }

    public static bool IsBlank(string? html) => Plain(html).Length == 0;
}
