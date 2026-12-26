using System.Collections.Generic;
using HtmlUi.Css;
using HtmlUi.Layout;
using HtmlUi.Paint;
using NUnit.Framework;
using static HtmlUi.Tests.Paint.Display.DisplayTestHelpers;

namespace HtmlUi.Tests.Paint.Display;

/// <summary>Traversal rules: sibling order, clip restoration, stacking contexts and empty clips.</summary>
[TestFixture]
public sealed class PaintWalkTests
{
    /// <summary>Opaque red.</summary>
    private static readonly Color4 Red = new(1f, 0f, 0f, 1f);
    /// <summary>Opaque lime.</summary>
    private static readonly Color4 Lime = new(0f, 1f, 0f, 1f);

    /// <summary>Siblings after a box with children are painted once each.</summary>
    [Test]
    public void Siblings_after_a_box_with_children_are_painted_once_each()
    {
        LayoutBox root = Box(0, 0, 100, 100);
        LayoutBox first = Box(0, 0, 10, 10, s => s.BackgroundColor = Red, root);
        Box(0, 0, 5, 5, s => s.BackgroundColor = Red, first);
        Box(20, 0, 10, 10, s => s.BackgroundColor = Red, root);
        Box(40, 0, 10, 10, s => s.BackgroundColor = Red, root);
        Assert.AreEqual(16, BuildList(root, Context()).VertexCount);
    }

    /// <summary>Hit order lists every box once.</summary>
    [Test]
    public void Hit_order_lists_every_box_once()
    {
        LayoutBox root = Box(0, 0, 100, 100);
        LayoutBox first = Box(0, 0, 10, 10, null, root);
        LayoutBox inner = Box(0, 0, 5, 5, null, first);
        LayoutBox second = Box(20, 0, 10, 10, null, root);
        LayoutBox third = Box(40, 0, 10, 10, null, root);
        var hits = new List<LayoutBox>();
        DisplayTestHelpers.TopmostFirst(root, hits);
        CollectionAssert.AreEqual(new[] { third, second, inner, first, root }, hits);
    }

    /// <summary>Clip still applies to the sibling after an escaping box.</summary>
    [Test]
    public void Clip_still_applies_to_the_sibling_after_an_escaping_box()
    {
        LayoutBox root = Box(0, 0, 100, 100, s => s.Position = Position.Relative);
        LayoutBox clip = Box(0, 0, 20, 20, s => s.OverflowX = s.OverflowY = Overflow.Hidden, root);
        Box(50, 50, 10, 10, s => { s.Position = Position.Absolute; s.ZIndex = -1; }, clip);
        Box(0, 0, 60, 20, s => { s.Position = Position.Relative; s.BackgroundColor = Red; }, clip);
        Assert.AreEqual(255, Px(RenderBox(root, Context(), 100, 100), 40, 10).G);
    }

    /// <summary>Z index competes across parents of one stacking context.</summary>
    [Test]
    public void Z_index_competes_across_parents_of_one_stacking_context()
    {
        LayoutBox root = Box(0, 0, 100, 100);
        LayoutBox a = Box(0, 0, 50, 50, null, root);
        Box(0, 0, 50, 50, s => { s.Position = Position.Relative; s.ZIndex = 5; s.BackgroundColor = Red; }, a);
        Box(0, 0, 50, 50, s => { s.Position = Position.Relative; s.ZIndex = 1; s.BackgroundColor = Lime; }, root);
        Assert.AreEqual(255, Px(RenderBox(root, Context(), 100, 100), 10, 10).R);
    }

    /// <summary>Children of a collapsed box with hidden overflow are invisible.</summary>
    [Test]
    public void Children_of_a_collapsed_box_with_hidden_overflow_are_invisible()
    {
        LayoutBox root = Box(0, 0, 100, 100);
        LayoutBox clip = Box(0, 0, 50, 0, s => s.OverflowX = s.OverflowY = Overflow.Hidden, root);
        Box(0, 0, 50, 50, s => s.BackgroundColor = Red, clip);
        Assert.AreEqual(255, Px(RenderBox(root, Context(), 100, 100), 10, 10).G);
    }

    /// <summary>Scale zero hides the box.</summary>
    [Test]
    public void Scale_zero_hides_the_box()
    {
        LayoutBox root = Box(0, 0, 100, 100);
        Box(0, 0, 50, 50, s => { s.ScaleX = 0f; s.ScaleY = 0f; s.BackgroundColor = Red; }, root);
        Assert.AreEqual(255, Px(RenderBox(root, Context(), 100, 100), 25, 25).G);
    }
}
