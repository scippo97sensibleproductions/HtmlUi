#nullable enable
using HtmlUi.Dom;

namespace HtmlUi.Layout;

/// <summary>The box of an element.</summary>
public static class ElementBox
{
    /// <summary>Where each element's box lives; the key belongs to this layer.</summary>
    private static readonly ElementData<LayoutBox> Boxes = new();

    /// <summary>The box from the last layout, or null when the element has not been laid out.</summary>
    public static LayoutBox? GetBox(this Element element) => Boxes.Get(element);

    /// <summary>Where the open list of a select lives.</summary>
    private static readonly ElementData<LayoutBox> Pickers = new();

    /// <summary>The list of a select from the last layout that showed it, or null.</summary>
    public static LayoutBox? GetPickerBox(this Element element) => Pickers.Get(element);

    internal static void SetPickerBox(this Element element, LayoutBox box) => Pickers.Set(element, box);

    internal static void SetBox(this Element element, LayoutBox box) => Boxes.Set(element, box);
}
