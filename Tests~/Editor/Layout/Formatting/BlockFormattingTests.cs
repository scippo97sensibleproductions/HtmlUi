using System;
using System.Collections.Generic;
using System.Diagnostics;
using HtmlUi.Css;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Layout.Formatting;

/// <summary>Block stacking with collapsing margins, checked against hand-worked CSS values.</summary>
[TestFixture]
internal class BlockFormattingTests
{
    private const float Tol = 0.01f;

    /// <summary>Test boxes context.</summary>
    private readonly LayoutContext context = TestBoxes.Context();
    /// <summary>Block formatter under test.</summary>
    private readonly BlockFormatting formatting = new();

    private static LayoutBox Leaf(float width, float height, float marginTop = 0f, float marginBottom = 0f,
        float marginLeft = 0f, float marginRight = 0f, float minWidth = 0f)
    {
        var style = new ComputedStyle
        {
            Display = Display.Block,
            Width = Length.FromPx(width),
            Height = Length.FromPx(height),
            MinWidth = Length.FromPx(minWidth),
            Margin = new Edges<Length>(
                Length.FromPx(marginTop), Length.FromPx(marginRight),
                Length.FromPx(marginBottom), Length.FromPx(marginLeft))
        };
        return new LayoutBox { Kind = BoxKind.Element, Style = style, Display = Display.Block };
    }

    /// <summary>Container.</summary>
    private static LayoutBox Container(ComputedStyle style, params LayoutBox[] children)
    {
        LayoutBox container = TestBoxes.Box(Display.Block, s => { }, children);
        container.Style = style ?? new ComputedStyle { Display = Display.Block };
        foreach (LayoutBox child in children) child.Parent = container;
        // A parentless box isolates its margins; give the container a root parent so margins can leave.
        container.Parent = TestBoxes.Box(Display.Block);
        return container;
    }

    /// <summary>With.</summary>
    private static ComputedStyle With(Action<ComputedStyle> tweak = null)
    {
        var style = new ComputedStyle { Display = Display.Block };
        tweak?.Invoke(style);
        return style;
    }

    /// <summary>Prepare.</summary>
    private static void Prepare(LayoutBox box, float width = 0f)
    {
        BoxSizer.ResolveEdges(box, width);
        BoxSizer.ResolveMargins(box, width);
    }

    /// <summary>Lays out a box for real.</summary>
    private ContentResult Layout(LayoutBox container, IBoxLayout boxes, float width = 100f, float height = float.NaN)
    {
        Prepare(container, width);
        return formatting.LayoutContent(container, new ContentSpace(width, height), boxes);
    }

    /// <summary>Leaf layout whose heights resolve against a finite containing height (600 px) instead of the indefinite space.</summary>
    private sealed class FiniteHeightBoxLayout(LayoutContext context) : IBoxLayout
    {
        /// <summary>Layout context for this fake.</summary>
        public LayoutContext Context => context;

        /// <summary>Resolve edges.</summary>
        public void ResolveEdges(LayoutBox box, float containingWidth)
        {
            BoxSizer.ResolveEdges(box, containingWidth);
            BoxSizer.ResolveMargins(box, containingWidth);
        }

        /// <summary>Measures a box's size range.</summary>
        public SizeRange Measure(LayoutBox box)
        {
            float max = box.Style.Width.Resolve(0f, 0f);
            return new SizeRange(Math.Min(box.Style.MinWidth.Resolve(0f, max), max), max);
        }

        /// <summary>Measure content.</summary>
        public SizeRange MeasureContent(LayoutBox box) => Measure(box);

        /// <summary>Probes a box size without committing layout.</summary>
        public BoxResult Probe(LayoutBox box, in LayoutInput input) => Layout(box, input);

