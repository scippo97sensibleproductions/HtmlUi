using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Tests.Engine;

/// <summary>Gives elements a style without running the cascade.</summary>
internal static class TestStyles
{
    /// <summary>Installs a computed style and rendered flag on an element.</summary>
    public static void Set(Element element, ComputedStyle style, bool isRendered)
        => (ElementStyles.Of(element).Main, ElementStyles.Of(element).IsRendered) = (style, isRendered);
}
