#nullable enable
using System;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>
/// Where a box goes that pops up next to another one: below it, or above it when there is too little room below and more
/// above. It never leaves the page: it moves sideways, and gets lower where it does not fit. Its margins are the gap.
/// </summary>
internal static class PopupPlacement
{
    /// <summary>Places a box of the top layer next to the present bounds of its anchor.</summary>
    public static void Apply(TopLayerBox popup, in PageRect anchor)
    {
        var margin = popup.Box.Margin;
        var place = Beside(anchor, popup.Box.Width, popup.NaturalHeight, margin.Left, margin.Top, margin.Bottom, popup.ViewportWidth, popup.ViewportHeight);
        popup.Place(place.X, place.Y, place.Height);
    }

    /// <summary>The place for a box of a size; gapBelow counts when it goes below the anchor, gapAbove when it goes above.</summary>
    internal static PageRect Beside(in PageRect anchor, float width, float height, float shiftX, float gapBelow, float gapAbove, float pageWidth, float pageHeight)
    {
        float roomBelow = pageHeight - anchor.Bottom - gapBelow, roomAbove = anchor.Y - gapAbove;
        bool isBelow = height <= roomBelow || roomBelow >= roomAbove;
        // An anchor outside the page leaves more room on one side than the page has.
        float used = Math.Min(height, Math.Clamp(isBelow ? roomBelow : roomAbove, 0f, pageHeight));
        float y = isBelow ? anchor.Bottom + gapBelow : anchor.Y - gapAbove - used;
        return new PageRect(
            Math.Clamp(anchor.X + shiftX, 0f, Math.Max(0f, pageWidth - width)),
            Math.Clamp(y, 0f, Math.Max(0f, pageHeight - used)), width, used);
    }
}
