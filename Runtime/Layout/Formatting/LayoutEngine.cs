#nullable enable
using System.Collections.Generic;
using HtmlUi.Css;
using HtmlUi.Dom;

namespace HtmlUi.Layout;

/// <summary>Builds the box tree from a styled document; every element also gets its box, for paint and hit testing.</summary>
public sealed class LayoutEngine
{
    /// <summary>Lays out the whole document and returns the root box.</summary>
    public LayoutBox Layout(Document document, LayoutContext context)
    {
        LayoutContext ctx = context ?? new LayoutContext();
        float viewportW = BoxSizer.NonNegative(float.IsFinite(ctx.ViewportWidth) ? ctx.ViewportWidth : 0f);
        float viewportH = BoxSizer.NonNegative(float.IsFinite(ctx.ViewportHeight) ? ctx.ViewportHeight : 0f);

        Element? rootElement = document?.Root;
        var builder = new BoxTreeBuilder(ctx, new LayoutConditions(this, ctx.Fonts, ctx.Images, viewportW, viewportH, document?.LayoutVersion ?? 0));
        LayoutBox? root = rootElement != null ? builder.BuildRoot(rootElement) : null;
        if (root == null)
        {
            root = EmptyRoot(viewportW, viewportH);
            StoreBoxes(root);
            return root;
        }
        var boxes = new BoxLayout(ctx);
        var input = new LayoutInput(viewportW, viewportH, viewportW, WidthMode.Fill);
        boxes.Layout(root, input);
        root.X = 0f;
        root.Y = 0f;

        new PositionedBoxes(boxes).Apply(root);
        new ScrollExtents().Apply(root);
        StoreBoxes(root);
        root.TopLayer = new TopLayer(builder, boxes).Build(document!);
        foreach (var above in root.TopLayer) StoreBoxes(above.Box);
        return root;
    }

    /// <summary>Viewport-sized block used when the document has no root box (missing or display:none root).</summary>
    private static LayoutBox EmptyRoot(float width, float height) => new()
    {
        Kind = BoxKind.Element,
        Style = ComputedStyle.Default.ForAnonymousBlock(),
        Display = Display.Block,
        Width = BoxSizer.NonNegative(width),
        Height = BoxSizer.NonNegative(height),
    };

    /// <summary>Records every element box on its element, iteratively (deep trees cannot overflow).</summary>
    private static void StoreBoxes(LayoutBox root)
    {
        var stack = new Stack<LayoutBox>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            LayoutBox box = stack.Pop();
            if (box.Element != null && box.Kind == BoxKind.Element) box.Element.SetBox(box);
            for (int i = box.ChildList.Count - 1; i >= 0; i--) stack.Push(box.ChildList[i]);
        }
    }
}
