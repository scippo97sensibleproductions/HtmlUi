#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Layout;

/// <summary>The box of an element.</summary>
public static class ElementBox
{
    /// <summary>Where each element's box lives; the key belongs to this layer.</summary>
    private static readonly ElementData<LayoutBox> Boxes = new();

    /// <summary>The box from the last layout, or null when the element has not been laid out.</summary>
    public static LayoutBox? GetBox(this Element element) => Boxes[element];

    internal static void SetBox(this Element element, LayoutBox box) => Boxes[element] = box;
}
