#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Css;

/// <summary>
/// Lets a copy of an element look like the original although it stands elsewhere in the page: selectors and inherited
/// values see the copy at the place of the original.
/// </summary>
public static class StylePlace
{
    /// <summary>The tag of the element that holds such a copy, as the last child of the html element. It is no part of the page.</summary>
    public const string CopyHolder = "drag-image";

    private static readonly ElementData<Element> Originals = new();

    /// <summary>Styles a copy as if it stood where the original stands. The original must come first in the page.</summary>
    public static void Share(Element copy, Element original) => Originals.Set(copy, original);

    /// <summary>The element whose parent and siblings count for the styles: the element itself unless it is such a copy.</summary>
    internal static Element Of(Element element)
        => Originals.Get(element) is { IsAttachedToDocument: true, ParentElement: not null } original ? original : element;
}
