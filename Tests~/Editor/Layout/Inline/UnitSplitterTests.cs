using System;
using System.Collections.Generic;
using System.Text;
using HtmlUi.Css;
using HtmlUi.Layout;
using NUnit.Framework;

namespace HtmlUi.Tests.Layout;

/// <summary>Checks how inline content is cut at every place where a line may end.</summary>
[TestFixture]
public class UnitSplitterTests
{
    private LayoutContext context;

    /// <summary>Set up.</summary>
    [SetUp]
    public void SetUp() => context = TestBoxes.Context();

    /// <summary>Two words split at the break with trailing space counted.</summary>
    [Test]
    public void TwoWords_SplitAtTheBreakWithTrailingSpaceCounted()
    {
        var layout = new Layout();
        layout.AddText("one two ", breaks: [4]);
        var units = layout.Split();
        AssertNoGaps(units, layout);
        Assert.AreEqual(2, units.Count);
        Assert.AreEqual(new InlinePosition(0, 0), units[0].Start);
        Assert.AreEqual(new InlinePosition(0, 4), units[0].End);
        Assert.AreEqual(new InlinePosition(0, 4), units[1].Start);
        Assert.AreEqual(new InlinePosition(1, 8), units[1].End);
        Assert.That(units[0].Width, Is.EqualTo(layout.Widths.Of(0, 4)).Within(0.01f));
        Assert.That(units[1].Width, Is.EqualTo(layout.Widths.Of(4, 8)).Within(0.01f));
        Assert.That(units[0].TrailingSpace, Is.EqualTo(layout.Widths.Of(3, 4)).Within(0.01f));
        Assert.That(units[1].TrailingSpace, Is.EqualTo(layout.Widths.Of(7, 8)).Within(0.01f));
        Assert.IsFalse(units[0].ForcedEnd);
        Assert.IsFalse(units[1].ForcedEnd);
    }

    /// <summary>Bold word then space first unit spans open and close.</summary>
    [Test]
    public void BoldWordThenSpace_FirstUnitSpansOpenAndClose()
    {
        var layout = new Layout();
        layout.AddText("foo");
        var bold = layout.AddSpan(paddingLeft: 0f, paddingRight: 0f);
        layout.AddText("bar", bold);
        layout.AddClose(bold);
        layout.AddText(" baz", breaks: [1]);
        var units = layout.Split();
        AssertNoGaps(units, layout);
        Assert.AreEqual(2, units.Count);
        Assert.AreEqual(new InlinePosition(0, 0), units[0].Start);
        Assert.AreEqual(new InlinePosition(4, 7), units[0].End);
        Assert.AreEqual(new InlinePosition(4, 7), units[1].Start);
        Assert.AreEqual(new InlinePosition(5, 10), units[1].End);
        Assert.That(units[0].Width, Is.EqualTo(layout.Widths.Of(0, 7)).Within(0.01f));
        Assert.That(units[1].Width, Is.EqualTo(layout.Widths.Of(7, 10)).Within(0.01f));
    }

    /// <summary>Space then close then open close stays with first opens with second.</summary>
    [Test]
    public void SpaceThenCloseThenOpen_CloseStaysWithFirst_OpensWithSecond()
    {
        var layout = new Layout();
        layout.AddText("a ");
        var b = layout.AddSpan(paddingLeft: 0f, paddingRight: 0f);
        layout.AddClose(b);
        var i = layout.AddSpan(paddingLeft: 0f, paddingRight: 4f);
        layout.AddText("b", i, breaks: [0]);
        layout.AddClose(i);
        var units = layout.Split();
        AssertNoGaps(units, layout);
        Assert.AreEqual(2, units.Count);
        Assert.AreEqual(new InlinePosition(0, 0), units[0].Start);
        Assert.AreEqual(new InlinePosition(1, 2), units[0].End);
        Assert.AreEqual(new InlinePosition(1, 2), units[1].Start);
        Assert.AreEqual(new InlinePosition(6, 3), units[1].End);
        Assert.That(units[0].Width, Is.EqualTo(layout.Widths.Of(0, 2)).Within(0.01f));
        Assert.That(units[1].Width, Is.EqualTo(layout.Widths.Of(2, 3) + 4f).Within(0.01f));
    }

