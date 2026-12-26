#nullable enable
using System;
using HtmlUi.Css;

namespace HtmlUi.Layout;

/// <summary>Turns style lengths into used border-box sizes and edges.</summary>
internal static class BoxSizer
{
    internal const float MaxSize = 1e7f;

    /// <summary>Returns a finite size clamped to the layout limit.</summary>
    internal static float Finite(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value)) return 0f;
        return Math.Clamp(value, -MaxSize, MaxSize);
    }

    /// <summary>Returns a non-negative finite size clamped to the layout limit.</summary>
    internal static float NonNegative(float value)
    {
        float v = Finite(value);
        return v < 0f ? 0f : v;
    }

    /// <summary>Resolves padding and border edges; percentages use the containing width.</summary>
    internal static void ResolveEdges(LayoutBox box, float containingWidth)
    {
        ComputedStyle? s = box.Style;
        float cw = NonNegative(containingWidth);
        box.Padding = new Edges<float>(
            Resolve(s.Padding.Top, cw), Resolve(s.Padding.Right, cw),
            Resolve(s.Padding.Bottom, cw), Resolve(s.Padding.Left, cw));
        box.Border = new Edges<float>(
            NonNegative(s.BorderWidth.Top), NonNegative(s.BorderWidth.Right),
            NonNegative(s.BorderWidth.Bottom), NonNegative(s.BorderWidth.Left));
    }

    /// <summary>Resolves margins; auto margins stay zero here so callers can centre explicitly.</summary>
    internal static void ResolveMargins(LayoutBox box, float containingWidth)
    {
        ComputedStyle? s = box.Style;
        float cw = NonNegative(containingWidth);
        box.Margin = new Edges<float>(
            MarginValue(s.Margin.Top, cw), MarginValue(s.Margin.Right, cw),
            MarginValue(s.Margin.Bottom, cw), MarginValue(s.Margin.Left, cw));
    }

    /// <summary>Margin length against the containing width; keywords (auto) give 0 here.</summary>
    private static float MarginValue(Length length, float basis)
    {
        if (length.Kind != LengthKind.Value) return 0f;
        return Finite(length.Resolve(basis, 0f));
    }

    /// <summary>Padding length against the containing width, never negative.</summary>
    private static float Resolve(Length length, float basis)
    {
        if (length.Kind != LengthKind.Value) return 0f;
        return NonNegative(length.Resolve(basis, 0f));
    }

    /// <summary>Applies min and max width to a border-box width; min wins when they conflict.</summary>
    internal static float ClampWidth(LayoutBox box, float borderBoxWidth, float containingWidth)
    {
        ComputedStyle? s = box.Style;
        float extra = box.EdgesX;
        float min = MinLimit(s.MinWidth, containingWidth, extra, s.BoxSizing);
        float max = MaxLimit(s.MaxWidth, containingWidth, extra, s.BoxSizing);
        if (max < min) max = min;
        float w = NonNegative(borderBoxWidth);
        if (w < min) w = min;
        if (w > max) w = max;
        return NonNegative(w);
    }

    /// <summary>Applies min and max height to a border-box height; min wins when they conflict.</summary>
    internal static float ClampHeight(LayoutBox box, float borderBoxHeight, float containingHeight)
    {
        ComputedStyle? s = box.Style;
        float extra = box.EdgesY;
        float min = MinLimit(s.MinHeight, float.IsFinite(containingHeight) ? containingHeight : 0f, extra, s.BoxSizing);
        float max = MaxLimit(s.MaxHeight, containingHeight, extra, s.BoxSizing);
        if (max < min) max = min;
        float h = NonNegative(borderBoxHeight);
        if (h < min) h = min;
        if (h > max) h = max;
        return NonNegative(h);
    }

    /// <summary>Minimum border-box limit: the min length plus edges, or at least the edges under border-box.</summary>
    private static float MinLimit(Length min, float basis, float extra, BoxSizing sizing)
    {
        if (min.Kind != LengthKind.Value) return 0f;
        float v = NonNegative(min.Resolve(basis, 0f));
        return sizing == BoxSizing.BorderBox ? Math.Max(v, extra) : v + extra;
    }

    /// <summary>Maximum border-box limit; an absent or unresolvable limit means <see cref="MaxSize"/>.</summary>
    private static float MaxLimit(Length max, float basis, float extra, BoxSizing sizing)
    {
        if (max.Kind != LengthKind.Value) return MaxSize;
        if (max.Percent != 0f && !float.IsFinite(basis)) return MaxSize;
        float raw = max.Resolve(float.IsFinite(basis) ? basis : 0f, 0f);
        if (!float.IsFinite(raw)) return MaxSize;
        if (raw < 0f) return 0f;
        float v = NonNegative(raw);
        return sizing == BoxSizing.BorderBox ? Math.Max(v, extra) : v + extra;
    }

    /// <summary>Converts a specified width to a border-box width, or null when auto.</summary>
    internal static float? SpecifiedWidth(LayoutBox box, float containingWidth)
    {
        ComputedStyle? s = box.Style;
        if (s.Width.Kind != LengthKind.Value) return null;
        float v = NonNegative(s.Width.Resolve(containingWidth, 0f));
        float extra = box.EdgesX;
        return s.BoxSizing == BoxSizing.BorderBox ? Math.Max(v, extra) : v + extra;
    }

    /// <summary>Converts a specified height to a border-box height, or null when auto or indefinite.</summary>
    internal static float? SpecifiedHeight(LayoutBox box, float containingHeight)
    {
        ComputedStyle? s = box.Style;
        if (s.Height.Kind != LengthKind.Value) return null;
        if (!float.IsFinite(containingHeight) && s.Height.Percent != 0f) return null;
        float basis = float.IsFinite(containingHeight) ? containingHeight : 0f;
        float v = NonNegative(s.Height.Resolve(basis, 0f));
        float extra = box.EdgesY;
        return s.BoxSizing == BoxSizing.BorderBox ? Math.Max(v, extra) : v + extra;
    }
}
