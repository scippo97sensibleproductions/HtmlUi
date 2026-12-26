#nullable enable
using System;

namespace HtmlUi.Layout;

/// <summary>The rectangle an inline box covers.</summary>
internal readonly record struct InlineArea(float Left, float Top, float Right, float Bottom)
{
    public InlineArea Union(in InlineArea other) => new(
        Math.Min(Left, other.Left), Math.Min(Top, other.Top), Math.Max(Right, other.Right), Math.Max(Bottom, other.Bottom));
}