        /// <summary>Lays out a box for real.</summary>
        public BoxResult Layout(LayoutBox box, in LayoutInput input)
        {
            ResolveEdges(box, input.ContainingWidth);
            box.Width = input.ForcedWidth ?? box.Style.Width.Resolve(input.ContainingWidth, input.AvailableWidth);
            box.Height = input.ForcedHeight ?? box.Style.Height.Resolve(600f, 0f);
            return new BoxResult(box.Width, box.Height, box.Height, box.Height,
                MarginStrut.Of(box.Margin.Top), MarginStrut.Of(box.Margin.Bottom), false);
        }
    }

    /// <summary>Layout with fake.</summary>
    private ContentResult LayoutWithFake(LayoutBox container, float width = 100f, float height = float.NaN)
        => Layout(container, new FiniteHeightBoxLayout(context), width, height);

    /// <summary>One zero-height child sits where the adjoining margins collapse to topMargin; its margins also leave here.</summary>
    private static void AssertThrough(ContentResult result, float topMargin)
    {
        Assert.That(result.Height, Is.EqualTo(0f).Within(Tol));
        Assert.That(result.CollapsesThrough, Is.True);
        Assert.That(result.TopMargin.Sum, Is.EqualTo(topMargin).Within(Tol));
        Assert.That(result.BottomMargin.Sum, Is.EqualTo(topMargin).Within(Tol));
    }

    /// <summary>Children stack without margins.</summary>
    [Test]
    public void ChildrenStackWithoutMargins()
    {
        LayoutBox first = Leaf(40f, 10f);
        LayoutBox second = Leaf(30f, 20f);
        LayoutBox container = Container(null, first, second);

        ContentResult result = LayoutWithFake(container);

        Assert.That(first.Y, Is.EqualTo(0f).Within(Tol));
        Assert.That(second.Y, Is.EqualTo(10f).Within(Tol));
        Assert.That(result.Height, Is.EqualTo(30f).Within(Tol));
        Assert.That(result.TopMargin.Sum, Is.EqualTo(0f).Within(Tol));
    }

    /// <summary>Positive margins collapse to largest.</summary>
    [Test]
    public void PositiveMarginsCollapseToLargest()
    {
        LayoutBox first = Leaf(10f, 10f, marginBottom: 10f);
        LayoutBox second = Leaf(10f, 10f, marginTop: 20f);
        LayoutBox container = Container(null, first, second);
        ContentResult result = LayoutWithFake(container, height: 600f);

        // Gap is max(10, 20) = 20, so the second child starts at 10 + 20.
        Assert.That(second.Y, Is.EqualTo(30f).Within(Tol));
        Assert.That(result.Height, Is.EqualTo(40f).Within(Tol));
    }

    /// <summary>Mixed margins add opposites.</summary>
    [Test]
    public void MixedMarginsAddOpposites()
    {
        LayoutBox first = Leaf(10f, 10f, marginBottom: -10f);
        LayoutBox second = Leaf(10f, 10f, marginTop: 20f);
        LayoutBox container = Container(null, first, second);

        LayoutWithFake(container);

        // 20 + (-10) = 10 of gap; second child at 10 + 10.
        Assert.That(second.Y, Is.EqualTo(20f).Within(Tol));
    }

    /// <summary>Negative margins collapse to most negative.</summary>
    [Test]
    public void NegativeMarginsCollapseToMostNegative()
    {
        LayoutBox first = Leaf(10f, 30f, marginBottom: -10f);
        LayoutBox second = Leaf(10f, 10f, marginTop: -20f);
        LayoutBox container = Container(null, first, second);

        LayoutWithFake(container);

        // Most negative wins: -20, so the second child starts at 30 - 20.
        Assert.That(second.Y, Is.EqualTo(10f).Within(Tol));
    }

    /// <summary>First child margin leaves through top.</summary>
    [Test]
    public void FirstChildMarginLeavesThroughTop()
    {
        LayoutBox child = Leaf(10f, 10f, marginTop: 20f);
        LayoutBox container = Container(null, child);

        ContentResult result = LayoutWithFake(container);

        Assert.That(result.TopMargin.Sum, Is.EqualTo(20f).Within(Tol));
        Assert.That(child.Y, Is.EqualTo(0f).Within(Tol));
        Assert.That(result.Height, Is.EqualTo(10f).Within(Tol));
    }

