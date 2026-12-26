#nullable enable
namespace HtmlUi.Layout;

/// <summary>What formatting contexts may ask about child boxes; the only way from a parent to its children's layout.</summary>
internal interface IBoxLayout
{
    /// <summary>Fonts, images and viewport.</summary>
    LayoutContext Context { get; }

    /// <summary>Resolves Border, Padding and Margin (auto margins are 0) against the containing width.</summary>
    void ResolveEdges(LayoutBox box, float containingWidth);

    /// <summary>Min-content and max-content border-box width, with the box's own width, min-width and max-width applied.</summary>
    SizeRange Measure(LayoutBox box);

    /// <summary>
    /// The same for the content alone: border-box width without regard to the box's own width, min-width and max-width.
    /// </summary>
    SizeRange MeasureContent(LayoutBox box);

    /// <summary>
    /// What Layout would return, without a promise about where the content ends up. Answers for inputs seen before are
    /// remembered, so a parent that needs sizes before the final layout must use this: nested containers stay linear.
    /// </summary>
    BoxResult Probe(LayoutBox box, in LayoutInput input);

    /// <summary>
    /// Sets edges, Width and Height and lays out the content. The caller sets X and Y. Repeating the same input is free.
    /// </summary>
    BoxResult Layout(LayoutBox box, in LayoutInput input);
}
