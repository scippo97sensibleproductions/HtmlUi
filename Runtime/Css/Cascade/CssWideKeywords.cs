#nullable enable
namespace HtmlUi.Css;

/// <summary>Recognises the values that every property accepts.</summary>
internal static class CssWideKeywords
{
    /// <summary>Recognises inherit/initial/unset (case-insensitive, trimmed); anything else is <see cref="CssWideKeyword.None"/>.</summary>
    public static CssWideKeyword Parse(string value)
        => HtmlUi.Css.Parse.IsKeyword(value, "inherit") ? CssWideKeyword.Inherit
            : HtmlUi.Css.Parse.IsKeyword(value, "initial") ? CssWideKeyword.Initial
            : HtmlUi.Css.Parse.IsKeyword(value, "unset") ? CssWideKeyword.Unset
            : CssWideKeyword.None;
}