    /// <summary>Padding top separates first child margin.</summary>
    [Test]
    public void PaddingTopSeparatesFirstChildMargin()
    {
        LayoutBox child = Leaf(10f, 10f, marginTop: 20f);
        LayoutBox container = Container(With(s => s.Padding = new Edges<Length>(
            Length.FromPx(1f), Length.Zero, Length.Zero, Length.Zero)), child);

        ContentResult result = LayoutWithFake(container);

        Assert.That(result.TopMargin.Sum, Is.EqualTo(0f).Within(Tol));
        Assert.That(child.Y, Is.EqualTo(21f).Within(Tol));
        Assert.That(result.Height, Is.EqualTo(30f).Within(Tol));
    }

    /// <summary>Last child bottom margin leaves through bottom.</summary>
    [Test]
    public void LastChildBottomMarginLeavesThroughBottom()
    {
        LayoutBox child = Leaf(10f, 10f, marginBottom: 15f);
        LayoutBox container = Container(null, child);

        ContentResult result = LayoutWithFake(container);

        Assert.That(result.BottomMargin.Sum, Is.EqualTo(15f).Within(Tol));
        Assert.That(result.Height, Is.EqualTo(10f).Within(Tol));
    }

    /// <summary>Padding bottom separates last child margin.</summary>
    [Test]
    public void PaddingBottomSeparatesLastChildMargin()
    {
        LayoutBox child = Leaf(10f, 10f, marginBottom: 15f);
        LayoutBox container = Container(With(s => s.Padding = new Edges<Length>(
            Length.Zero, Length.Zero, Length.FromPx(1f), Length.Zero)), child);

        ContentResult result = LayoutWithFake(container);

        Assert.That(result.BottomMargin.Sum, Is.EqualTo(0f).Within(Tol));
        Assert.That(result.Height, Is.EqualTo(25f).Within(Tol));
    }

    /// <summary>Fixed height holds bottom margin inside.</summary>
    [Test]
    public void FixedHeightHoldsBottomMarginInside()
    {
        LayoutBox child = Leaf(10f, 10f, marginBottom: 15f);
        LayoutBox container = Container(null, child);

        ContentResult result = LayoutWithFake(container, height: 50f);

        Assert.That(result.BottomMargin.Sum, Is.EqualTo(0f).Within(Tol));
        Assert.That(result.Height, Is.EqualTo(25f).Within(Tol));
        Assert.That(child.Y, Is.EqualTo(0f).Within(Tol));
    }

    /// <summary>Auto left margin absorbs free space.</summary>
    [Test]
    public void AutoLeftMarginAbsorbsFreeSpace()
    {
        LayoutBox child = Leaf(40f, 10f, marginLeft: 0f, marginRight: 10f);
        Edges<Length> margins = child.Style.Margin;
        margins = margins with { Left = Length.Auto };
        child.Style.Margin = margins;
        LayoutBox container = Container(null, child);

        LayoutWithFake(container, width: 100f);

        // Free = 100 - 40 - 10 = 50 goes to the left margin: X at 50.
        Assert.That(child.X, Is.EqualTo(50f).Within(Tol));
        Assert.That(child.Margin.Left, Is.EqualTo(50f).Within(Tol));
        Assert.That(child.Margin.Right, Is.EqualTo(10f).Within(Tol));
    }

    /// <summary>Auto right margin absorbs free space.</summary>
    [Test]
    public void AutoRightMarginAbsorbsFreeSpace()
    {
        LayoutBox child = Leaf(40f, 10f, marginLeft: 10f, marginRight: 0f);
        Edges<Length> margins = child.Style.Margin;
        margins = margins with { Right = Length.Auto };
        child.Style.Margin = margins;
        LayoutBox container = Container(null, child);

        LayoutWithFake(container, width: 100f);

        Assert.That(child.X, Is.EqualTo(10f).Within(Tol));
        Assert.That(child.Margin.Right, Is.EqualTo(50f).Within(Tol));
    }

