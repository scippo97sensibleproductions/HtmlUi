#nullable enable
namespace HtmlUi.Css;

/// <summary>Parses one image token (url or gradient) for backgrounds and masks.</summary>
internal static class CssImageParser
{
    /// <summary>Reports whether a token starts a url or gradient image.</summary>
    public static bool IsImageToken(string token)
    {
        string trimmed = token.Trim();
        return UrlFunction.IsAt(trimmed, 0) || trimmed.Contains("gradient(", System.StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Parses one image token; "none" yields a null image without failing.</summary>
    public static bool TryParse(string token, in ValueContext context, out CssImage? image)
    {
        image = null;
        string t = token.Trim();
        if (Parse.IsKeyword(t, "none")) return true;
        if (UrlFunction.IsAt(t, 0))
        {
            if (UrlFunction.ReadAt(t, 0) is not { Address.Length: > 0 } url || url.End != t.Length) return false;
            image = new UrlImage(url.Address);
            return true;
        }
        if (GradientParser.TryParse(t, context, out GradientImage? gradient))
        {
            image = gradient;
            return true;
        }
        return false;
    }
}
