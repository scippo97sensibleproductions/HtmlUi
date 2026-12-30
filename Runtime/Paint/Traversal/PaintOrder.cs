#nullable enable
using System;
using HtmlUi.Layout;

namespace HtmlUi.Paint;

/// <summary>What is on top of what, and where. Painting and input share it, so they always agree and it is only worked out once.</summary>
public sealed class PaintOrder
{
    /// <summary>Tree walker that produces the sequence.</summary>
    private readonly PaintTraversal traversal = new();

    /// <summary>The built sequence; internal because paint and hit testing are the only readers.</summary>
    internal PaintSequence Sequence { get; } = new();

    /// <summary>The boxes this order belongs to, null before the first Build.</summary>
    public LayoutBox? Root { get; private set; }

    /// <summary>The order of boxes that were laid out.</summary>
    public static PaintOrder Of(LayoutBox root)
    {
        var order = new PaintOrder();
        order.Build(root);
        return order;
    }

    /// <summary>Works out the order again, after a layout, a scroll or a changed style.</summary>
    public void Build(LayoutBox root)
    {
        ArgumentNullException.ThrowIfNull(root);
        Root = root;
        traversal.Build(root, Sequence);
        foreach (var above in root.TopLayer)
        {
            // An anchor that is not painted, for example under visibility: hidden, hides what belongs to it.
            if (!BoxBounds.TryGetBounds(this, above.Anchor, out var anchor)) continue;
            PopupPlacement.Apply(above, anchor);
            traversal.PaintAbove(above.Box);
        }
    }
}
