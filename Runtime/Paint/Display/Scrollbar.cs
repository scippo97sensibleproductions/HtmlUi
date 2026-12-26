#nullable enable
using System;
using HtmlUi.Css;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>Where a scrollbar thumb is, in px from the border box of its box. Painting and dragging both use it.</summary>
public readonly record struct Scrollbar(PageRect Thumb, float TrackStart, float Travel, float MaxScroll)
{
    private const float Thickness = 6f;
    private const float MinLength = 24f;

    /// <summary>Finds the thumb of one axis; false when that axis does not scroll or everything fits.</summary>
    public static bool TryGet(LayoutBox box, bool vertical, out Scrollbar bar)
    {
        bar = default;
        if (box?.Style is not { } style || (vertical ? style.OverflowY : style.OverflowX) is not (Overflow.Auto or Overflow.Scroll)) return false;
        var (width, height) = BoxGeometry.PaddingSize(box);
        float view = vertical ? height : width, content = BoxTransforms.Clean(vertical ? box.ScrollHeight : box.ScrollWidth);
        if (!(view > 0f) || content <= view) return false;

        float length = Math.Min(Math.Max(view * view / content, MinLength), view), travel = view - length, maxScroll = content - view;
        float trackStart = vertical ? box.Border.Top : box.Border.Left;
        float start = trackStart + Math.Clamp(BoxTransforms.Clean(vertical ? box.ScrollY : box.ScrollX) / maxScroll, 0f, 1f) * travel;
        var thumb = vertical
            ? new PageRect(box.Border.Left + width - Thickness, start, Thickness, length)
            : new PageRect(start, box.Border.Top + height - Thickness, length, Thickness);
        bar = new Scrollbar(thumb, trackStart, travel, maxScroll);
        return true;
    }

    /// <summary>The scroll position at which the thumb starts at a place on its track.</summary>
    public float ScrollAt(float thumbStart) => Travel > 0f ? Math.Clamp((thumbStart - TrackStart) / Travel, 0f, 1f) * MaxScroll : 0f;
}