    /// <summary>Auto margins centre the child.</summary>
    [Test]
    public void AutoMarginsCentreTheChild()
    {
        LayoutBox child = Leaf(40f, 10f);
        Edges<Length> margins = child.Style.Margin;
        margins = margins with { Left = Length.Auto };
        margins = margins with { Right = Length.Auto };
        child.Style.Margin = margins;
        LayoutBox container = Container(null, child);

        LayoutWithFake(container, width: 100f);

        Assert.That(child.X, Is.EqualTo(30f).Within(Tol));
        Assert.That(child.Margin.Left, Is.EqualTo(30f).Within(Tol));
        Assert.That(child.Margin.Right, Is.EqualTo(30f).Within(Tol));
    }

    /// <summary>Auto margins become zero when child overflows.</summary>
    [Test]
    public void AutoMarginsBecomeZeroWhenChildOverflows()
    {
        LayoutBox child = Leaf(140f, 10f);
        Edges<Length> margins = child.Style.Margin;
        margins = margins with { Left = Length.Auto };
        margins = margins with { Right = Length.Auto };
        child.Style.Margin = margins;
        LayoutBox container = Container(null, child);

        LayoutWithFake(container, width: 100f);

        Assert.That(child.X, Is.EqualTo(0f).Within(Tol));
        Assert.That(child.Margin.Left, Is.EqualTo(0f).Within(Tol));
        Assert.That(child.Margin.Right, Is.EqualTo(0f).Within(Tol));
    }

    /// <summary>Out of flow child between keeps its static position.</summary>
    [Test]
    public void OutOfFlowChildBetweenKeepsItsStaticPosition()
    {
        LayoutBox first = Leaf(10f, 10f);
        LayoutBox floater = Leaf(10f, 5f, marginTop: 7f);
        floater.Style.Position = Position.Absolute;
        LayoutBox second = Leaf(10f, 10f, marginTop: 3f);
        LayoutBox container = Container(null, first, floater, second);

        ContentResult result = LayoutWithFake(container);

        Assert.That(first.Y, Is.EqualTo(0f).Within(Tol));
        Assert.That(floater.StaticX, Is.EqualTo(0f).Within(Tol));
        Assert.That(floater.StaticY, Is.EqualTo(10f).Within(Tol));
        Assert.That(second.Y, Is.EqualTo(13f).Within(Tol));
        Assert.That(result.Height, Is.EqualTo(23f).Within(Tol));
    }

    /// <summary>Out of flow first child sits at content top.</summary>
    [Test]
    public void OutOfFlowFirstChildSitsAtContentTop()
    {
        LayoutBox floater = Leaf(10f, 5f);
        floater.Style.Position = Position.Absolute;
        LayoutBox child = Leaf(10f, 10f, marginTop: 20f);
        LayoutBox container = Container(null, floater, child);

        ContentResult result = LayoutWithFake(container);

        Assert.That(floater.StaticY, Is.EqualTo(0f).Within(Tol));
        Assert.That(child.Y, Is.EqualTo(0f).Within(Tol));
        Assert.That(result.TopMargin.Sum, Is.EqualTo(20f).Within(Tol));
        Assert.That(result.Height, Is.EqualTo(10f).Within(Tol));
    }

    /// <summary>Baselines come from first and last child.</summary>
    [Test]
    public void BaselinesComeFromFirstAndLastChild()
    {
        LayoutBox first = Leaf(10f, 10f);
        LayoutBox second = Leaf(10f, 20f, marginTop: 5f);
        LayoutBox container = Container(null, first, second);
        var boxes = new BaselineBoxLayout(context);

        ContentResult result = Layout(container, boxes, height: 600f);

        // The fake surfaces only the last baseline (its bottom edge): first child bottom at 10,
        // second child top at 15 plus its height 20 gives 35.
        Assert.That(result.FirstBaseline.Value, Is.EqualTo(10f).Within(Tol));
        Assert.That(result.LastBaseline.Value, Is.EqualTo(35f).Within(Tol));
    }