    /// <summary>Padding of span counts in unit of first and last word.</summary>
    [Test]
    public void PaddingOfSpan_CountsInUnitOfFirstAndLastWord()
    {
        var layout = new Layout();
        var span = layout.AddSpan(paddingLeft: 4f, paddingRight: 6f);
        layout.AddText("one two", span, breaks: [4]);
        layout.AddClose(span);
        var units = layout.Split();
        AssertNoGaps(units, layout);
        Assert.AreEqual(2, units.Count);
        Assert.AreEqual(new InlinePosition(0, 0), units[0].Start);
        Assert.AreEqual(new InlinePosition(1, 4), units[0].End);
        Assert.AreEqual(new InlinePosition(1, 4), units[1].Start);
        Assert.AreEqual(new InlinePosition(3, 7), units[1].End);
        Assert.That(units[0].Width, Is.EqualTo(4f + layout.Widths.Of(0, 4)).Within(0.01f));
        Assert.That(units[1].Width, Is.EqualTo(layout.Widths.Of(4, 7) + 6f).Within(0.01f));
    }

    /// <summary>Two atomics with break between split by their starts.</summary>
    [Test]
    public void TwoAtomicsWithBreakBetween_SplitByTheirStarts()
    {
        var layout = new Layout();
        layout.AddAtomic(30f);
        layout.AddAtomic(40f, breaks: [1]);
        var units = layout.Split();
        AssertNoGaps(units, layout);
        Assert.AreEqual(2, units.Count);
        Assert.AreEqual(new InlinePosition(0, 0), units[0].Start);
        Assert.AreEqual(new InlinePosition(1, 1), units[0].End);
        Assert.AreEqual(new InlinePosition(1, 1), units[1].Start);
        Assert.AreEqual(new InlinePosition(2, 2), units[1].End);
        Assert.That(units[0].Width, Is.EqualTo(30f).Within(0.01f));
        Assert.That(units[1].Width, Is.EqualTo(40f).Within(0.01f));
    }

    /// <summary>Break in middle ends forced and next starts behind.</summary>
    [Test]
    public void BreakInMiddle_EndsForcedAndNextStartsBehind()
    {
        var layout = new Layout();
        layout.AddText("a");
        layout.AddBreak();
        layout.AddText("b");
        var units = layout.Split();
        AssertNoGaps(units, layout);
        Assert.AreEqual(2, units.Count);
        Assert.AreEqual(new InlinePosition(2, 1), units[0].End);
        Assert.AreEqual(new InlinePosition(2, 1), units[1].Start);
        Assert.IsTrue(units[0].ForcedEnd);
        Assert.IsFalse(units[1].ForcedEnd);
        Assert.That(units[0].Width, Is.EqualTo(layout.Widths.Of(0, 1)).Within(0.01f));
        Assert.That(units[1].Width, Is.EqualTo(layout.Widths.Of(1, 2)).Within(0.01f));
    }

    /// <summary>Break at end one unit ends forced.</summary>
    [Test]
    public void BreakAtEnd_OneUnitEndsForced()
    {
        var layout = new Layout();
        layout.AddText("a");
        layout.AddBreak();
        var units = layout.Split();
        AssertNoGaps(units, layout);
        Assert.AreEqual(1, units.Count);
        Assert.AreEqual(new InlinePosition(0, 0), units[0].Start);
        Assert.AreEqual(new InlinePosition(2, 1), units[0].End);
        Assert.IsTrue(units[0].ForcedEnd);
    }

