using System;
using System.Collections.Generic;
using HtmlUi.Css;
using HtmlUi.Layout;
using NUnit.Framework;
namespace HtmlUi.Tests.Layout.Flex;
/// <summary>Flex item base size, limits and collection rules with hand-computed expectations.</summary>
[TestFixture]
internal class FlexItemsTests
{
    private static readonly float[] ExpectedOrdersAreStableAndOutOfFlowChildrenAreSkipped = new[] { 30f, 60f, 10f, 50f, 20f, 40f };
    private static readonly float[] ExpectedOrdersAreStableAndOutOfFlowChildrenAreSkipped2 = new[] { 1f, 2f, 3f };
    private static readonly float[] ExpectedOrdersAreStableAndOutOfFlowChildrenAreSkipped3 = new[] { 10f, 20f };
    private static readonly float[] ExpectedFlexBasisValueCasesAndBoxSizingWithPadding = new[] { 50f, 100f, 0f, 90f, 64f };
    private static readonly float[] ExpectedFlexBasisValueCasesAndBoxSizingWithPadding2 = new[] { 80f, 50f, 30f };
    private const float Tol = 0.001f;
    private const int FuzzIterations = 2000;
    private const int LoadItems = 5000;
    private sealed class RecordingLayout(SizeRange content, BoxResult probe) : IBoxLayout
    {
        /// <summary>Test Boxes Context.</summary>
        public LayoutContext Context => TestBoxes.Context();
        /// <summary>Probes.</summary>
        public List<LayoutInput> Probes { get; } = [];
        /// <summary>Measures.</summary>
        public int Measures { get; private set; }
        /// <summary>Resolve edges.</summary>
        public void ResolveEdges(LayoutBox box, float containingWidth)
        {
            BoxSizer.ResolveEdges(box, containingWidth);
            BoxSizer.ResolveMargins(box, containingWidth);
        }
        public SizeRange Measure(LayoutBox box) { Measures++; return content; }
        public SizeRange MeasureContent(LayoutBox box) { Measures++; return content; }
        public BoxResult Probe(LayoutBox box, in LayoutInput input) { Probes.Add(input); return probe; }
        public BoxResult Layout(LayoutBox box, in LayoutInput input) => probe;
    }
    /// <summary>Container.</summary>
    private static LayoutBox Container(Action<ComputedStyle> style = null, params LayoutBox[] children)
        => TestBoxes.Box(Display.Flex, style, children);
    /// <summary>Item.</summary>
    private static LayoutBox Item(Action<ComputedStyle> style = null) => TestBoxes.Box(Display.Block, style);
    /// <summary>Fixed.</summary>
    private static LayoutBox Fixed(float basis, Action<ComputedStyle> more = null)
        => Item(s => { s.FlexBasis = Length.FromPx(basis); s.MinWidth = Length.Zero; more?.Invoke(s); });
    /// <summary>Collect.</summary>
    private static List<FlexItem> Collect(LayoutBox container, float width, float height, IBoxLayout boxes = null)
        => FlexItems.Collect(container, new ContentSpace(width, height), FlexAxes.Of(container.Style), boxes ?? new RecordingLayout(new SizeRange(0f, 0f), default));
    /// <summary>Probe width.</summary>
    private static BoxResult ProbeWidth(float width) => new(width, 0f, null, null, default, default, false);
    /// <summary>Probe height.</summary>
    private static BoxResult ProbeHeight(float height) => new(0f, height, null, null, default, default, false);
    /// <summary>Row item.</summary>
    private static FlexItem RowItem(Action<ComputedStyle> style, IBoxLayout boxes)
        => Collect(Container(null, Item(style)), 400f, 300f, boxes)[0];
    /// <summary>Column probe.</summary>
    private static LayoutInput ColumnProbe(Action<ComputedStyle> containerStyle, Action<ComputedStyle> itemStyle)
    {
        var layout = new RecordingLayout(default, ProbeHeight(100f));
        Collect(Container(s => { s.FlexDirection = FlexDirection.Column; containerStyle?.Invoke(s); }, Item(itemStyle)), 300f, 200f, layout);
        return layout.Probes[0];
    }
    [Test] public void OrdersAreStableAndOutOfFlowChildrenAreSkipped()
    {
        float[] basis = { 10f, 20f, 30f, 40f, 50f, 60f };
        int[] order = { 0, 2, -1, 2, 0, -1 };
        var children = new List<LayoutBox>();
        for (int i = 0; i < basis.Length; i++) { int index = i; children.Add(Fixed(basis[index], s => s.Order = order[index])); }
        CollectionAssert.AreEqual(ExpectedOrdersAreStableAndOutOfFlowChildrenAreSkipped,
            Collect(Container(null, [.. children]), 400f, 300f).ConvertAll(i => i.Base));
        CollectionAssert.AreEqual(ExpectedOrdersAreStableAndOutOfFlowChildrenAreSkipped2,
            Collect(Container(null, Fixed(1f), Fixed(2f), Fixed(3f)), 400f, 300f).ConvertAll(i => i.Base));
        var flow = Container(null, Fixed(10f), Fixed(99f, s => s.Position = Position.Absolute),
            Fixed(88f, s => s.Position = Position.Fixed), Fixed(20f));
        CollectionAssert.AreEqual(ExpectedOrdersAreStableAndOutOfFlowChildrenAreSkipped3, Collect(flow, 400f, 300f).ConvertAll(i => i.Base));
    }
    [Test] public void FlexBasisValueCasesAndBoxSizingWithPadding()
    {
        var layout = new RecordingLayout(new SizeRange(12f, 64f), default);
        var items = Collect(Container(null,
            Fixed(50f),
            Item(s => { s.FlexBasis = Length.FromPercent(25f); s.MinWidth = Length.Zero; }),
            Fixed(0f),
            Item(s => { s.FlexBasis = Length.Auto; s.Width = Length.FromPx(90f); s.MinWidth = Length.Zero; }),
            Item(s => { s.FlexBasis = Length.Auto; s.MinWidth = Length.Zero; })), 400f, 300f, layout);
        CollectionAssert.AreEqual(ExpectedFlexBasisValueCasesAndBoxSizingWithPadding, items.ConvertAll(i => i.Base));
        var indefinite = new RecordingLayout(new SizeRange(12f, 77f), default);
        var percent = Collect(Container(null, Item(s => s.FlexBasis = Length.FromPercent(25f))), float.NaN, 300f, indefinite)[0];
        Assert.AreEqual(77f, percent.Base, Tol);
        Assert.AreEqual(12f, percent.Min, Tol);
        Edges<Length> padding = new(Length.Zero, Length.FromPx(20f), Length.Zero, Length.FromPx(10f));
        var boxed = Collect(Container(null,
            Fixed(50f, s => s.Padding = padding),
            Fixed(50f, s => { s.BoxSizing = BoxSizing.BorderBox; s.Padding = padding; }),
            Fixed(10f, s => { s.BoxSizing = BoxSizing.BorderBox; s.Padding = padding; })), 400f, 300f);
        CollectionAssert.AreEqual(ExpectedFlexBasisValueCasesAndBoxSizingWithPadding2, boxed.ConvertAll(i => i.Base));
        Assert.AreEqual(30f, boxed[0].MainEdges, Tol);
        var column = Item(s => { s.FlexBasis = Length.FromPx(50f); s.MinHeight = Length.Zero;
            s.Padding = new Edges<Length>(Length.FromPx(5f), Length.Zero, Length.FromPx(7f), Length.Zero); });
        Assert.AreEqual(62f, Collect(Container(s => s.FlexDirection = FlexDirection.Column, column), 400f, 300f)[0].Base, Tol);
    }
    [Test] public void ColumnContentHeightIsProbedOnceAndStretchedWidthIsForced()
    {
        var layout = new RecordingLayout(default, ProbeHeight(140f));
        var item = Collect(Container(s => s.FlexDirection = FlexDirection.Column, Item()), 300f, float.NaN, layout)[0];
        Assert.AreEqual(140f, item.Base, Tol);
        Assert.AreEqual(140f, item.Min, Tol);
        Assert.AreEqual(1, layout.Probes.Count);
        Assert.AreEqual(300f, layout.Probes[0].ForcedWidth);
        Assert.IsTrue(layout.Probes[0].IgnoreOwnHeight);
        Assert.AreEqual(300f, ColumnProbe(null, null).ForcedWidth);
        var margins = new Edges<Length>(Length.Zero, Length.FromPx(30f), Length.Zero, Length.FromPx(20f));
        Assert.AreEqual(250f, ColumnProbe(null, s => s.Margin = margins).ForcedWidth);
        Assert.AreEqual(200f, ColumnProbe(null, s => s.MaxWidth = Length.FromPx(200f)).ForcedWidth);
        Assert.IsNull(ColumnProbe(s => s.FlexWrap = FlexWrap.Wrap, null).ForcedWidth);
        Assert.IsNull(ColumnProbe(s => s.AlignItems = Align.Center, null).ForcedWidth);
        Assert.IsNull(ColumnProbe(null, s => s.AlignSelf = Align.Center).ForcedWidth);
        Assert.IsNull(ColumnProbe(null, s => s.Margin = new Edges<Length>(Length.Zero, Length.Zero, Length.Zero, Length.Auto)).ForcedWidth);
        Assert.IsNull(ColumnProbe(null, s => s.Width = Length.FromPx(120f)).ForcedWidth);
    }
    [Test] public void AutomaticMinimumUsesContentSpecifiedAndMax()
    {
        var content = new RecordingLayout(new SizeRange(20f, 80f), default);
        Assert.AreEqual(20f, RowItem(s => s.FlexBasis = Length.FromPx(50f), content).Min, Tol);
        Assert.AreEqual(15f, RowItem(s => { s.FlexBasis = Length.FromPx(50f); s.Width = Length.FromPx(15f); }, content).Min, Tol);
        Assert.AreEqual(10f, RowItem(s => { s.FlexBasis = Length.FromPx(50f); s.MaxWidth = Length.FromPx(10f); }, content).Min, Tol);
        var hidden = new RecordingLayout(new SizeRange(20f, 80f), default);
        var hiddenItem = RowItem(s => { s.FlexBasis = Length.FromPx(50f); s.OverflowX = Overflow.Hidden;
            s.Padding = new Edges<Length>(Length.Zero, Length.FromPx(5f), Length.Zero, Length.FromPx(3f)); }, hidden);
        Assert.AreEqual(8f, hiddenItem.Min, Tol);
        Assert.AreEqual(0, hidden.Measures);
        var zero = new RecordingLayout(new SizeRange(20f, 80f), default);
        Assert.AreEqual(0f, RowItem(s => { s.FlexBasis = Length.FromPx(50f); s.MinWidth = Length.Zero; }, zero).Min, Tol);
        Assert.AreEqual(0, zero.Measures);
    }
    [Test] public void ReplacedAndAspectRatioWithCrossSizeProbeWidth()
    {
        var layout = new RecordingLayout(new SizeRange(5f, 75f), ProbeWidth(80f));
        var replaced = Item(s => s.MinWidth = Length.Zero);
        replaced.Replaced = new ReplacedSize(200f, 100f, true);
        var replacedItem = Collect(Container(null, replaced), 400f, 300f, layout)[0];
        Assert.AreEqual(80f, replacedItem.Base, Tol);
        Assert.AreEqual(1, layout.Probes.Count);
        Assert.AreEqual(0, layout.Measures);
        Assert.IsNull(layout.Probes[0].ForcedWidth);
        var ratioLayout = new RecordingLayout(new SizeRange(5f, 75f), ProbeWidth(120f));
        var ratio = Collect(Container(null, Item(s => { s.AspectRatio = 2f; s.Height = Length.FromPx(40f); })), 400f, 300f, ratioLayout)[0];
        Assert.AreEqual(120f, ratio.Base, Tol);
        Assert.AreEqual(1, ratioLayout.Probes.Count);
        Assert.AreEqual(0, ratioLayout.Measures);
        var autoLayout = new RecordingLayout(new SizeRange(5f, 75f), ProbeWidth(120f));
        var auto = Collect(Container(null, Item(s => { s.AspectRatio = 2f; s.MinWidth = Length.Zero; })), 400f, 300f, autoLayout)[0];
        Assert.AreEqual(75f, auto.Base, Tol);
        Assert.AreEqual(0, autoLayout.Probes.Count);
        Assert.AreEqual(1, autoLayout.Measures);
    }
    [Test] public void MarginsFollowAxisReversalAndAlignSelfResolution()
    {
        Edges<Length> m = new(Length.FromPx(1f), Length.FromPx(2f), Length.FromPx(3f), Length.FromPx(4f));
        FlexItem Make(FlexDirection direction, FlexWrap wrap = FlexWrap.NoWrap, Align containerAlign = Align.Normal, Align self = Align.Auto)
            => Collect(Container(s => { s.FlexDirection = direction; s.FlexWrap = wrap; s.AlignItems = containerAlign; },
                Item(s => { s.FlexBasis = Length.FromPx(10f); s.MinWidth = Length.Zero; s.MinHeight = Length.Zero; s.Margin = m; s.AlignSelf = self; })),
                400f, 300f)[0];
        var row = Make(FlexDirection.Row);
        Assert.AreEqual(new FlexMargins(4f, 2f), row.MainMargins);
        Assert.AreEqual(new FlexMargins(1f, 3f), row.CrossMargins);
        Assert.AreEqual(new FlexMargins(2f, 4f), Make(FlexDirection.RowReverse).MainMargins);
        var column = Make(FlexDirection.Column);
        Assert.AreEqual(new FlexMargins(1f, 3f), column.MainMargins);
        Assert.AreEqual(new FlexMargins(4f, 2f), column.CrossMargins);
        Assert.AreEqual(new FlexMargins(3f, 1f), Make(FlexDirection.ColumnReverse).MainMargins);
        Assert.AreEqual(new FlexMargins(3f, 1f), Make(FlexDirection.Row, FlexWrap.WrapReverse).CrossMargins);
        Assert.AreEqual(Align.Center, Make(FlexDirection.Row, containerAlign: Align.Center).Align);
        Assert.AreEqual(Align.Stretch, Make(FlexDirection.Row, containerAlign: Align.Normal).Align);
        Assert.AreEqual(Align.Stretch, Make(FlexDirection.Row, containerAlign: Align.Center, self: Align.Normal).Align);
        Assert.AreEqual(Align.End, Make(FlexDirection.Row, containerAlign: Align.Center, self: Align.End).Align);
        Assert.AreEqual(Align.Stretch, Make(FlexDirection.Row, containerAlign: Align.Auto).Align);
    }
    [Test] public void GrowShrinkRejectHostileFactorsAndSetBasisNeedsNoMeasure()
    {
        foreach (float value in new[] { -5f, float.NaN, float.PositiveInfinity, float.NegativeInfinity })
        {
            var item = Collect(Container(null, Fixed(10f, s => { s.FlexGrow = value; s.FlexShrink = value; })), 400f, 300f)[0];
            Assert.AreEqual(0f, item.Grow, $"grow {value}");
            Assert.AreEqual(0f, item.Shrink, $"shrink {value}");
        }
        var positive = Collect(Container(null, Fixed(10f, s => { s.FlexGrow = 2.5f; s.FlexShrink = 0.5f; })), 400f, 300f)[0];
        Assert.AreEqual(2.5f, positive.Grow, Tol);
        Assert.AreEqual(0.5f, positive.Shrink, Tol);
        var huge = Collect(Container(null, Item(s => { s.FlexBasis = Length.FromPx(1e9f); s.MinWidth = Length.FromPx(1e9f);
            s.MaxWidth = Length.FromPx(1e9f); s.Width = Length.FromPx(1e9f); s.FlexGrow = 1e9f; s.FlexShrink = 1e9f; })), 1e9f, 1e9f)[0];
        foreach (float v in new[] { huge.Grow, huge.Shrink, huge.Base, huge.Min, huge.Max, huge.MainEdges })
            Assert.IsTrue(float.IsFinite(v) && v >= 0f, $"huge {v}");
        var layout = new RecordingLayout(new SizeRange(10f, 99f), ProbeHeight(99f));
        var fixedItem = Collect(Container(null, Fixed(50f, s => s.MinWidth = Length.FromPx(20f))), 400f, 300f, layout)[0];
        Assert.AreEqual(50f, fixedItem.Base, Tol);
        Assert.AreEqual(20f, fixedItem.Min, Tol);
        Assert.AreEqual(0, layout.Measures);
        Assert.AreEqual(0, layout.Probes.Count);
    }
    /// <summary>Random child.</summary>
    private static LayoutBox RandomChild(SeededRandom rng, Func<float> pick, Func<Length> pickLength)
    {
        float aspect = pick();
        var child = Item(s =>
        {
            s.FlexBasis = rng.Next(3) == 0 ? Length.FromPercent(pick()) : pickLength();
            s.Width = pickLength(); s.Height = pickLength();
            s.MinWidth = rng.Next(2) == 0 ? Length.Auto : pickLength(); s.MinHeight = rng.Next(2) == 0 ? Length.Auto : pickLength();
            s.MaxWidth = rng.Next(2) == 0 ? Length.None : pickLength(); s.MaxHeight = rng.Next(2) == 0 ? Length.None : pickLength();
            s.BoxSizing = rng.Next(2) == 0 ? BoxSizing.ContentBox : BoxSizing.BorderBox;
            s.OverflowX = (Overflow)rng.Next(4); s.OverflowY = (Overflow)rng.Next(4); s.FlexGrow = pick(); s.FlexShrink = pick();
            s.Order = rng.Next(-2, 3); s.Position = rng.Next(8) == 0 ? Position.Absolute : Position.Static;
            s.AspectRatio = rng.Next(3) == 0 ? null : aspect;
            s.Padding = new Edges<Length>(Length.FromPx(pick()), Length.FromPx(pick()), Length.FromPx(pick()), Length.FromPx(pick()));
            s.Margin = new Edges<Length>(pickLength(), pickLength(), pickLength(), pickLength());
            s.BorderWidth = new Edges<float>(pick(), pick(), pick(), pick());
        });
        if (rng.Next(3) == 0) child.Replaced = new ReplacedSize(pick(), pick(), rng.Next(2) == 0);
        return child;
    }
    [Test] public void SeededFuzzNeverThrowsAndKeepsSizesFinite()
    {
        var rng = new SeededRandom(20261223);
        float[] pool = { 0f, -1f, -1000f, 1f, 7f, 50f, 133.5f, 1e9f, float.NaN, float.PositiveInfinity, float.NegativeInfinity };
        float pick() => pool[rng.Next(pool.Length)];
        Length pickLength() => rng.Next(3) switch { 0 => Length.FromPx(pick()), 1 => Length.FromPercent(pick()), _ => Length.Auto };
        int total = 0;
        for (int i = 0; i < FuzzIterations; i++)
        {
            var children = new List<LayoutBox>();
            for (int j = rng.Next(1, 5); j > 0; j--) children.Add(RandomChild(rng, pick, pickLength));
            var container = Container(s => { s.FlexDirection = (FlexDirection)rng.Next(4); s.FlexWrap = (FlexWrap)rng.Next(3); s.AlignItems = (Align)rng.Next(9); }, [.. children]);
            float width = rng.Next(4) == 0 ? float.NaN : pick(), height = rng.Next(4) == 0 ? float.NaN : pick();
            var items = Collect(container, width, height, new RecordingLayout(new SizeRange(10f, 60f), ProbeHeight(70f)));
            total += items.Count;
            foreach (var item in items)
            {
                foreach (float v in new[] { item.Grow, item.Shrink, item.Base, item.Min, item.Max, item.MainEdges })
                    Assert.IsTrue(float.IsFinite(v) && v >= 0f, $"iteration {i}: {v}");
                foreach (float v in new[] { item.MainMargins.Start, item.MainMargins.End, item.CrossMargins.Start, item.CrossMargins.End })
                    Assert.IsTrue(float.IsFinite(v), $"margin {i}: {v}");
            }
        }
        Assert.Greater(total, 0);
    }
    [Test] public void LoadFiveThousandItemsCompletes()
    {
        var children = new List<LayoutBox>(LoadItems);
        for (int i = 0; i < LoadItems; i++)
        {
            int n = i;
            children.Add(Fixed(10f + n % 97, s => { s.FlexGrow = n % 4; s.FlexShrink = n % 3; s.Order = n % 5 - 2;
                s.MinWidth = Length.FromPx(n % 13); s.MaxWidth = Length.FromPx(100f + n % 200);
                s.Padding = new Edges<Length>(Length.Zero, Length.FromPx(n % 7), Length.Zero, Length.FromPx(n % 5)); }));
        }
        var items = Collect(Container(null, [.. children]), 100000f, 800f, new RecordingLayout(new SizeRange(1f, 500f), ProbeHeight(20f)));
        Assert.AreEqual(LoadItems, items.Count);
        bool ordered = true, finite = true;
        for (int i = 0; i < items.Count; i++)
        {
            if (i > 0) ordered &= items[i - 1].Box.Style.Order <= items[i].Box.Style.Order;
            finite &= float.IsFinite(items[i].Base) && float.IsFinite(items[i].Min) && float.IsFinite(items[i].Max);
        }
        Assert.IsTrue(ordered && finite);
    }
}
