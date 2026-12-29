#nullable enable
using System.Globalization;
using HtmlUi.Css;
using HtmlUi.Dom;
using HtmlUi.Layout;

namespace HtmlUi.Engine;

/// <summary>
/// The copy of a dragged element that follows the pointer. It is the last child of the html element, so no box of the page
/// clips or covers it, and it keeps the styles that the original has at its place. The outer element moves, the inner one
/// belongs to the page's own CSS.
/// </summary>
internal sealed class DragImage
{
    /// <summary>The styles that keep the copy at its size and out of the way of the pointer, whatever the page says.</summary>
    private static readonly (string Property, string Value)[] Fixed =
    [
        ("position", "absolute"), ("left", "0"), ("top", "0"), ("right", "auto"), ("bottom", "auto"), ("margin", "0"), ("box-sizing", "border-box"),
        ("min-width", "0"), ("min-height", "0"), ("max-width", "none"), ("max-height", "none"),
    ];

    private readonly Element holder;
    private readonly float grabX;
    private readonly float grabY;

    private DragImage(Element holder, float grabX, float grabY) => (this.holder, this.grabX, this.grabY) = (holder, grabX, grabY);

    /// <summary>Copies an element as it is now. The grab point, relative to its border box, stays at the pointer.</summary>
    public static DragImage? Create(Element source, float grabX, float grabY)
    {
        if (source.OwnerDocument.Root is not { } root || source.GetBox() is not { } box) return null;
        var copy = (Element)source.CloneNode(deep: true);
        foreach (var part in copy.Subtree()) part.SetStyle("pointer-events", "none !important");
        foreach (var (property, value) in Fixed) copy.SetStyle(property, value + " !important");
        copy.SetStyle("width", Px(box.Width) + " !important");
        copy.SetStyle("height", Px(box.Height) + " !important");
        copy.State |= ElementState.DragImage;
        StylePlace.Share(copy, source);

        var holder = source.OwnerDocument.CreateElement(StylePlace.CopyHolder);
        holder.AppendChild(copy);
        root.AppendChild(holder);
        return new DragImage(holder, grabX, grabY);
    }

    /// <summary>Moves the grab point to a point of the page.</summary>
    public void MoveTo(float x, float y) => holder.SetStyle("translate", $"{Px(x - grabX)} {Px(y - grabY)}");

    /// <summary>Takes the copy out of the page.</summary>
    public void Remove() => holder.Remove();

    private static string Px(float value) => value.ToString("0.###", CultureInfo.InvariantCulture) + "px";
}