    /// <summary>Two breaks at end two units.</summary>
    [Test]
    public void TwoBreaksAtEnd_TwoUnits()
    {
        var layout = new Layout();
        layout.AddText("a");
        layout.AddBreak();
        layout.AddBreak();
        var units = layout.Split();
        AssertNoGaps(units, layout);
        Assert.AreEqual(2, units.Count);
        Assert.AreEqual(new InlinePosition(2, 1), units[0].End);
        Assert.AreEqual(new InlinePosition(2, 1), units[1].Start);
        Assert.AreEqual(new InlinePosition(3, 1), units[1].End);
        Assert.IsTrue(units[0].ForcedEnd);
        Assert.IsTrue(units[1].ForcedEnd);
        Assert.That(units[1].Width, Is.EqualTo(0f).Within(0.01f));
    }

    /// <summary>Break alone one empty forced unit.</summary>
    [Test]
    public void BreakAlone_OneEmptyForcedUnit()
    {
        var layout = new Layout();
        layout.AddBreak();
        var units = layout.Split();
        AssertNoGaps(units, layout);
        Assert.AreEqual(1, units.Count);
        Assert.AreEqual(new InlinePosition(0, 0), units[0].Start);
        Assert.AreEqual(new InlinePosition(1, 0), units[0].End);
        Assert.IsTrue(units[0].ForcedEnd);
        Assert.That(units[0].Width, Is.EqualTo(0f).Within(0.01f));
    }

    /// <summary>Break followed by close close belongs to next unit.</summary>
    [Test]
    public void BreakFollowedByClose_CloseBelongsToNextUnit()
    {
        var layout = new Layout();
        var span = layout.AddSpan(paddingLeft: 4f, paddingRight: 6f);
        layout.AddText("a", span);
        layout.AddBreak();
        layout.AddClose(span);
        var units = layout.Split();
        AssertNoGaps(units, layout);
        Assert.AreEqual(2, units.Count);
        Assert.AreEqual(new InlinePosition(3, 1), units[0].End);
        Assert.AreEqual(new InlinePosition(3, 1), units[1].Start);
        Assert.AreEqual(new InlinePosition(4, 1), units[1].End);
        Assert.That(units[0].Width, Is.EqualTo(4f + layout.Widths.Of(0, 1)).Within(0.01f));
        Assert.That(units[1].Width, Is.EqualTo(6f).Within(0.01f));
    }

    /// <summary>Only out of flow empty result.</summary>
    [Test]
    public void OnlyOutOfFlow_EmptyResult()
    {
        var layout = new Layout();
        layout.AddOutOfFlow();
        layout.AddOutOfFlow();
        var units = layout.Split();
        Assert.AreEqual(0, units.Count);
    }

    /// <summary>Out of flow after word belongs to its unit.</summary>
    [Test]
    public void OutOfFlowAfterWord_BelongsToItsUnit()
    {
        var layout = new Layout();
        layout.AddText("a");
        layout.AddOutOfFlow();
        var units = layout.Split();
        AssertNoGaps(units, layout);
        Assert.AreEqual(1, units.Count);
        Assert.AreEqual(new InlinePosition(2, 1), units[0].End);
    }

    /// <summary>Empty span without edges empty result.</summary>
    [Test]
    public void EmptySpanWithoutEdges_EmptyResult()
    {
        var layout = new Layout();
        var span = layout.AddSpan(paddingLeft: 0f, paddingRight: 0f);
        layout.AddClose(span);
        var units = layout.Split();
        Assert.AreEqual(0, units.Count);
    }

    /// <summary>Empty span with padding one unit.</summary>
    [Test]
    public void EmptySpanWithPadding_OneUnit()
    {
        var layout = new Layout();
        var span = layout.AddSpan(paddingLeft: 4f, paddingRight: 0f);
        layout.AddClose(span);
        var units = layout.Split();
        AssertNoGaps(units, layout);
        Assert.AreEqual(1, units.Count);
        Assert.AreEqual(new InlinePosition(0, 0), units[0].Start);
        Assert.AreEqual(new InlinePosition(2, 0), units[0].End);
        Assert.That(units[0].Width, Is.EqualTo(4f).Within(0.01f));
    }

