#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>One axis of one out-of-flow box: its insets resolved against the containing block.</summary>
internal readonly record struct InsetPlacement(
    BoxAxis Axis,
    float? StartInset,
    float? EndInset,
    float StartMargin,
    float EndMargin,
    bool StartMarginAuto,
    bool EndMarginAuto,
    float BlockStart,
    float BlockSize,
    float StaticPosition,
    float StaticAlign)
{
    /// <summary>Room for the margin box. A box that stands at its static position reaches to the end of the block.</summary>
    internal float Available => BoxSizer.NonNegative(StartInset == null && EndInset == null && StaticAlign == 0f
        ? BlockStart + BlockSize - StaticPosition
        : BlockSize - (StartInset ?? 0f) - (EndInset ?? 0f));

    /// <summary>Resolves one axis; auto margins read as zero, the size is forced only for a stretched box.</summary>
    internal static InsetPlacement Of(LayoutBox child, BoxAxis axis, ContainingBlock block, float staticPosition, float staticAlign)
    {
        float blockSize = block.Size(axis);
        float? start = Inset(axis.InsetStart(child.Style), blockSize);
        float? end = Inset(axis.InsetEnd(child.Style), blockSize);
        return new InsetPlacement(
            axis, start, end,
            axis.MarginStart(child), axis.MarginEnd(child),
            axis.IsMarginStartAuto(child), axis.IsMarginEndAuto(child),
            block.Start(axis), blockSize, BoxSizer.Finite(staticPosition), BoxSizer.Finite(staticAlign));
    }

    /// <summary>A set inset resolved against the block size; auto stays open.</summary>
    private static float? Inset(Length length, float blockSize)
        => length.IsAuto ? null : BoxSizer.Finite(length.Resolve(blockSize, 0f));

    /// <summary>The stretched border-box size, or null when this axis does not stretch the box.</summary>
    internal float? StretchedSize(LayoutBox child)
    {
        if (StartInset is not float start || EndInset is not float end) return null;
        if (child.Replaced != null || child.Style.AspectRatio != null) return null;
        if (Axis.Specified(child, BlockSize) != null) return null;
        return Axis.Clamp(child, BoxSizer.NonNegative(BlockSize - start - end - StartMargin - EndMargin), BlockSize);
    }

    /// <summary>Puts the border box at its used position and writes the used margins.</summary>
    internal void Apply(LayoutBox child, float size, float parentStart)
    {
        var (startMargin, endMargin) = UsedMargins(size);
        float position = (StartInset, EndInset) switch
        {
            ({ } start, _) => BlockStart + start + startMargin,
            (null, { } end) => BlockStart + BlockSize - end - endMargin - size,
            _ => StaticPosition - (startMargin + size + endMargin) * StaticAlign + startMargin,
        };
        Axis.SetPosition(child, position - parentStart);
        Axis.SetMargins(child, startMargin, endMargin);
    }

    /// <summary>Auto margins share what is left between two insets.</summary>
    private (float Start, float End) UsedMargins(float size)
    {
        if (StartInset is not { } start || EndInset is not { } end) return (StartMargin, EndMargin);
        float free = Math.Max(0f, BlockSize - start - end - StartMargin - EndMargin - size);
        if (StartMarginAuto && EndMarginAuto) return (free / 2f, free / 2f);
        return (StartMarginAuto ? free : StartMargin, EndMarginAuto ? free : EndMargin);
    }
}