    /// <summary>Measure content includes margins.</summary>
    [Test]
    public void MeasureContentIncludesMargins()
    {
        LayoutBox narrow = Leaf(30f, 10f, marginLeft: 5f, marginRight: 5f, minWidth: 20f);
        LayoutBox wide = Leaf(80f, 10f, marginLeft: 10f, marginRight: 10f, minWidth: 40f);
        LayoutBox container = Container(null, narrow, wide);

        SizeRange range = formatting.MeasureContent(container, new FakeBoxLayout(context));

        // Min: max(20 + 10, 40 + 20) = 60. Max: max(30 + 10, 80 + 20) = 100.
        Assert.That(range.Min, Is.EqualTo(60f).Within(Tol));
        Assert.That(range.Max, Is.EqualTo(100f).Within(Tol));
    }

    /// <summary>Empty between boxes collapses to one gap.</summary>
    [Test]
    public void EmptyBetweenBoxesCollapsesToOneGap()
    {
        LayoutBox first = Leaf(10f, 10f, marginBottom: 10f);
        LayoutBox empty = Leaf(10f, 0f, marginTop: 15f, marginBottom: 30f);
        LayoutBox second = Leaf(10f, 10f, marginTop: 5f);
        LayoutBox container = Container(null, first, empty, second);
        var boxes = new PreparedBoxLayout(context);
        boxes.ResultFor(first, Through(first, 10f, 10f));
        boxes.ResultFor(empty, Through(empty, 15f, 30f));
        boxes.ResultFor(second, Through(second, 5f, 0f));
        Layout(container, boxes, height: 600f);

        // max(10, 15, 30, 5) = 30 below the first box: second child at 10 + 30.
        Assert.That(second.Y, Is.EqualTo(40f).Within(Tol));
    }

    /// <summary>Only empty children collapse through.</summary>
    [Test]
    public void OnlyEmptyChildrenCollapseThrough()
    {
        LayoutBox first = Leaf(10f, 0f, marginTop: 10f, marginBottom: 20f);
        LayoutBox second = Leaf(10f, 0f, marginTop: 30f, marginBottom: 5f);
        LayoutBox container = Container(null, first, second);
        var boxes = new PreparedBoxLayout(context);
        boxes.ResultFor(first, Through(first, 10f, 20f));
        boxes.ResultFor(second, Through(second, 30f, 5f));

        ContentResult result = Layout(container, boxes);

        AssertThrough(result, 30f);
    }

    /// <summary>Empty first child top margin reaches parent top.</summary>
    [Test]
    public void EmptyFirstChildTopMarginReachesParentTop()
    {
        LayoutBox empty = Leaf(10f, 0f, marginTop: 12f, marginBottom: 25f);
        LayoutBox tall = Leaf(10f, 10f, marginTop: 4f);
        LayoutBox container = Container(null, empty, tall);
        var boxes = new PreparedBoxLayout(context);
        boxes.ResultFor(empty, Through(empty, 12f, 25f));
        boxes.ResultFor(tall, Through(tall, 4f, 0f));

        ContentResult result = Layout(container, boxes);

        Assert.That(result.TopMargin.Sum, Is.EqualTo(25f).Within(Tol));
        Assert.That(tall.Y, Is.EqualTo(0f).Within(Tol));
        Assert.That(empty.Y, Is.EqualTo(0f).Within(Tol));
    }

    /// <summary>Overflow hidden parent keeps empty first child margin.</summary>
    [Test]
    public void OverflowHiddenParentKeepsEmptyFirstChildMargin()
    {
        LayoutBox empty = Leaf(10f, 0f, marginTop: 12f, marginBottom: 25f);
        LayoutBox tall = Leaf(10f, 10f, marginTop: 4f);
        LayoutBox container = Container(With(s =>
        {
            s.OverflowX = Overflow.Hidden;
            s.OverflowY = Overflow.Hidden;
        }), empty, tall);
        var boxes = new PreparedBoxLayout(context);
        boxes.ResultFor(empty, Through(empty, 12f, 25f));
        boxes.ResultFor(tall, Through(tall, 4f, 0f));

        ContentResult result = Layout(container, boxes);

        Assert.That(result.TopMargin.Sum, Is.EqualTo(0f).Within(Tol));
        Assert.That(tall.Y, Is.EqualTo(25f).Within(Tol));
    }

