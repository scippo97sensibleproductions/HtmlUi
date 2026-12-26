#nullable enable
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Text;

namespace HtmlUi.Layout;

/// <summary>A shaped text run placed inside a box, positioned relative to that box with its baseline.</summary>
public sealed class TextFragment
{
    /// <summary>Shaped glyphs of the run.</summary>
    public required ShapedText Shaped { get; init; }

    /// <summary>Style the run was shaped with (font size, spacing, shadows).</summary>
    public required ComputedStyle Style { get; init; }

    /// <summary>Element owning the text, for hit testing and caret painting.</summary>
    public Element? Element { get; init; }

    /// <summary>Left edge relative to the owning box.</summary>
    public float X { get; internal set; }

    /// <summary>Baseline relative to the owning box.</summary>
    public float BaselineY { get; internal set; }

    /// <summary>Advance width of the run.</summary>
    public float Width { get; internal set; }

    /// <summary>Top of the run relative to the owning box.</summary>
    public float Top { get; internal set; }

    /// <summary>Height of the run (its line box contribution).</summary>
    public float Height { get; internal set; }
}
