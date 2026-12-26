#nullable enable
using HtmlUi.Css;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>
/// The background behind the page. As in browsers the background of html, or of body when html has none, fills the whole
/// screen however small that element is, and its opacity and transform do not touch it.
/// </summary>
internal static class CanvasBackground
{
    /// <summary>The box whose background fills the screen, or null.</summary>
    public static LayoutBox? SourceOf(LayoutBox root)
    {
        if (HasBackground(root)) return root;
        foreach (LayoutBox child in root.Children)
            if (child.Element?.TagName == "body") return HasBackground(child) ? child : null;
        return null;
    }

    /// <summary>Paints it over the viewport, below everything else.</summary>
    public static void Paint(QuadEmitter emit, LayoutBox source, PaintContext context)
    {
        float width = context.ViewportWidth, height = context.ViewportHeight;
        var area = new BackgroundArea(width, height, default, 0f, 0f, width, height);
        var step = new PaintStep(source, PaintPhase.Decoration, Affine2D.Identity, 1f, -1);
        BackgroundPainter.Paint(emit, step, area, context);
    }

    /// <summary>True when the box paints any background (colour or image layer).</summary>
    private static bool HasBackground(LayoutBox box)
        => box.Style is { } style && (style.BackgroundColor.A > 0f || style.Backgrounds is { Length: > 0 });
}
