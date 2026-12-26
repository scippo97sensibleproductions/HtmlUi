#nullable enable
using System;
using HtmlUi.Css;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>Draws the scrollbar thumbs of a box.</summary>
internal static class ScrollbarPainter
{
    /// <summary>Semi-transparent white thumb.</summary>
    private static readonly Color4 ThumbColor = new(1f, 1f, 1f, 0.4f);

    /// <summary>True when either axis of the box shows a thumb.</summary>
    public static bool NeedsScrollbar(LayoutBox box) => Scrollbar.TryGet(box, vertical: true, out _) || Scrollbar.TryGet(box, vertical: false, out _);

    /// <summary>Paints both thumbs of the step's box, vertical first.</summary>
    public static void Paint(QuadEmitter emit, in PaintStep step)
    {
        if (Scrollbar.TryGet(step.Box, vertical: true, out var vertical)) PaintThumb(emit, step, vertical.Thumb);
        if (Scrollbar.TryGet(step.Box, vertical: false, out var horizontal)) PaintThumb(emit, step, horizontal.Thumb);
    }

    /// <summary>One pill-shaped solid thumb.</summary>
    private static void PaintThumb(QuadEmitter emit, in PaintStep step, PageRect thumb)
    {
        emit.Emit(new QuadShape
        {
            X = thumb.X, Y = thumb.Y, W = thumb.Width, H = thumb.Height,
            Radii = new Corners<float>(Math.Min(thumb.Width, thumb.Height) / 2f), Mode = PaintMode.Solid,
            Color = BoxGeometry.WithOpacity(ThumbColor, step.Opacity), Texture = TextureRef.None, U1 = 1f, V1 = 1f,
        }, step);
    }
}
