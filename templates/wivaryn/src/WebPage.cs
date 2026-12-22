using System.Net;

internal static class WebPage
{
    /// <summary>Resolves relative URLs in <paramref name="html"/> against <paramref name="directory"/> by inserting a base element.</summary>
    internal static string WithBaseDirectory(string html, string directory)
    {
        if (html.Contains("<base", StringComparison.OrdinalIgnoreCase))
            return html;

        string path = Path.GetFullPath(directory);
        if (!Path.EndsInDirectorySeparator(path))
            path += Path.DirectorySeparatorChar;
        string tag = $"<base href=\"{WebUtility.HtmlEncode(new Uri(path).AbsoluteUri)}\">";

        int position = EndOfTag(html, "<head");
        if (position < 0)
            position = EndOfTag(html, "<!doctype");
        return position < 0 ? tag + html : html.Insert(position, tag);
    }

    private static int EndOfTag(string html, string start)
    {
        int index = html.IndexOf(start, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
            return -1;
        int close = html.IndexOf('>', index);
        return close < 0 ? -1 : close + 1;
    }
}