    /// <summary>Na n height still places children.</summary>
    [Test]
    public void NaNHeightStillPlacesChildren()
    {
        LayoutBox first = Leaf(10f, 10f, marginBottom: 8f);
        LayoutBox second = Leaf(10f, 10f, marginTop: 4f);
        LayoutBox container = Container(null, first, second);
        var boxes = new PreparedBoxLayout(context);
        boxes.ResultFor(first, new BoxResult(10f, 10f, 10f, 10f, MarginStrut.Of(0f), MarginStrut.Of(8f), false));
        boxes.ResultFor(second, new BoxResult(10f, 10f, float.NaN, float.NaN, MarginStrut.Of(4f), MarginStrut.Of(0f), false));

        ContentResult result = Layout(container, boxes, height: float.NaN);

        Assert.That(second.Y, Is.EqualTo(18f).Within(Tol));
        Assert.That(result.Height, Is.EqualTo(28f).Within(Tol));
        Assert.That(result.FirstBaseline.Value, Is.EqualTo(10f).Within(Tol));
        Assert.That(result.LastBaseline.Value, Is.EqualTo(10f).Within(Tol));
    }

    /// <summary>Five thousand children complete quickly.</summary>
    [Test]
    public void FiveThousandChildrenCompleteQuickly()
    {
        var children = new LayoutBox[5000];
        for (int i = 0; i < children.Length; i++) children[i] = Leaf(10f, 1f, marginBottom: 2f);
        LayoutBox container = Container(null, children);

        var watch = Stopwatch.StartNew();
        ContentResult result = LayoutWithFake(container);
        watch.Stop();

        Assert.That(watch.ElapsedMilliseconds, Is.LessThan(100));
        Assert.That(children[4999].Y, Is.EqualTo(5000f * 3f - 3f).Within(1f));
        Assert.That(result.Height, Is.EqualTo(5000f * 3f - 3f).Within(1f));
    }

    /// <summary>Seeded fuzz: random Lists Keep Children Ordered - never throws and stays bounded.</summary>
    [Test]
    public void SeededRandomListsKeepChildrenOrdered()
    {
        var rng = new SeededRandom(42);
        for (int trial = 0; trial < 100; trial++)
        {
            int count = rng.Next(1, 25);
            var children = new LayoutBox[count];
            var heights = new float[count];
            var gaps = new float[count - 1 < 0 ? 0 : count - 1];
            for (int i = 0; i < count; i++)
            {
                heights[i] = rng.Next(0, 30);
                float top = rng.Next(0, 25);
                float bottom = rng.Next(0, 25);
                children[i] = Leaf(10f, heights[i], marginTop: top, marginBottom: bottom);
                if (i > 0) gaps[i - 1] = Math.Max(children[i - 1].Style.Margin.Bottom.Resolve(0f, 0f), top);
            }
            LayoutBox container = Container(null, children);

            ContentResult result = LayoutWithFake(container);

            Assert.That(float.IsFinite(result.Height), Is.True);
            Assert.That(float.IsFinite(result.TopMargin.Sum), Is.True);
            Assert.That(float.IsFinite(result.BottomMargin.Sum), Is.True);
            float expectedY = 0f;
            for (int i = 0; i < count; i++)
            {
                Assert.That(children[i].Y, Is.EqualTo(expectedY).Within(Tol), $"trial {trial} child {i}");
                Assert.That(float.IsFinite(children[i].X), Is.True);
                Assert.That(float.IsFinite(children[i].Y), Is.True);
                if (i + 1 < count) expectedY += heights[i] + gaps[i];
            }
        }
    }

