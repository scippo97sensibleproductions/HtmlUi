#nullable enable
using HtmlUi.Css;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>Which boxes leave the normal painting order and by which z-index they compete.</summary>
internal static class StackingLayer
{
    /// <summary>The z-index where it applies: on positioned boxes and flex items. Null means auto.</summary>
    public static int? ZIndexOf(LayoutBox box)
        => box.Style.Position != Position.Static || box.Parent is { IsFlexContainer: true } ? box.Style.ZIndex : null;

    /// <summary>True when descendants are ordered inside this box and never against boxes outside.</summary>
    public static bool IsContext(LayoutBox box)
        => box.Style.Position == Position.Fixed || box.Style.Opacity < 1f || box.Style.HasTransform
            || box.Style.ClipPath is { IsNone: false } || box.Style.Filter is { IsNone: false } || ZIndexOf(box) != null;

    /// <summary>True when the box is painted above or below the normal boxes of the context it belongs to.</summary>
    public static bool IsLayer(LayoutBox box) => box.Style.Position != Position.Static || IsContext(box);
}
