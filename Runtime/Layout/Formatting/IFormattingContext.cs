#nullable enable
namespace HtmlUi.Layout;

/// <summary>
/// One way to arrange the content of a box: block, inline, flex, later grid. The box's own edges and size are the
/// business of IBoxLayout; a context places children (X, Y relative to the box's border box) in a given content size.
/// </summary>
internal interface IFormattingContext
{
    /// <summary>True when content must be laid out again once min/max height changed an automatic height.</summary>
    bool DependsOnFinalHeight { get; }

    /// <summary>Min-content and max-content width of the content, without the box's own padding and border.</summary>
    SizeRange MeasureContent(LayoutBox box, IBoxLayout boxes);

    /// <summary>Places the children; Border and Padding of the box are resolved already.</summary>
    ContentResult LayoutContent(LayoutBox box, in ContentSpace space, IBoxLayout boxes);
}