    /// <summary>Two spaces at unit end pre wrap trailing.</summary>
    [Test]
    public void TwoSpacesAtUnitEnd_PreWrapTrailing()
    {
        var layout = new Layout();
        layout.AddText("a  b", breaks: [3]);
        var units = layout.Split();
        AssertNoGaps(units, layout);
        Assert.AreEqual(2, units.Count);
        Assert.That(units[0].Width, Is.EqualTo(layout.Widths.Of(0, 3)).Within(0.01f));
        Assert.That(units[0].TrailingSpace, Is.EqualTo(layout.Widths.Of(1, 3)).Within(0.01f));
        Assert.That(units[1].TrailingSpace, Is.EqualTo(0f).Within(0.01f));
    }

    /// <summary>Negative margin edge not clamped.</summary>
    [Test]
    public void NegativeMarginEdge_NotClamped()
    {
        var layout = new Layout();
        var span = layout.AddSpan(marginLeft: -5f, paddingLeft: 0f, paddingRight: 0f);
        layout.AddText("a", span);
        layout.AddClose(span);
        var units = layout.Split();
        AssertNoGaps(units, layout);
        Assert.AreEqual(1, units.Count);
        Assert.That(units[0].Width, Is.EqualTo(-5f + layout.Widths.Of(0, 1)).Within(0.01f));
    }

    /// <summary>Asymmetric edges left only on first unit right only on last.</summary>
    [Test]
    public void AsymmetricEdges_LeftOnlyOnFirstUnit_RightOnlyOnLast()
    {
        var layout = new Layout();
        var span = layout.AddSpan(paddingLeft: 10f, paddingRight: 2f);
        layout.AddText("one two", span, breaks: [4]);
        layout.AddClose(span);
        var units = layout.Split();
        AssertNoGaps(units, layout);
        Assert.AreEqual(2, units.Count);
        Assert.That(units[0].Width, Is.EqualTo(10f + layout.Widths.Of(0, 4)).Within(0.01f));
        Assert.That(units[1].Width, Is.EqualTo(layout.Widths.Of(4, 7) + 2f).Within(0.01f));
    }

    /// <summary>Seeded fuzz: always Terminates With No Gaps - never throws and stays bounded.</summary>
    [Test]
    public void SeededFuzz_AlwaysTerminatesWithNoGaps()
    {
        var random = new Random(12345);
        for (int trial = 0; trial < 200; trial++) RandomLayout(random, trial);
    }

    /// <summary>Hundred thousand chars in five thousand spans finishes.</summary>
    [Test]
    public void HundredThousandCharsInFiveThousandSpans_Finishes()
    {
        var layout = new Layout();
        for (int s = 0; s < 5000; s++)
        {
            var span = layout.AddSpan(paddingLeft: 0f, paddingRight: 0f);
            var word = new string('a', 20);
            layout.AddText(word, span, breaks: [20]);
            layout.AddClose(span);
        }
        var units = layout.Split();
        AssertNoGaps(units, layout);
        Assert.That(units.Count, Is.GreaterThan(0));
    }

    /// <summary>Random layout.</summary>
    private void RandomLayout(Random random, int seed)
    {
        var layout = new Layout();
        int pieces = random.Next(1, 12);
        for (int p = 0; p < pieces; p++)
        {
            int kind = random.Next(0, 6);
            switch (kind)
            {
                case 0:
                    layout.AddText("word", breaks: random.Next(2) == 0 ? [4] : null);
                    break;
                case 1:
                    var span = layout.AddSpan(paddingLeft: random.Next(0, 8), paddingRight: random.Next(0, 8));
                    layout.AddText("ab");
                    layout.AddClose(span);
                    break;
                case 2:
                    layout.AddAtomic(random.Next(1, 50));
                    break;
                case 3:
                    layout.AddBreak();
                    break;
                case 4:
                    layout.AddOutOfFlow();
                    break;
                default:
                    layout.AddText(" x ");
                    break;
            }
        }
        List<InlineUnit> units = null;
        Assert.DoesNotThrow(() => units = layout.Split());
        AssertNoGaps(units, layout, seed);
    }