    /// <summary>A result carrying the given adjoining margins; it collapses through only when its height is zero.</summary>
    private static BoxResult Through(LayoutBox box, float topMargin, float bottomMargin)
    {
        float height = box.Style.Height.Resolve(600f, 0f);
        return new BoxResult(box.Style.Width.Resolve(0f, 0f), height, height, height,
            MarginStrut.Of(topMargin), MarginStrut.Of(bottomMargin), height == 0f);
    }

    /// <summary>Leaves return their style height as size and baseline; margins come from the resolved edges.</summary>
    private sealed class BaselineBoxLayout(LayoutContext context) : IBoxLayout
    {
        /// <summary>Layout context for this fake.</summary>
        public LayoutContext Context => context;

        /// <summary>Resolve edges.</summary>
        public void ResolveEdges(LayoutBox box, float containingWidth)
        {
            BoxSizer.ResolveEdges(box, containingWidth);
            BoxSizer.ResolveMargins(box, containingWidth);
        }

        public SizeRange Measure(LayoutBox box) => new(0f, box.Style.Width.Resolve(0f, 0f));

        /// <summary>Measure content.</summary>
        public SizeRange MeasureContent(LayoutBox box) => Measure(box);

        /// <summary>Probes a box size without committing layout.</summary>
        public BoxResult Probe(LayoutBox box, in LayoutInput input) => Layout(box, input);

        /// <summary>Lays out a box for real.</summary>
        public BoxResult Layout(LayoutBox box, in LayoutInput input)
        {
            ResolveEdges(box, input.ContainingWidth);
            box.Width = input.ForcedWidth ?? box.Style.Width.Resolve(input.ContainingWidth, input.AvailableWidth);
            box.Height = input.ForcedHeight ?? box.Style.Height.Resolve(input.ContainingHeight, 0f);
            return new BoxResult(box.Width, box.Height, box.Height, box.Height,
                MarginStrut.Of(box.Margin.Top), MarginStrut.Of(box.Margin.Bottom), box.Height == 0f);
        }
    }

    /// <summary>Returns prepared results keyed by box; unknown boxes come back as zero-size leaves.</summary>
    private sealed class PreparedBoxLayout(LayoutContext context) : IBoxLayout
    {
        private readonly Dictionary<LayoutBox, BoxResult> results = [];

        /// <summary>Layout context for this fake.</summary>
        public LayoutContext Context => context;

        internal void ResultFor(LayoutBox box, BoxResult result) => results[box] = result;

        /// <summary>Resolve edges.</summary>
        public void ResolveEdges(LayoutBox box, float containingWidth)
        {
            BoxSizer.ResolveEdges(box, containingWidth);
            BoxSizer.ResolveMargins(box, containingWidth);
        }

        public SizeRange Measure(LayoutBox box) => new(0f, box.Style.Width.Resolve(0f, 0f));

        /// <summary>Measure content.</summary>
        public SizeRange MeasureContent(LayoutBox box) => Measure(box);

        /// <summary>Probes a box size without committing layout.</summary>
        public BoxResult Probe(LayoutBox box, in LayoutInput input) => Layout(box, input);

        /// <summary>Lays out a box for real.</summary>
        public BoxResult Layout(LayoutBox box, in LayoutInput input)
        {
            ResolveEdges(box, input.ContainingWidth);
            if (results.TryGetValue(box, out BoxResult prepared))
            {
                box.Width = prepared.Width;
                box.Height = prepared.Height;
                return prepared;
            }
            box.Width = input.ForcedWidth ?? box.Style.Width.Resolve(input.ContainingWidth, input.AvailableWidth);
            box.Height = input.ForcedHeight ?? box.Style.Height.Resolve(input.ContainingHeight, 0f);
            return new BoxResult(box.Width, box.Height, box.Height, box.Height,
                MarginStrut.Of(box.Margin.Top), MarginStrut.Of(box.Margin.Bottom), box.Height == 0f);
        }
    }
}
