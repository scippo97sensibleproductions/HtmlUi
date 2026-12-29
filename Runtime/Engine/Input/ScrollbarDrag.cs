#nullable enable
using HtmlUi.Dom;
using HtmlUi.Layout;
using HtmlUi.Paint;

namespace HtmlUi.Engine;

/// <summary>Moves a scrollbar thumb with the pointer. All places are relative to the border box of the scrolled box.</summary>
internal sealed class ScrollbarDrag(ScrollController scroll)
{
    /// <summary>The thumb is thin, so a press this close to it counts as well.</summary>
    private const float Reach = 6f;

    private LayoutBox? box;
    private bool vertical;
    private float grabOffset;

    /// <summary>The box whose thumb is held, or null. A layout replaces boxes, so this is the present one.</summary>
    public LayoutBox? Box
    {
        get
        {
            var current = (box?.Kind == BoxKind.Picker ? box.Element?.GetPickerBox() : box?.Element?.GetBox()) ?? box;
            if (current?.Element is { } el && !el.IsAttachedToDocument) return null;
            return current;
        }
    }

    /// <summary>Forgets the drag when its box left the document or a dialog covers it now.</summary>
    public void Refresh(Element? modal)
    {
        if (Box is { Element: { } el } && (!el.IsAttachedToDocument || !ModalScope.Allows(modal, el))) box = null;
    }

    /// <summary>Grabs the thumb under a point; on the rest of the track the thumb jumps there first. False beside both.</summary>
    public bool Begin(LayoutBox? under, float x, float y) => TryGrab(under, x, y, isVertical: true) || TryGrab(under, y, x, isVertical: false);

    /// <summary>Drags the held thumb to a border-box point.</summary>
    public void Move(float x, float y)
    {
        if (Box is { } current && Scrollbar.TryGet(current, vertical, out var bar)) scroll.ScrollTo(current, bar.ScrollAt((vertical ? y : x) - grabOffset), !vertical);
    }

    /// <summary>Releases the thumb.</summary>
    public void End() => box = null;

    /// <summary>Tests one axis: on the thumb, or on its track (which jumps the thumb there).</summary>
    private bool TryGrab(LayoutBox? under, float across, float along, bool isVertical)
    {
        if (under == null || !Scrollbar.TryGet(under, isVertical, out var bar)) return false;
        var (edge, start, thickness, length) = isVertical
            ? (bar.Thumb.X, bar.Thumb.Y, bar.Thumb.Width, bar.Thumb.Height) : (bar.Thumb.Y, bar.Thumb.X, bar.Thumb.Height, bar.Thumb.Width);
        if (!(across >= edge - Reach && across < edge + thickness && along >= bar.TrackStart && along < bar.TrackStart + bar.Travel + length)) return false;

        bool isOnThumb = along >= start && along < start + length;
        if (!isOnThumb && across < edge) return false;
        (box, vertical, grabOffset) = (under, isVertical, isOnThumb ? along - start : length / 2f);
        if (!isOnThumb) scroll.ScrollTo(under, bar.ScrollAt(along - grabOffset), !isVertical);
        return true;
    }
}