    /// <summary>Assert no gaps.</summary>
    private static void AssertNoGaps(List<InlineUnit> units, Layout layout, int trial = -1)
    {
        string where = trial >= 0 ? $"trial {trial}: " : "";
        if (units.Count == 0) return;
        Assert.AreEqual(new InlinePosition(0, 0), units[0].Start, where + "first start");
        for (int i = 1; i < units.Count; i++)
            Assert.AreEqual(units[i - 1].End, units[i].Start, where + $"gap at {i}");
        Assert.AreEqual(new InlinePosition(layout.Items.Length, layout.Text.Length), units[units.Count - 1].End, where + "last end");
    }

    private sealed class Layout
    {
        /// <summary>Accumulated text of the items built so far.</summary>
        private readonly StringBuilder text = new();
        private readonly List<InlineItem> items = [];
        /// <summary>Test boxes box.</summary>
        private readonly LayoutBox root = TestBoxes.Box(Display.Inline);
        private LayoutContext contextRef;
        private readonly List<int> breakChars = [];

        /// <summary>Text To String.</summary>
        public string Text => text.ToString();
        /// <summary>Items To Array.</summary>
        public InlineItem[] Items => items.ToArray();
        /// <summary>Widths.</summary>
        public InlineWidths Widths { get; private set; }

        /// <summary>Add span.</summary>
        public LayoutBox AddSpan(float paddingLeft, float paddingRight, float marginLeft = 0f, float marginRight = 0f)
        {
            var padding = new Edges<Length>(Length.Zero, Length.FromPx(paddingRight), Length.Zero, Length.FromPx(paddingLeft));
            var margin = new Edges<Length>(Length.Zero, Length.FromPx(marginRight), Length.Zero, Length.FromPx(marginLeft));
            var box = TestBoxes.Box(Display.Inline, s =>
            {
                s.Padding = padding;
                s.Margin = margin;
            });
            BoxSizer.ResolveEdges(box, 0f);
            BoxSizer.ResolveMargins(box, 0f);
            items.Add(new InlineItem(InlineItemKind.Open, box, text.Length));
            return box;
        }

        public void AddClose(LayoutBox box) => items.Add(new InlineItem(InlineItemKind.Close, box, text.Length));

        /// <summary>Add text.</summary>
        public void AddText(string value, LayoutBox owner = null, int[] breaks = null)
        {
            LayoutBox box = owner ?? root;
            int start = text.Length;
            text.Append(value);
            items.Add(new InlineItem(InlineItemKind.Text, box, start, value.Length));
            if (breaks != null) foreach (int b in breaks) breakChars.Add(start + b);
        }

        /// <summary>Add atomic.</summary>
        public void AddAtomic(float width, int[] breaks = null)
        {
            var style = new ComputedStyle { Width = Length.FromPx(width), Height = Length.FromPx(10f) };
            var box = TestBoxes.Box(Display.InlineBlock, s => { s.Width = style.Width; s.Height = style.Height; });
            box.Width = width;
            box.Height = 10f;
            int start = text.Length;
            text.Append(InlineContent.AtomicChar);
            items.Add(new InlineItem(InlineItemKind.Atomic, box, start, 1));
            if (breaks != null) foreach (int b in breaks) breakChars.Add(b);
        }

        public void AddBreak() => items.Add(new InlineItem(InlineItemKind.Break, root, text.Length));

        /// <summary>Add out of flow.</summary>
        public void AddOutOfFlow()
        {
            var box = TestBoxes.Box(Display.Inline, s => s.Position = Position.Absolute);
            items.Add(new InlineItem(InlineItemKind.OutOfFlow, box, text.Length));
        }

        /// <summary>Split.</summary>
        public List<InlineUnit> Split()
        {
            var content = new InlineContent(Text, Items);
            contextRef ??= TestBoxes.Context();
            Widths = new InlineWidths(content, contextRef, b => b.Width);
            var breaks = new bool[Text.Length + 1];
            foreach (int b in breakChars) if (b >= 0 && b < breaks.Length) breaks[b] = true;
            return UnitSplitter.Split(content, breaks, Widths);
        }
    }
}
